import asyncio
import json
import os
import time
from typing import Literal

from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from openai import APIConnectionError, APIStatusError, APITimeoutError, AsyncOpenAI, RateLimitError
from pydantic import BaseModel, Field, ValidationError

# ---------------------------------------------------------------------------
# 1) CẤU HÌNH: đọc từ file .env -> đổi Gemini / Ollama / LM Studio không cần sửa code
# ---------------------------------------------------------------------------
load_dotenv()
AI_BASE_URL = os.getenv("AI_BASE_URL", "https://generativelanguage.googleapis.com/v1beta/openai/")
# Có thể ghi nhiều model, cách nhau dấu phẩy: model đầu bị quá tải (503) / hết lượt (429) -> thử model sau
AI_MODELS = [m.strip() for m in os.getenv("AI_MODEL", "gemini-3.5-flash-lite,gemini-3.5-flash").split(",") if m.strip()]
AI_MODEL = AI_MODELS[0]
AI_API_KEY = os.getenv("AI_API_KEY") or os.getenv("GEMINI_API_KEY") or "local"
AI_MAX_TOKENS = int(os.getenv("AI_MAX_TOKENS", "1024"))  # gồm cả token "suy nghĩ" của model
AI_REASONING = os.getenv("AI_REASONING", "low")  # low = ít "suy nghĩ" -> nhanh. Ollama/LM Studio: để trống
AI_FORCE_JSON = os.getenv("AI_FORCE_JSON", "1") == "1"  # LM Studio: đặt 0

# max_retries=0: tự thử lại thì chậm (SDK mặc định thử lại 2 lần) -> để vòng lặp bên dưới đổi model luôn
client = AsyncOpenAI(base_url=AI_BASE_URL, api_key=AI_API_KEY, timeout=15, max_retries=0)
app = FastAPI(title="FastFood AI")
print(f"[AI] {', '.join(AI_MODELS)} @ {AI_BASE_URL}", flush=True)
RETRY_STATUS = {429, 500, 502, 503, 504}  # lỗi phía nhà cung cấp -> đáng thử model khác
TOTAL_BUDGET = 20  # giây: phải trả lời trước khi Unity hết kiên nhẫn (timeout 25 giây)


# ---------------------------------------------------------------------------
# 2) DỮ LIỆU Unity gửi lên (tên field phải trùng với class C# trong StaffCloudAI.cs)
# ---------------------------------------------------------------------------
class StaffInfo(BaseModel):
    name: str
    role: str
    activity: str = ""
    paused: bool = False


class ChatTurn(BaseModel):
    speaker: str  # "manager" hoặc "staff"
    text: str


class StaffChatRequest(BaseModel):
    employee: str = Field(min_length=1, max_length=100)
    role: str
    personality: str = ""
    activity: str = ""
    paused: bool = False
    message: str = Field(min_length=1, max_length=300)
    shop_open: bool = True
    kitchen_tickets: int = Field(ge=0)
    waiting_customers: int = Field(ge=0)
    dirty_spots: int = Field(ge=0, default=0)
    inventory: str = ""
    staff: list[StaffInfo] = []
    history: list[ChatTurn] = []
    game_reply: str = ""


# ---------------------------------------------------------------------------
# 3) DỮ LIỆU trả về Unity: câu nói + 1 hành động (chỉ được chọn trong danh sách)
# ---------------------------------------------------------------------------
class StaffAction(BaseModel):
    type: Literal["none", "set_role", "assign_job", "pause", "resume"] = "none"
    role: Literal["None", "Kitchen", "Order", "Cleaning", "Stock"] = "None"
    job: Literal["None", "MakeBurger", "CookMeat", "DeliverBurger"] = "None"


class StaffReply(BaseModel):
    reply: str
    action: StaffAction = StaffAction()


SYSTEM_PROMPT = """Bạn đóng vai một nhân viên quán thức ăn nhanh ở Quận 1 (trong game).
Người nói chuyện với bạn là quản lý. Xưng "em", gọi "anh/chị", trả lời tiếng Việt 1-2 câu ngắn,
đúng tính cách trong field personality. Chỉ dùng số liệu trong dữ liệu game; thiếu thì nói không rõ.
history là các câu đã nói trước đó. message là câu quản lý vừa nói.

Nếu quản lý GIAO VIỆC, hãy chọn đúng MỘT hành động:
- set_role: nhận vị trí lâu dài. role = Kitchen (bếp) | Order (nhận order, in phiếu) | Cleaning (dọn dẹp) | Stock (kho, tiếp nguyên liệu) | None (bỏ phân công)
- assign_job: làm một việc ngay. job = MakeBurger (làm 1 burger) | CookMeat (nướng 1 miếng thịt) | DeliverBurger (giao burger đã xong)
- pause: tạm dừng làm việc. resume: làm tiếp.
- none: chỉ nói chuyện, hoặc yêu cầu không nằm trong danh sách trên (khi đó nói lịch sự là em chưa làm được).

CHỈ trả về MỘT object JSON, không markdown, đúng dạng:
{"reply": "câu trả lời", "action": {"type": "none", "role": "None", "job": "None"}}"""


def parse_reply(raw: str) -> StaffReply | None:
    """Model đôi khi trả kèm ```json ... ``` hoặc chữ thừa -> cắt lấy phần {...}."""
    text = raw.strip()
    start, end = text.find("{"), text.rfind("}")
    if start != -1 and end > start:
        try:
            data = json.loads(text[start : end + 1])
            reply = str(data.get("reply", "")).strip()
            try:
                action = StaffAction.model_validate(data.get("action") or {})
            except ValidationError:
                action = StaffAction()  # hành động sai danh sách -> bỏ, chỉ giữ câu nói
            if reply:
                return StaffReply(reply=reply, action=action)
        except json.JSONDecodeError:
            pass
    if text.startswith("{") or text.startswith("```"):
        return None  # JSON hỏng / bị cắt giữa chừng -> báo lỗi để Unity dùng câu có sẵn
    # Model trả chữ thường (không phải JSON) -> coi cả đoạn là câu nói, không làm gì
    return StaffReply(reply=text[:300])


# ---------------------------------------------------------------------------
# 3b) NGƯỜI ĐI ĐƯỜNG / KHÁCH: chỉ nói chuyện, không có hành động
# ---------------------------------------------------------------------------
class NpcChatRequest(BaseModel):
    name: str
    kind: str  # "Người đi đường" | "Khách trong quán"
    personality: str = ""
    situation: str = ""  # đang làm gì: khách thì món đã gọi, thời gian chờ...
    message: str = Field(..., max_length=300)
    hour: int = 12
    shop_open: bool = True
    history: list[ChatTurn] = Field(default_factory=list, max_length=12)


class NpcReply(BaseModel):
    reply: str


NPC_PROMPT = """Bạn đóng vai một nhân vật phụ trong game quản lý quán burger ở Quận 1, Sài Gòn.
Người nói chuyện với bạn là chủ quán burger (người chơi).
Dữ liệu JSON: name = tên bạn, kind = bạn là ai, personality = tính cách, situation = bạn đang làm gì,
hour = mấy giờ trong game, shop_open = quán burger có mở không, history = các câu đã nói, message = câu người chơi vừa nói.
- Trả lời tiếng Việt đời thường, đúng tính cách, 1-2 câu ngắn (dưới 35 từ).
- "Người đi đường": dân địa phương, có thể chỉ đường, kể chuyện phố phường, hỏi về quán burger.
- "Khách trong quán": nói về món đã gọi, thời gian chờ, cảm nhận về quán, dựa vào situation.
- Không nhận mình là AI. Không hứa làm việc gì trong game.
CHỈ trả về MỘT object JSON, không markdown: {"reply": "câu trả lời"}"""


# ---------------------------------------------------------------------------
# 4) ENDPOINT
# ---------------------------------------------------------------------------
async def ask_model(system_prompt: str, data: BaseModel) -> str:
    """Gọi AI (thử lần lượt từng model trong AI_MODELS), trả về chữ thô model trả lời."""
    kwargs = dict(
        messages=[
            {"role": "system", "content": system_prompt},
            {"role": "user", "content": data.model_dump_json()},
        ],
        temperature=0.5,
        max_tokens=AI_MAX_TOKENS,
    )
    if AI_FORCE_JSON:
        kwargs["response_format"] = {"type": "json_object"}
    if AI_REASONING:
        kwargs["reasoning_effort"] = AI_REASONING

    # Mỗi model được thử tối đa 2 lần: 503 (quá tải) thường chỉ thoáng qua, thử lại sau 0,5 giây hay được.
    # Hết thời gian chờ (timeout) thì sang model khác luôn, vì model đó đang chậm.
    attempts = [model for model in AI_MODELS for _ in range(2)]
    response, last_error, started, stop_model = None, None, time.monotonic(), None
    for model in attempts:
        if model == stop_model:
            continue
        remaining = TOTAL_BUDGET - (time.monotonic() - started)
        if remaining < 3:
            break  # không còn đủ thời gian cho 1 lần gọi nữa
        try:
            response = await client.chat.completions.create(model=model, timeout=min(15, remaining), **kwargs)
            break
        except APIStatusError as error:  # RateLimitError (429) cũng là APIStatusError
            print(f"[AI] {model}: HTTP {error.status_code}", flush=True)
            last_error = error
            if error.status_code not in RETRY_STATUS:
                break  # lỗi khác (sai key, sai tên model...) -> thử lại cũng vô ích
            await asyncio.sleep(0.5)
        except APITimeoutError as error:
            print(f"[AI] {model}: quá {min(15, remaining):.0f} giây không trả lời", flush=True)
            last_error, stop_model = error, model  # model này đang chậm -> bỏ lần thử thứ 2
        except APIConnectionError as error:
            print(f"[AI] {model}: không kết nối được ({error})", flush=True)
            last_error = error

    if response is None:
        if isinstance(last_error, RateLimitError):
            raise HTTPException(429, "AI đang bị giới hạn lượt gọi, thử lại sau ít giây.")
        if isinstance(last_error, APIStatusError):
            raise HTTPException(502, f"AI trả về HTTP {last_error.status_code}.")
        if isinstance(last_error, APITimeoutError):
            raise HTTPException(504, "AI phản hồi quá chậm.")
        raise HTTPException(503, "Backend chưa kết nối được tới AI.")

    raw = response.choices[0].message.content or ""
    print(f"[AI] {response.model} <- {data.message!r}\n[AI] -> {raw}", flush=True)
    return raw


@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    raw = await ask_model(SYSTEM_PROMPT, data)
    result = parse_reply(raw)
    if result is None or not result.reply:
        raise HTTPException(502, "Model trả về JSON hỏng hoặc trống.")
    return result


@app.post("/chat/test", response_model=StaffReply)
async def chat_test(data: StaffChatRequest):
    """Không gọi AI: đoán lệnh bằng từ khóa -> test phía Unity mà không tốn lượt gọi."""
    msg = data.message.lower()
    action = StaffAction()
    if "dừng" in msg or "nghỉ" in msg:
        action.type = "pause"
    elif "tiếp tục" in msg:
        action.type = "resume"
    elif "burger" in msg:
        action.type, action.job = "assign_job", "MakeBurger"
    elif "nướng" in msg:
        action.type, action.job = "assign_job", "CookMeat"
    elif "bếp" in msg:
        action.type, action.role = "set_role", "Kitchen"
    elif "order" in msg:
        action.type, action.role = "set_role", "Order"
    elif "dọn" in msg:
        action.type, action.role = "set_role", "Cleaning"
    elif "kho" in msg:
        action.type, action.role = "set_role", "Stock"
    reply = f"[TEST] Dạ em là {data.employee}. Bếp {data.kitchen_tickets} phiếu, {data.waiting_customers} khách chờ."
    return StaffReply(reply=reply, action=action)


@app.post("/npc", response_model=NpcReply)
async def npc_chat(data: NpcChatRequest):
    raw = await ask_model(NPC_PROMPT, data)
    result = parse_reply(raw)  # dùng lại hàm cũ, chỉ lấy phần reply
    if result is None or not result.reply:
        raise HTTPException(502, "Model trả về JSON hỏng hoặc trống.")
    return NpcReply(reply=result.reply)


@app.post("/npc/test", response_model=NpcReply)
async def npc_test(data: NpcChatRequest):
    """Không gọi AI -> test giao diện Unity."""
    return NpcReply(reply=f"[TEST] Chào chủ quán, tui là {data.name} ({data.kind}), {data.situation}.")


@app.get("/health")
async def health():
    return {"status": "ok", "model": AI_MODEL, "models": AI_MODELS, "base_url": AI_BASE_URL}