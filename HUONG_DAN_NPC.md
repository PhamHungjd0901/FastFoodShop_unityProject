# Hướng dẫn: Va chạm + nói chuyện với người đi đường và khách

> Làm tiếp sau [HUONG_DAN_AI.md](HUONG_DAN_AI.md), cần làm xong phần đó trước.
> Mỗi file có **phần A** (khúc code cũ, khúc mới, vì sao đổi) và **phần B** (nguyên file hoàn chỉnh để đối chiếu hoặc dán đè).

## Tính năng sau khi làm xong

| | Trước | Sau |
|---|---|---|
| Người đi đường, khách, nhân viên | Đi xuyên qua được | **Bị chặn lại** như đụng tường |
| Đụng vào người đi đường hoặc khách | Không có gì | Họ than 1 câu trên đầu: *"Ối! Đi đứng cẩn thận chút nha!"* |
| Đụng vào nhân viên | Không có gì | Góc màn hình báo *"Lan: Ối, sếp đi từ từ thôi kẻo đổ đồ!"* |
| Đứng chắn đường người đi bộ | Họ đi xuyên qua | Họ dừng lại, nói *"Cho tui đi nhờ chút nha!"*, chờ tối đa 3 giây rồi mới đi tiếp |
| Nhìn vào người đi đường hoặc khách | Không có gì | Hiện gợi ý **"F · Nói chuyện với Chú Ba (người đi đường)"** |
| Bấm F | Không có gì | Mở khung chat cuối màn hình. Gõ tự do, AI trả lời đúng vai và câu nói hiện trên đầu nhân vật |
| Người đi đường đi vào quán thành khách | Không liên quan | **Vẫn giữ tên, tính cách và nhớ chuyện đã nói ngoài đường** |
| Bấm Enter khi đang chat với nhân viên | Mở nhầm menu phím tắt (lỗi cũ) | Chỉ gửi tin nhắn |

## Ý tưởng chính (đọc trước cho dễ hiểu)

1. **Va chạm.** Game cũ cố ý xoá hết collider của nhân vật, vì collider sẽ chặn tia ngắm của người chơi và làm hỏng việc dựng NavMesh. Cách giải quyết:
   - Gắn một object con tên **"Thân va chạm"** có `CapsuleCollider`, đặt ở **layer 2 (Ignore Raycast)**.
   - Người chơi dùng `CharacterController`, vẫn va chạm với mọi layer nên vẫn bị chặn.
   - Tia ngắm (`Physics.Raycast` với `DefaultRaycastLayers`) và phần dựng NavMesh (`CustomerDirector.EnsureNavigation` bỏ qua layer 2) đều không thấy object này, nên logic cũ không bị ảnh hưởng.
2. **Biết người chơi đụng ai.** Unity tự gọi `OnControllerColliderHit(hit)` trên object có `CharacterController` mỗi khi nó đụng vào collider. Từ `hit.collider`, gọi `GetComponentInParent<NpcTalkable>()` là ra người bị đụng.
3. **Nói chuyện.** Cách làm giống chat với nhân viên, nhưng gọi endpoint mới là **`/npc`**. Endpoint này chỉ trả câu nói, không có hành động, vì người đi đường không nhận lệnh.
4. **Tự gắn vào game.** `NpcChatUI` dùng `[RuntimeInitializeOnLoadMethod]` để tự gắn vào người chơi khi mở scene `Restaurant_District1`. Vì vậy **không cần sửa scene hay file builder**.

## Danh sách việc

| Bước | File | Loại |
|---|---|---|
| 1 | `Backend/FastFoodAI/server.py` | Sửa 3 chỗ |
| 2 | Chạy lại và test backend | |
| 3 | `Assets/_Game/Scripts/AI/NpcTalkable.cs` | **File mới** |
| 4 | `Assets/_Game/Scripts/AI/NpcChatUI.cs` | **File mới** |
| 5 | `Assets/_Game/Scripts/Management/TownPedestrians.cs` | Sửa 4 chỗ |
| 6 | `Assets/_Game/Scripts/Management/CustomerDirector.cs` | Sửa 1 chỗ |
| 7 | `Assets/_Game/Scripts/Management/StaffTaskUI.cs` | Sửa 2 chỗ |
| 8 | `Assets/_Game/Scripts/UI/ContextInteractionHint.cs` | Sửa 1 chỗ |
| 9 | `Assets/_Game/Scripts/UI/ControlsMenu.cs` | Sửa 1 chỗ (lỗi phím Enter) |
| 10 | Chạy thử trong game | |

Làm **đúng thứ tự**: làm xong bước nào thì Unity biên dịch được bước đó, không có dòng đỏ ở giữa chừng.

---

# BƯỚC 1: `server.py`

> **Cập nhật (NPC hết trả lời lặp):** gemma2 bị chửi hoặc gặp câu vô nghĩa (ê, alo) thì hay chép lại câu đã nói, trông như câu có sẵn. Bản mới: `NPC_PROMPT` dặn đáp thẳng vào câu vừa nói, bị chửi thì phản ứng theo tính cách, có vài ví dụ; `npc_intro()` tính sẵn cách xưng hô theo chữ đầu của tên (Bác Sáu: bác/cháu, Chị Hoa: chị/em, Em Vy: em/anh); `/npc` thấy câu trả lời trùng câu cũ thì hỏi lại 1 lần. Cách nhanh nhất vẫn là dán đè cả file bằng bản ở mục 1B.

> **Cập nhật:** `server.py` giờ chạy AI bằng Ollama + `gemma2:9b` (xem Bước 0 trong `HUONG_DAN_AI.md`). Cách nhanh nhất là **dán đè cả file** bằng bản ở mục 1B. Các khúc trong 1A giữ lại để hiểu phần người đi đường; ở bản mới, `NPC_PROMPT` có thêm dòng cấm dấu ngoặc kép (nó làm JSON bị cắt), và `/npc` gọn hơn vì `ask_model` đã đọc JSON sẵn.

## 1A. Những khúc thay đổi

### Thay đổi 1: Dữ liệu và câu dặn AI cho người đi đường / khách
Ctrl+F tìm `# 4) ENDPOINT`. **Ngay phía trên** khối 3 dòng sau:
```python
# ---------------------------------------------------------------------------
# 4) ENDPOINT
# ---------------------------------------------------------------------------
```
dán thêm đoạn này:
```python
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
```
**Vì sao:**
- `NpcChatRequest` phải có **tên field trùng** với class `NpcChatRequest` bên C# (bước 4), nếu không backend báo lỗi 422.
- `ChatTurn` dùng lại class có sẵn của chat nhân viên.
- `NpcReply` chỉ có `reply`, không có `action`: người đi đường chỉ nói chuyện.
- Prompt riêng để AI đóng đúng vai: người đi đường nói chuyện phố, khách nói về món ăn.

### Thay đổi 2: Tách phần gọi AI ra hàm dùng chung
Phần gọi AI (thử từng model, bắt lỗi) đang nằm gọn trong hàm `chat`. Giờ `/npc` cũng cần y hệt phần đó, nên tách ra một hàm `ask_model` để **dùng chung, khỏi chép 2 lần**.

**CŨ** (đầu hàm `chat`, Ctrl+F: `async def chat`):
```python
@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    kwargs = dict(
        messages=[
            {"role": "system", "content": SYSTEM_PROMPT},
```
**MỚI:**
```python
async def ask_model(system_prompt: str, data: BaseModel) -> str:
    """Gọi AI (thử lần lượt từng model trong AI_MODELS), trả về chữ thô model trả lời."""
    kwargs = dict(
        messages=[
            {"role": "system", "content": system_prompt},
```
Giữ nguyên toàn bộ phần giữa (`kwargs`, vòng `for model in AI_MODELS`, `if response is None`). Chỉ sửa phần **cuối hàm**:

**CŨ:**
```python
    raw = response.choices[0].message.content or ""
    print(f"[AI] {response.model} | {data.employee} <- {data.message!r}\n[AI] -> {raw}", flush=True)
    result = parse_reply(raw)
```
**MỚI:**
```python
    raw = response.choices[0].message.content or ""
    print(f"[AI] {response.model} <- {data.message!r}\n[AI] -> {raw}", flush=True)
    return raw


@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    raw = await ask_model(SYSTEM_PROMPT, data)
    result = parse_reply(raw)
```
**Vì sao:**
- `ask_model` nhận **prompt** và **dữ liệu** làm tham số, nên nhân viên và người đi đường dùng chung được.
- Kiểu `data: BaseModel` nhận được mọi class pydantic, có thể là `StaffChatRequest` hoặc `NpcChatRequest`.
- Dòng `print` bỏ `data.employee`, vì người đi đường không có field `employee` (có `name`).
- Hàm `chat` giờ chỉ còn 2 việc: gọi `ask_model`, rồi `parse_reply`. Phần sau đó (`if result is None ...`, `return result`) giữ nguyên.

### Thay đổi 3: Thêm endpoint `/npc` và `/npc/test`
Ctrl+F tìm `@app.get("/health")`. **Ngay phía trên** dòng đó, dán:
```python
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


```
**Vì sao:**
- `parse_reply` dùng lại được vì nó chỉ cắt lấy `{...}` rồi đọc `reply`. Thiếu `action` thì nó tự cho là `none`.
- `/npc/test` không tốn lượt gọi AI, dùng khi bạn đặt `StaffCloudAI.UseTestEndpoint = true` trong Unity.

## 1B. File `server.py` hoàn chỉnh

<details><summary>Bấm để mở nguyên file</summary>

```python
import asyncio
import json
import os
import re
import time
import unicodedata
import urllib.request
from contextlib import asynccontextmanager
from typing import Literal

from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from openai import APIConnectionError, APIStatusError, APITimeoutError, AsyncOpenAI
from pydantic import BaseModel, Field

# ---------------------------------------------------------------------------
# 1) CẤU HÌNH: mặc định Ollama + gemma2:9b; file .env (không bắt buộc) để đổi model
# ---------------------------------------------------------------------------
load_dotenv()
# Mặc định: Ollama chạy trên máy, model gemma2:9b -> không cần API key, không cần internet.
# Muốn đổi model / chỗ chạy thì ghi vào .env (vd AI_MODEL=qwen2.5:7b), không cần sửa code.
AI_BASE_URL = os.getenv("AI_BASE_URL", "http://localhost:11434/v1")
# Có thể ghi nhiều model, cách nhau dấu phẩy: model đầu lỗi -> thử model sau
AI_MODELS = [m.strip() for m in os.getenv("AI_MODEL", "gemma2:9b").split(",") if m.strip()]
AI_MODEL = AI_MODELS[0]
AI_API_KEY = os.getenv("AI_API_KEY", "ollama")  # Ollama không kiểm tra key, chỉ cần có chữ
AI_MAX_TOKENS = int(os.getenv("AI_MAX_TOKENS", "1024"))
AI_REASONING = os.getenv("AI_REASONING", "")  # Ollama không hiểu reasoning_effort -> để trống
AI_FORCE_JSON = os.getenv("AI_FORCE_JSON", "1") == "1"  # bắt model trả JSON. LM Studio: đặt 0
AI_KEEP_WARM = os.getenv("AI_KEEP_WARM", "1") == "1"  # giữ model nằm sẵn trong GPU (xem keep_warm)

# max_retries=0: tự thử lại thì chậm (SDK mặc định thử lại 2 lần) -> để vòng lặp trong ask_model tự xử lý
client = AsyncOpenAI(base_url=AI_BASE_URL, api_key=AI_API_KEY, max_retries=0)
RETRY_STATUS = {500, 502, 503, 504}  # lỗi thoáng qua phía Ollama -> đáng thử lại
TOTAL_BUDGET = 20  # giây: phải trả lời trước khi Unity hết kiên nhẫn (timeout 25 giây)
CALL_TIMEOUT = 15  # giây tối đa cho 1 lần gọi


async def keep_warm():
    """Ollama tự xả model sau 5 phút rảnh, nạp lại mất ~27 giây (quá lâu, Unity chỉ chờ 25 giây)
    -> lúc bật backend nạp model sẵn, rồi cứ 4 phút nhắc Ollama giữ model trong GPU."""
    url = AI_BASE_URL.rstrip("/").removesuffix("/v1") + "/api/generate"
    ok_before = None
    while True:
        for model in AI_MODELS:
            body = json.dumps({"model": model, "prompt": "", "keep_alive": "10m"}).encode()
            request = urllib.request.Request(url, body, {"Content-Type": "application/json"})
            try:
                await asyncio.to_thread(lambda: urllib.request.urlopen(request, timeout=120).read())
                ok = True
            except Exception as error:  # Ollama chưa bật -> chỉ báo 1 lần, 4 phút sau thử lại
                ok = False
                if ok_before is not False:
                    print(f"[AI] chưa nạp được {model} ({error}). Ollama đã bật chưa?", flush=True)
            if ok and ok_before is not True:
                print(f"[AI] {model} đã nạp sẵn vào GPU -> chat được rồi", flush=True)
            ok_before = ok
        await asyncio.sleep(240)


@asynccontextmanager
async def lifespan(_: FastAPI):
    task = asyncio.create_task(keep_warm()) if AI_KEEP_WARM else None
    yield
    if task:
        task.cancel()


app = FastAPI(title="FastFood AI", lifespan=lifespan)
print(f"[AI] {', '.join(AI_MODELS)} @ {AI_BASE_URL}", flush=True)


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
    # Sổ sách hôm nay (Unity cũ không gửi -> để mặc định, câu tình hình bỏ qua phần này)
    clock: str = ""
    sales: int = 0
    missed: int = 0
    revenue: int = 0
    profit: float = 0
    money: int = 0
    last_report: str = ""
    staff: list[StaffInfo] = []
    history: list[ChatTurn] = []
    game_reply: str = ""


# ---------------------------------------------------------------------------
# 3) DỮ LIỆU trả về Unity: câu nói + 1 hành động (chỉ được chọn trong danh sách)
# ---------------------------------------------------------------------------
class OrderLine(BaseModel):
    """1 dòng trong đơn nhập hàng: món + số thùng (giống giỏ hàng trên PC: tối đa 3 thùng mỗi món)."""
    item: Literal["Beef", "Bun", "Lettuce", "Cheese", "Tomato", "Sauce", "Potato", "DrinkBase", "Cup"]
    qty: int = Field(1, ge=1, le=3)


class StaffAction(BaseModel):
    type: Literal["none", "set_role", "assign_job", "pause", "resume", "order_stock"] = "none"
    role: Literal["None", "Kitchen", "Order", "Cleaning", "Stock"] = "None"
    job: Literal["None", "MakeBurger", "CookMeat", "DeliverBurger"] = "None"
    items: list[OrderLine] = []  # chỉ dùng cho order_stock. Rỗng = Unity tự mua các món sắp hết


class StaffReply(BaseModel):
    reply: str
    action: StaffAction = StaffAction()


SYSTEM_PROMPT = """Bạn đóng vai một nhân viên quán thức ăn nhanh ở Quận 1 (trong game).
Người nói chuyện với bạn là quản lý. Xưng "em", gọi "anh/chị", trả lời tiếng Việt 1-2 câu ngắn,
đúng tính cách trong field personality. Chỉ dùng số liệu trong TÌNH HÌNH QUÁN; thiếu thì nói không rõ, không bịa số.
Hỏi về số đơn, doanh thu, lời lỗ, tiền quán thì PHẢI nói đúng con số (kèm $) trong TÌNH HÌNH QUÁN, không trả lời chung chung.
history là các câu đã nói trước đó. message là câu quản lý vừa nói.

Nếu quản lý GIAO VIỆC, hãy chọn đúng MỘT hành động:
- set_role: nhận vị trí lâu dài. role = Kitchen (bếp) | Order (nhận order, in phiếu) | Cleaning (dọn dẹp) | Stock (kho, tiếp nguyên liệu) | None (bỏ phân công)
- assign_job: làm một việc ngay. job = MakeBurger (làm 1 burger) | CookMeat (nướng 1 miếng thịt) | DeliverBurger (giao burger đã xong)
- pause: tạm dừng làm việc. resume: làm tiếp.
- order_stock: gọi nhà cung cấp MUA THÊM nguyên liệu (trừ tiền quán, xe tải giao ra sân sau).
  items = danh sách {"item", "qty"}: item = Beef (thịt bò) | Bun (bánh burger) | Lettuce (rau) | Cheese (phô mai) | Tomato (cà chua)
  | Sauce (sốt) | Potato (khoai tây) | DrinkBase (nước nền) | Cup (ly giấy); qty = số thùng, 1 đến 3.
  Quản lý không nói món nào thì items = [] (tự mua các món sắp hết). Khác với Stock: Stock chỉ chuyển hàng CÓ SẴN trong kho vào bếp.
- none: chỉ nói chuyện, hỏi thăm, hoặc yêu cầu không nằm trong danh sách trên (khi đó nói lịch sự là em chưa làm được).
QUY TẮC: nếu reply nói em sẽ làm một việc trong danh sách thì action PHẢI là đúng việc đó, không được để none.

VÍ DỤ (message -> JSON):
"em qua đứng quầy order đi" -> {"reply": "Dạ, em qua quầy order liền ạ.", "action": {"type": "set_role", "role": "Order", "job": "None"}}
"vào bếp phụ anh" -> {"reply": "Dạ em vào bếp ngay.", "action": {"type": "set_role", "role": "Kitchen", "job": "None"}}
"lau dọn quán giùm anh" -> {"reply": "Dạ để em dọn cho sạch.", "action": {"type": "set_role", "role": "Cleaning", "job": "None"}}
"ra kho tiếp nguyên liệu đi" -> {"reply": "Dạ em ra kho liền.", "action": {"type": "set_role", "role": "Stock", "job": "None"}}
"làm cho anh cái burger" -> {"reply": "Có ngay một burger ạ!", "action": {"type": "assign_job", "role": "None", "job": "MakeBurger"}}
"nướng thêm miếng thịt đi" -> {"reply": "Dạ em nướng liền.", "action": {"type": "assign_job", "role": "None", "job": "CookMeat"}}
"bưng burger ra cho khách" -> {"reply": "Dạ em đem ra liền.", "action": {"type": "assign_job", "role": "None", "job": "DeliverBurger"}}
"em nghỉ tay chút đi" -> {"reply": "Dạ em cảm ơn anh.", "action": {"type": "pause", "role": "None", "job": "None"}}
"thôi làm tiếp đi em" -> {"reply": "Dạ em làm tiếp đây.", "action": {"type": "resume", "role": "None", "job": "None"}}
"gọi thêm 3 thùng thịt với 2 thùng bánh đi" -> {"reply": "Dạ em gọi hàng liền ạ.", "action": {"type": "order_stock", "role": "None", "job": "None", "items": [{"item": "Beef", "qty": 3}, {"item": "Bun", "qty": 2}]}}
"hết hàng rồi, đi nhập nguyên liệu đi em" -> {"reply": "Dạ em đặt mấy món sắp hết liền.", "action": {"type": "order_stock", "role": "None", "job": "None", "items": []}}
"hôm nay em mệt không?" -> {"reply": "Dạ cũng hơi mệt mà vẫn ổn anh ạ.", "action": {"type": "none", "role": "None", "job": "None"}}
"đi mua cà phê cho anh" -> {"reply": "Dạ cái này em chưa làm được rồi anh ơi.", "action": {"type": "none", "role": "None", "job": "None"}}

Trong câu trả lời KHÔNG dùng dấu ngoặc kép ("), cần trích tên thì dùng ngoặc đơn (').
CHỈ trả về MỘT object JSON, không markdown, đúng dạng:
{"reply": "câu trả lời", "action": {"type": "none", "role": "None", "job": "None"}}"""


def status_text(data: StaffChatRequest) -> str:
    """Viết sẵn số liệu thành câu: model nhỏ đọc câu dễ hơn đọc JSON -> bớt bịa số."""
    others = "; ".join(f"{s.name}: {s.role}, {'đang nghỉ' if s.paused else s.activity or 'đang chờ việc'}"
                       for s in data.staff if s.name != data.employee) or "không rõ"
    money = "doanh thu, lời lỗ, tiền quán: không rõ. "
    if data.clock:  # Unity có gửi sổ sách
        report = ". ".join(line.strip(" .") for line in data.last_report.splitlines() if line.strip())
        money = (f"Bây giờ là {data.clock}. Hôm nay quán đã bán {data.sales} đơn, {data.missed} khách bỏ đi, "
                 f"doanh thu ${data.revenue}, lãi/lỗ ${data.profit:.1f} (doanh thu trừ giá vốn và chi phí). "
                 f"Tiền quán đang có ${data.money}. Báo cáo kết ca gần nhất: {report or 'chưa có'}. ")
    return (f"TÌNH HÌNH QUÁN: {money}quán đang {'mở cửa' if data.shop_open else 'đóng cửa'}. "
            f"Bếp còn {data.kitchen_tickets} phiếu chưa làm. {data.waiting_customers} khách đang chờ. "
            f"{data.dirty_spots} chỗ bẩn cần dọn. Kho: {data.inventory or 'không rõ'}. "
            f"Bạn là {data.employee}, vị trí {data.role}, "
            f"{'đang tạm nghỉ' if data.paused else 'đang: ' + (data.activity or 'chờ việc')}. "
            f"Nhân viên khác: {others}.")


# Model hay ghi vị trí bằng tiếng Việt ("Bếp", "Kho") hoặc sai hoa thường -> đổi về tên Unity hiểu
ROLE_NAMES = {"kitchen": "Kitchen", "bếp": "Kitchen", "order": "Order", "order và in phiếu": "Order",
              "quầy": "Order", "cleaning": "Cleaning", "dọn dẹp": "Cleaning", "dọn": "Cleaning",
              "stock": "Stock", "kho": "Stock", "kho và tiếp nguyên liệu": "Stock",
              "none": "None", "chưa phân công": "None", "": "None"}
JOB_NAMES = {"makeburger": "MakeBurger", "cookmeat": "CookMeat", "deliverburger": "DeliverBurger",
             "none": "None", "": "None"}
ITEM_NAMES = {"beef": "Beef", "thịt": "Beef", "thịt bò": "Beef", "bò": "Beef",
              "bun": "Bun", "bánh": "Bun", "bánh mì": "Bun", "bánh burger": "Bun", "bánh mì burger": "Bun",
              "lettuce": "Lettuce", "rau": "Lettuce", "xà lách": "Lettuce", "rau xà lách": "Lettuce",
              "cheese": "Cheese", "phô mai": "Cheese", "tomato": "Tomato", "cà chua": "Tomato",
              "sauce": "Sauce", "sốt": "Sauce", "ketchup": "Sauce", "sốt ketchup": "Sauce",
              "potato": "Potato", "khoai": "Potato", "khoai tây": "Potato",
              "drinkbase": "DrinkBase", "nước nền": "DrinkBase", "cup": "Cup", "ly": "Cup", "ly giấy": "Cup"}


def clean_items(raw_items) -> list[OrderLine] | None:
    """Đổi tên món (kể cả tiếng Việt) về tên Unity hiểu, gộp món trùng, số thùng 1-3.
    Trả None nếu model có ghi món nhưng không món nào có trong danh mục (vd 'cà phê') -> không mua."""
    if not isinstance(raw_items, list) or not raw_items:
        return []  # không nói món nào -> Unity tự mua món sắp hết
    boxes: dict[str, int] = {}
    for entry in raw_items:
        if not isinstance(entry, dict):
            continue
        name = ITEM_NAMES.get(unicodedata.normalize("NFC", str(entry.get("item") or "")).strip().lower())
        try:
            qty = int(entry.get("qty") or 1)
        except (TypeError, ValueError):
            qty = 1
        if name:
            boxes[name] = max(1, min(3, boxes.get(name, 0) + qty))
    return [OrderLine(item=k, qty=v) for k, v in boxes.items()] or None


def clean_action(raw) -> StaffAction:
    """Sửa hành động model trả về cho đúng danh sách. Sai mà không sửa được -> none (chỉ giữ câu nói)."""
    if not isinstance(raw, dict):
        return StaffAction()
    kind = str(raw.get("type") or "none").strip().lower()
    role = ROLE_NAMES.get(unicodedata.normalize("NFC", str(raw.get("role") or "None")).strip().lower())
    job = JOB_NAMES.get(str(raw.get("job") or "None").strip().lower())
    if kind == "set_role":
        return StaffAction(type="set_role", role=role) if role else StaffAction()
    if kind == "assign_job":
        return StaffAction(type="assign_job", job=job) if job and job != "None" else StaffAction()
    if kind in ("pause", "resume"):  # nghỉ / làm tiếp không cần role, job -> bỏ phần thừa
        return StaffAction(type=kind)
    if kind == "order_stock":
        items = clean_items(raw.get("items"))
        return StaffAction(type="order_stock", items=items) if items is not None else StaffAction()
    return StaffAction()


def parse_reply(raw: str) -> StaffReply | None:
    """Model đôi khi trả kèm ```json ... ``` hoặc chữ thừa -> cắt lấy phần {...}."""
    text = raw.strip()
    start, end = text.find("{"), text.rfind("}")
    if start != -1 and end > start:
        try:
            data = json.loads(text[start : end + 1])
            reply = str(data.get("reply", ""))
            if reply != reply.rstrip():
                return None  # câu bị cắt giữa chừng ("Dạ, gần đây quán cà phê ") -> hỏi lại
            reply = reply.strip()
            action = clean_action(data.get("action"))
            if reply:
                return StaffReply(reply=reply, action=action)
        except json.JSONDecodeError:
            pass
    if text.startswith("{") or text.startswith("```"):
        return None  # JSON hỏng / bị cắt giữa chừng -> báo lỗi để Unity dùng câu có sẵn
    # Model trả chữ thường (không phải JSON) -> coi cả đoạn là câu nói, không làm gì
    return StaffReply(reply=text[:300])


# ---------------------------------------------------------------------------
# 3a) ĐOÁN LỆNH BẰNG TỪ KHÓA: lưới an toàn khi model trả action "none" dù quản lý đã giao việc
# ---------------------------------------------------------------------------
def strip_accents(text: str) -> str:
    """'Dọn quán' -> 'don quan' (cho người gõ không dấu)."""
    text = unicodedata.normalize("NFD", text.replace("đ", "d").replace("Đ", "D"))
    return "".join(c for c in text if unicodedata.category(c) != "Mn")


# (hành động, từ khóa có dấu, từ khóa không dấu). Xét từ trên xuống, gặp cái nào trước lấy cái đó.
# Không dấu phải ghi riêng: "don" vừa là "dọn" vừa là "đơn", "lau" vừa là "lau" vừa là "lâu".
KEYWORDS = [
    (("resume", "None", "None"), ["làm tiếp", "tiếp tục", "làm lại đi", "quay lại làm", "làm việc lại"],
     ["lam tiep", "tiep tuc", "quay lai lam", "lam viec lai"]),
    (("pause", "None", "None"), ["nghỉ tay", "nghỉ chút", "nghỉ ngơi", "nghỉ đi", "nghỉ xíu", "tạm dừng", "dừng tay", "dừng lại"],
     ["nghi tay", "nghi chut", "nghi ngoi", "nghi xiu", "tam dung", "dung tay"]),
    (("assign_job", "None", "DeliverBurger"), ["giao burger", "giao món", "giao bánh", "bưng", "ra món", "đem món", "đem burger"],
     ["giao burger", "giao mon", "bung mon", "bung burger", "dem burger"]),
    # mua / nhập + tên hàng (không bắt "đi mua" trơn, kẻo "đi mua cà phê" thành nhập hàng)
    (("order_stock", "None", "None"),
     [r"(mua|nhập|đặt|gọi) (thêm )?(\S+ ){0,3}(hàng|nguyên liệu|thịt|bò|bánh|rau|phô mai|cà chua|sốt|khoai|nước nền|ly)"],
     [r"(mua|nhap|dat|goi) (them )?(\S+ ){0,3}(hang|nguyen lieu|thit|bo|banh|rau|pho mai|ca chua|sot|khoai|nuoc nen|ly)"]),
    (("assign_job", "None", "CookMeat"), ["nướng"], ["nuong"]),
    (("assign_job", "None", "MakeBurger"), [r"làm (\S+ ){0,4}(burger|bánh)"], [r"lam (\S+ ){0,4}burger"]),
    (("set_role", "Kitchen", "None"), ["vào bếp", "phụ bếp", "đứng bếp", "lo bếp", "xuống bếp", "qua bếp", "trong bếp"],
     ["vao bep", "phu bep", "dung bep", "lo bep", "xuong bep", "qua bep"]),
    (("set_role", "Order", "None"), ["order", "thu ngân", "đứng quầy", "in phiếu"], ["order", "thu ngan", "dung quay"]),
    (("set_role", "Cleaning", "None"), ["dọn", "lau", "quét", "vệ sinh", "rửa"], ["don dep", "lau don", "quet", "ve sinh"]),
    (("set_role", "Stock", "None"), ["kho", "tiếp hàng", "nguyên liệu"], ["kho", "tiep hang", "nguyen lieu"]),
]
NOT_AN_ORDER = (["đừng", "không", "chưa", "khỏi", "sao", "hả"],  # câu phủ định / câu hỏi -> không đoán
                ["khong", "chua", "khoi", "dung co"])


def guess_action(message: str) -> StaffAction:
    text = unicodedata.normalize("NFC", message.lower())
    plain = strip_accents(text)
    typed_accents = text != plain  # có gõ dấu -> so với bảng có dấu, không thì bảng không dấu
    target = text if typed_accents else plain

    def found(patterns: list[str]) -> bool:  # \b = trọn từ: "kho" không khớp "khoai"
        return any(re.search(rf"\b(?:{p})\b", target) for p in patterns)

    if "?" in text or found(NOT_AN_ORDER[0 if typed_accents else 1]):
        return StaffAction()
    for (kind, role, job), accented, unaccented in KEYWORDS:
        if found(accented if typed_accents else unaccented):
            return StaffAction(type=kind, role=role, job=job)
    return StaffAction()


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
- LUÔN đáp thẳng vào message vừa nói, không lảng sang chuyện khác. KHÔNG lặp lại câu mình đã nói trong history.
- Câu cụt, vô nghĩa (ê, alo, hả...) -> hỏi lại người chơi cần gì.
- Bị chửi, nói tục, gây sự -> phản ứng đúng tính cách: khó chịu, nhắc ăn nói đàng hoàng, hoặc bảo thôi đi; không chửi tục lại.
- Hỏi chuyện riêng (gia đình, tên tuổi, nghề nghiệp...) -> trả lời theo vai, tự nghĩ chi tiết đời thường.
- Xưng hô đúng dòng XƯNG HÔ ở đầu tin nhắn, giữ nguyên suốt cuộc nói chuyện.
VÍ DỤ của một ông bác (xưng bác, gọi cháu; chỉ để hiểu ý, tự nghĩ câu khác, đừng chép):
"alo" -> {"reply": "Gì vậy cháu, kêu bác có chuyện chi?"}
"đồ ngu" -> {"reply": "Ăn nói vậy coi sao được, bác không nói chuyện với cháu nữa đâu."}
"nhà bác ở đâu" -> {"reply": "Nhà bác trong hẻm Tôn Thất Đạm, đi bộ ra đây có năm phút."}
- Trong câu trả lời KHÔNG dùng dấu ngoặc kép ("), cần trích tên thì dùng ngoặc đơn (').
CHỈ trả về MỘT object JSON, không markdown: {"reply": "câu trả lời"}"""


ADDRESS = {"bác": ("bác", "cháu"), "chú": ("chú", "cháu"), "cô": ("cô", "cháu"), "dì": ("dì", "cháu"),
           "ông": ("ông", "cháu"), "bà": ("bà", "cháu"), "anh": ("anh", "em"), "chị": ("chị", "em"),
           "em": ("em", "anh"), "bé": ("con", "chú")}


def npc_intro(data: "NpcChatRequest") -> str:
    """Model hay lẫn ai là bác ai là cháu -> tính sẵn cách xưng hô theo chữ đầu của tên."""
    first = unicodedata.normalize("NFC", data.name).split()[0].lower() if data.name.strip() else ""
    me, you = ADDRESS.get(first, ("tôi", "bạn"))
    return f"XƯNG HÔ: bạn là {data.name}, tự xưng '{me}', gọi người chơi là '{you}'. Không đổi cách xưng hô."


def same_text(a: str, b: str) -> bool:
    """So 2 câu bỏ qua hoa thường, dấu câu, khoảng trắng."""
    clean = lambda s: re.sub(r"\W+", " ", s.lower()).strip()
    return clean(a) == clean(b)


# ---------------------------------------------------------------------------
# 4) ENDPOINT
# ---------------------------------------------------------------------------
async def ask_model(system_prompt: str, data: BaseModel, intro: str = "", temperature: float = 0.5) -> StaffReply:
    """Gọi AI, trả về câu trả lời đã đọc xong. JSON hỏng / bị cắt thì hỏi lại."""
    user_text = (intro + "\n" if intro else "") + data.model_dump_json()
    kwargs = dict(
        messages=[{"role": "system", "content": system_prompt}, {"role": "user", "content": user_text}],
        temperature=temperature,
        max_tokens=AI_MAX_TOKENS,
    )
    if AI_FORCE_JSON:
        kwargs["response_format"] = {"type": "json_object"}
    if AI_REASONING:
        kwargs["reasoning_effort"] = AI_REASONING

    # Mỗi model thử tối đa 2 lần (JSON hỏng / lỗi 5xx thoáng qua thì lần 2 thường được).
    # Quá thời gian thì bỏ model đó. Không kết nối được / sai tên model thì dừng luôn.
    attempts = [model for model in AI_MODELS for _ in range(2)]
    last_error, started, skip_model = None, time.monotonic(), None
    for model in attempts:
        if model == skip_model:
            continue
        remaining = TOTAL_BUDGET - (time.monotonic() - started)
        if remaining < 3:
            break  # không còn đủ thời gian cho 1 lần gọi nữa
        wait = min(CALL_TIMEOUT, remaining)
        try:
            response = await client.chat.completions.create(model=model, timeout=wait, **kwargs)
            raw = response.choices[0].message.content or ""
            print(f"[AI] {response.model} <- {data.message!r}\n[AI] -> {raw}", flush=True)
            result = parse_reply(raw)
            if result is not None and result.reply:
                return result
            print(f"[AI] {model}: JSON hỏng hoặc bị cắt, hỏi lại", flush=True)
            last_error = ValueError("JSON hỏng")
        except APIStatusError as error:
            print(f"[AI] {model}: HTTP {error.status_code}", flush=True)
            last_error = error
            if error.status_code not in RETRY_STATUS:
                break  # 404 = chưa tải model này -> thử lại cũng vô ích
            await asyncio.sleep(0.5)
        except APITimeoutError as error:
            print(f"[AI] {model}: quá {wait:.0f} giây không trả lời", flush=True)
            last_error, skip_model = error, model  # model này đang chậm -> bỏ lần thử thứ 2
        except APIConnectionError as error:
            print(f"[AI] không kết nối được {AI_BASE_URL} ({error})", flush=True)
            last_error = error
            break  # Ollama chưa bật -> thử lại cũng vô ích

    if isinstance(last_error, ValueError):
        raise HTTPException(502, "Model trả về JSON hỏng hoặc trống.")
    if isinstance(last_error, APIStatusError) and last_error.status_code == 404:
        raise HTTPException(502, f"Ollama chưa có model {AI_MODEL}. Chạy: ollama pull {AI_MODEL}")
    if isinstance(last_error, APIStatusError):
        raise HTTPException(502, f"AI trả về HTTP {last_error.status_code}.")
    if isinstance(last_error, APITimeoutError):
        raise HTTPException(504, "AI phản hồi quá chậm (model có thể đang nạp vào GPU, thử lại sau ít giây).")
    raise HTTPException(503, f"Không kết nối được Ollama ở {AI_BASE_URL}. Ollama đã bật chưa?")


@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    result = await ask_model(SYSTEM_PROMPT, data, intro=status_text(data))
    if result.action.type == "none":
        guessed = guess_action(data.message)  # model quên chọn việc -> đoán theo từ khóa
        if guessed.type != "none":
            print(f"[AI] từ khóa -> {guessed.type} {guessed.role} {guessed.job}", flush=True)
            result.action = guessed
    return result


@app.post("/chat/test", response_model=StaffReply)
async def chat_test(data: StaffChatRequest):
    """Không gọi AI: đoán lệnh bằng từ khóa -> test phía Unity mà không tốn lượt gọi."""
    reply = f"[TEST] Dạ em là {data.employee}. Bếp {data.kitchen_tickets} phiếu, {data.waiting_customers} khách chờ."
    return StaffReply(reply=reply, action=guess_action(data.message))


@app.post("/npc", response_model=NpcReply)
async def npc_chat(data: NpcChatRequest):
    started = time.monotonic()
    intro = npc_intro(data)
    result = await ask_model(NPC_PROMPT, data, intro=intro)  # dùng chung hàm đọc JSON, chỉ lấy phần reply
    said = [turn.text for turn in data.history if turn.speaker == "npc"]
    # còn dư thời gian (Unity chờ 25 giây) mới hỏi lại
    if time.monotonic() - started < 8 and any(same_text(result.reply, old) for old in said):
        # Bí (thường do bị chửi / câu vô nghĩa) -> model chép lại câu cũ. Hỏi lại 1 lần, dặn rõ đừng lặp.
        print("[AI] NPC lặp lại câu cũ, hỏi lại", flush=True)
        note = intro + "\nCâu bạn ĐÃ NÓI, KHÔNG được lặp lại: " + " | ".join(said[-3:]) + ". Hãy đáp thẳng vào message."
        try:
            again = await ask_model(NPC_PROMPT, data, intro=note, temperature=0.9)
            if not any(same_text(again.reply, old) for old in said):
                result = again
        except HTTPException:
            pass  # hỏi lại lỗi -> giữ câu cũ còn hơn không có gì
    return NpcReply(reply=result.reply)


@app.post("/npc/test", response_model=NpcReply)
async def npc_test(data: NpcChatRequest):
    """Không gọi AI -> test giao diện Unity."""
    return NpcReply(reply=f"[TEST] Chào chủ quán, tui là {data.name} ({data.kind}), {data.situation}.")


@app.get("/health")
async def health():
    return {"status": "ok", "model": AI_MODEL, "models": AI_MODELS, "base_url": AI_BASE_URL}
```
</details>

---

# BƯỚC 2: Chạy lại và test backend

Bấm đúp `Backend\FastFoodAI\chay_backend.bat` (đang chạy thì đóng cửa sổ rồi mở lại), chờ dòng *đã nạp sẵn vào GPU*. Hoặc gõ lệnh, có `--reload` thì tự nạp lại sau mỗi lần `Ctrl + S`:
```powershell
cd Backend\FastFoodAI; .\.venv\Scripts\uvicorn.exe server:app --port 8011 --reload
```
Mở http://127.0.0.1:8011/docs. Giờ sẽ thấy thêm **POST /npc**. Bấm **Try it out**, dán JSON dưới đây rồi bấm **Execute**:
```json
{"name":"Chú Ba","kind":"Người đi đường","personality":"thích kể chuyện phố phường, hay than kẹt xe","situation":"đang đi bộ trên vỉa hè Quận 1","message":"Chú ơi, gần đây có chỗ nào đẹp để đi chơi không?","hour":18,"shop_open":true,"history":[]}
```
Kết quả mình đã chạy thử: `"Trời chiều Sài Gòn ra công viên Bạch Đằng hóng gió là hết ý, mà kẹt xe mệt nghỉ luôn con ơi!"` (câu trả lời mỗi lần mỗi khác, gemma2:9b mất khoảng 1 giây)

Thử lại **POST /chat** của nhân viên một lần, để chắc phần chat nhân viên vẫn chạy sau khi tách hàm.

---

# BƯỚC 3: `NpcTalkable.cs` (FILE MỚI)

Vào thư mục `Assets/_Game/Scripts/AI`, chuột phải chọn **Create → C# Script**, đặt tên `NpcTalkable`, xoá hết nội dung rồi dán file ở 3B.

## 3A. File này làm gì

Gắn lên **mỗi người đi đường và mỗi khách**. Nó giữ:

| Thành phần | Dùng để |
|---|---|
| `static List<NpcTalkable> All` | Danh sách mọi nhân vật nói chuyện được. `NpcChatUI` duyệt danh sách này để tìm người gần nhất, **nhanh hơn** `FindObjectsByType` mỗi frame |
| `static Transform Player` | Vị trí người chơi, dùng để biết người chơi có chắn đường không |
| `displayName`, `kind`, `personality` | Tên, vai, tính cách, chọn ngẫu nhiên khi tạo. Được gửi lên AI |
| `Func<string> situation` | Một **hàm** trả về "đang làm gì". Khách sẽ gán hàm đọc món đã gọi và thời gian chờ (bước 6). Dùng hàm thay cho chuỗi để mỗi lần hỏi đều lấy **số liệu mới nhất** |
| `history` | Nhớ 6 câu gần nhất, giống nhân viên |
| `Attach(...)` | Gắn component, gắn thân va chạm, chọn tên và tính cách. Chỉ cần 1 dòng ở nơi tạo nhân vật |
| `AddBody(...)` | Tạo object con **"Thân va chạm"**: layer 2, `CapsuleCollider`, `Rigidbody` kinematic. Nhân viên cũng dùng hàm này |
| `ShouldWait(heading)` | Người đi đường hỏi "có nên đứng lại không?": đang nói chuyện thì **có**. Người chơi đứng trong 1,1 m **phía trước** thì **có, nhưng tối đa 3 giây** |
| `Bumped()` | Bị đụng thì than 1 câu, mỗi 5 giây tối đa 1 lần |
| `Say(text)` | Hiện chữ `TextMeshPro` trên đầu, luôn quay về camera |
| `CopyFrom(other)` | Người đi đường vào quán thành khách thì chép tên, tính cách và lịch sử sang |

**Vì sao cần `Rigidbody` kinematic?** Collider gắn trên vật **đang di chuyển** mà không có Rigidbody thì Unity coi là "collider tĩnh bị dời chỗ", tốn công tính lại và có thể trễ 1 frame. Thêm Rigidbody kinematic (không rơi, không bị đẩy) để Unity biết đây là vật động.

**Vì sao `Vector3.Dot(heading, toPlayer.normalized) > .5f`?** Tích vô hướng của 2 vector đơn vị bằng cos của góc giữa chúng. Lớn hơn 0,5 nghĩa là góc nhỏ hơn 60°, tức người chơi đang ở **phía trước** chứ không phải bên cạnh hay phía sau.

## 3B. File `NpcTalkable.cs` hoàn chỉnh

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FastFoodPrototype
{
    // Gắn lên người đi đường và khách: có thân va chạm, có tên + tính cách, biết nói 1 câu trên đầu.
    public sealed class NpcTalkable : MonoBehaviour
    {
        public static readonly List<NpcTalkable> All = new List<NpcTalkable>(); // NpcChatUI dò trong danh sách này
        public static Transform Player; // NpcChatUI gán khi vào scene

        public string displayName, kind, personality;
        public Func<string> situation;   // "đang làm gì" -> gửi cho AI (khách: món đã gọi, thời gian chờ...)
        public bool turnToPlayer = true; // khách đi bằng NavMeshAgent thì không tự xoay (để agent điều khiển)
        public bool InConversation;      // đang nói chuyện với người chơi -> đứng yên
        public readonly List<StaffCloudAI.ChatTurn> history = new List<StaffCloudAI.ChatTurn>();

        TextMeshPro bubble;
        float bubbleUntil, nextBumpLine, blockedFor, bubbleHeight = 2.15f;

        static readonly string[] FirstNames = { "Chú Ba", "Cô Tư", "Anh Minh", "Chị Hoa", "Bác Sáu", "Em Vy", "Anh Tuấn", "Chị Ngọc", "Ông Năm", "Bé Na", "Anh Khoa", "Chị Thảo" };
        static readonly string[] Personalities =
        {
            "vui vẻ, hay hỏi han, nói giọng Sài Gòn",
            "vội vàng, trả lời cụt lủn vì đang trễ giờ",
            "hiền lành, lễ phép, hơi nhút nhát",
            "thích kể chuyện phố phường, hay than kẹt xe",
            "sành ăn, hay chê khen đồ ăn thẳng thắn",
            "học sinh sinh viên, nói chuyện kiểu giới trẻ",
        };
        static readonly string[] BumpLines = { "Ối! Đi đứng cẩn thận chút nha!", "Á, xin lỗi, tui không thấy!", "Trời đất, đụng trúng tui rồi nè!", "Ê ê, từ từ thôi bạn ơi!", "Ui da… không sao, không sao." };

        // Gắn component + thân va chạm. Gọi ở chỗ game tạo nhân vật (TownPedestrians, CustomerDirector).
        public static NpcTalkable Attach(GameObject go, string kind, float bubbleHeight, bool turnToPlayer)
        {
            var npc = go.AddComponent<NpcTalkable>();
            npc.kind = kind;
            npc.bubbleHeight = bubbleHeight;
            npc.turnToPlayer = turnToPlayer;
            npc.displayName = FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)];
            npc.personality = Personalities[UnityEngine.Random.Range(0, Personalities.Length)];
            AddBody(go, .28f);
            return npc;
        }

        // Thân va chạm là 1 object con ở layer 2 (Ignore Raycast):
        //  - người chơi (CharacterController) vẫn bị chặn lại
        //  - tia ngắm của PlayerInteraction / StaffTaskUI và việc dựng NavMesh bỏ qua nó -> không phá logic cũ
        public static void AddBody(GameObject owner, float radius)
        {
            if (owner.transform.Find("Thân va chạm")) return;
            var body = new GameObject("Thân va chạm") { layer = 2 };
            body.transform.SetParent(owner.transform, false);
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, .9f, 0);
            capsule.height = 1.75f;
            capsule.radius = radius;
            // Collider di chuyển theo nhân vật -> cần Rigidbody kinematic để vật lý cập nhật đúng chỗ
            var rb = body.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (bubble) bubble.gameObject.SetActive(false); }

        // Khi người đi đường vào quán thành khách: giữ nguyên tên, tính cách và những gì đã nói
        public void CopyFrom(NpcTalkable other)
        {
            if (!other) return;
            displayName = other.displayName;
            personality = other.personality;
            history.AddRange(other.history);
        }

        public string Situation => situation != null ? situation() : "đang đi bộ trên vỉa hè Quận 1";

        // Người đi đường hỏi: có nên đứng lại không? (đang nói chuyện, hoặc người chơi chắn ngay trước mặt)
        public bool ShouldWait(Vector3 heading)
        {
            if (InConversation) return true;
            bool blocked = false;
            if (Player)
            {
                var toPlayer = Player.position - transform.position; toPlayer.y = 0;
                blocked = toPlayer.sqrMagnitude < 1.1f * 1.1f && Vector3.Dot(heading, toPlayer.normalized) > .5f;
            }
            if (!blocked) { blockedFor = 0; return false; }
            if (blockedFor == 0) Say("Cho tui đi nhờ chút nha!", 2);
            blockedFor += Time.deltaTime;
            return blockedFor < 3; // chờ tối đa 3 giây rồi đi tiếp, tránh kẹt mãi khi người chơi đứng lì
        }

        public void Bumped()
        {
            if (InConversation || Time.time < nextBumpLine) return;
            nextBumpLine = Time.time + 5; // không than liên tục mỗi frame
            Say(BumpLines[UnityEngine.Random.Range(0, BumpLines.Length)], 2.5f);
        }

        // Hiện 1 câu nói trên đầu trong vài giây
        public void Say(string text, float seconds = 5)
        {
            if (!bubble)
            {
                var go = new GameObject("Lời nói");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, bubbleHeight, 0);
                bubble = go.AddComponent<TextMeshPro>();
                if (RestaurantTasks.Current && RestaurantTasks.Current.font) bubble.font = RestaurantTasks.Current.font;
                bubble.fontSize = 2.2f;
                bubble.alignment = TextAlignmentOptions.Center;
                bubble.rectTransform.sizeDelta = new Vector2(3.2f, 1.2f);
                bubble.textWrappingMode = TextWrappingModes.Normal;
                bubble.outlineWidth = .25f;
                bubble.outlineColor = new Color32(0, 0, 0, 255);
            }
            bubble.text = text;
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.time + seconds;
        }

        void LateUpdate()
        {
            // Quay mặt về phía người chơi khi đang nói chuyện
            if (InConversation && turnToPlayer && Player)
            {
                var face = Player.position - transform.position; face.y = 0;
                if (face.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 360 * Time.deltaTime);
            }
            if (!bubble || !bubble.gameObject.activeSelf) return;
            if (Time.time > bubbleUntil && !InConversation) { bubble.gameObject.SetActive(false); return; }
            // Chữ luôn quay về phía camera
            var cam = Camera.main;
            if (cam) bubble.transform.rotation = Quaternion.LookRotation(bubble.transform.position - cam.transform.position);
        }
    }
}
```

---

# BƯỚC 4: `NpcChatUI.cs` (FILE MỚI)

Tạo tiếp file `NpcChatUI` trong cùng thư mục `Assets/_Game/Scripts/AI` rồi dán file ở 4B.

## 4A. File này làm gì (6 phần, có đánh số trong code)

| Phần | Nội dung |
|---|---|
| **1) Tự gắn** | `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`: Unity tự chạy hàm `Boot()` sau khi load scene, không cần ai gọi. Nếu scene là `Restaurant_District1` thì tìm `FPSController` (người chơi) và `AddComponent<NpcChatUI>()`. Đăng ký `SceneManager.sceneLoaded` để đổi scene vẫn gắn lại |
| **2) Mỗi frame** | Tìm người **gần nhất trong 2,6 m** và **đang nhìn về phía họ** (`dot > .75`, tức lệch dưới khoảng 41°). Bấm **F** (`GameAction.ContextAction`) thì mở chat. Hàm `Blocked()` liệt kê mọi lúc **không** được mở: đang có menu khác, đang nhìn nhân viên (F là nói với nhân viên), chế độ tháo dỡ (cũng dùng F), đang đạp xe, đang ngủ… |
| **3) Va chạm** | `OnControllerColliderHit`: lọc nhanh bằng `layer != 2`, rồi tìm `NpcTalkable` (gọi `Bumped()`) hoặc `StaffMember` (báo lên HUD bằng `hud.Notify`) |
| (phụ) | `GiveStaffBodies()`: mỗi giây gắn thân va chạm cho nhân viên chưa có, kể cả nhân viên vừa thêm bằng nút "Thêm nhân viên thử" |
| **4) Mở / đóng** | Giống `EnterModal` của `StaffTaskUI`: khoá điều khiển người chơi (`CanControl = false`), mở chuột, đánh dấu `InConversation` để người đi đường đứng lại. Ô nhập được **focus ở frame sau**, nếu không chữ "f" của phím F có thể lọt vào ô |
| **5) Gửi backend** | Giống `StaffCloudAI.Ask`: gom JSON, POST `/npc`, timeout 25 giây. Lỗi thì lấy câu có sẵn trong `FallbackLines` |
| **6) Giao diện** | Khung chat ở cuối màn hình, tạo bằng code: tên, lời thoại, ô nhập, nút Gửi. Ô nhập dựng giống bước 5 của hướng dẫn AI |

**Vì sao không dùng `Physics.Raycast` để tìm người nói chuyện?** Thân va chạm nằm ở layer 2, mà raycast mặc định bỏ qua layer 2. Đó là chủ ý, để không phá tia ngắm của các trạm bếp. Duyệt `NpcTalkable.All` (thường chỉ khoảng 10–15 người) và so khoảng cách là đủ nhanh.

## 4B. File `NpcChatUI.cs` hoàn chỉnh

```csharp
using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    // Nói chuyện với người đi đường / khách (bấm F khi đứng gần) + phát hiện người chơi va vào nhân vật.
    // Tự gắn vào người chơi khi mở scene Restaurant_District1 -> không cần sửa scene hay builder.
    public sealed class NpcChatUI : MonoBehaviour
    {
        public static NpcChatUI Current { get; private set; }
        public static bool IsOpen { get; private set; }
        public NpcTalkable Target { get; private set; }

        const string SceneName = "Restaurant_District1";
        const string BaseUrl = "http://127.0.0.1:8011";
        static string Endpoint => BaseUrl + (StaffCloudAI.UseTestEndpoint ? "/npc/test" : "/npc");
        const int MaxHistory = 6;

        FPSController player;
        NpcTalkable talking;
        Coroutine pending;
        GameObject panel;
        TMP_Text title, body;
        TMP_InputField input;
        bool oldControl, oldCursor;
        CursorLockMode oldLock;
        float nextStaffScan, nextStaffBump;
        DemolitionTool demolition;

        // ================= 1) TỰ GẮN VÀO NGƯỜI CHƠI =================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install();
        }
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();
        static void Install()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            var fps = FindFirstObjectByType<FPSController>();
            if (fps && !fps.GetComponent<NpcChatUI>()) fps.gameObject.AddComponent<NpcChatUI>();
        }

        void Awake()
        {
            Current = this;
            player = GetComponent<FPSController>();
            NpcTalkable.Player = transform;
            demolition = FindFirstObjectByType<DemolitionTool>();
            BuildUI();
        }
        void OnDestroy() { if (Current == this) { Current = null; IsOpen = false; } }

        // ================= 2) MỖI FRAME: dò người gần nhất, bấm F để mở =================
        void Update()
        {
            if (Time.time >= nextStaffScan) { nextStaffScan = Time.time + 1; GiveStaffBodies(); }

            if (IsOpen)
            {
                if (!talking) { Close(); return; } // khách đã rời quán / bị xoá
                if (GameBindings.Pressed(GameAction.Cancel)) Close();
                return;
            }

            Target = FindTarget();
            if (Target && GameBindings.Pressed(GameAction.ContextAction)) Open(Target);
        }

        bool Blocked()
        {
            var day = ShopDay.Current;
            return ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow
                || Cursor.lockState != CursorLockMode.Locked || !player || !player.CanControl
                || StaffTaskUI.Current && StaffTaskUI.Current.Target            // đang nhìn nhân viên -> F là nói với nhân viên
                || demolition && demolition.IsActive                             // chế độ tháo dỡ cũng dùng F
                || BicycleRide.Active && (BicycleRide.Active.IsRiding || BicycleRide.Active.IsNear)
                || day && (day.sleeping || day.computer && day.computer.IsVisible || day.placement && day.placement.IsPlacing);
        }

        NpcTalkable FindTarget()
        {
            if (Blocked()) return null;
            var cam = Camera.main; if (!cam) return null;
            NpcTalkable best = null; float bestDot = .75f; // phải nhìn gần đúng hướng
            foreach (var npc in NpcTalkable.All)
            {
                var flat = npc.transform.position - transform.position; flat.y = 0;
                if (flat.sqrMagnitude > 2.6f * 2.6f) continue; // xa hơn 2,6 m thì thôi
                var toNpc = (npc.transform.position + Vector3.up * 1.4f - cam.transform.position).normalized;
                float dot = Vector3.Dot(cam.transform.forward, toNpc);
                if (dot > bestDot) { bestDot = dot; best = npc; }
            }
            return best;
        }

        // ================= 3) VA CHẠM: Unity gọi hàm này khi CharacterController đụng collider =================
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider.gameObject.layer != 2) return; // thân va chạm của nhân vật nằm ở layer 2
            var npc = hit.collider.GetComponentInParent<NpcTalkable>();
            if (npc) { npc.Bumped(); return; }
            var staff = hit.collider.GetComponentInParent<StaffMember>();
            if (staff && Time.time >= nextStaffBump && ShopDay.Current && ShopDay.Current.hud)
            {
                nextStaffBump = Time.time + 5;
                ShopDay.Current.hud.Notify(staff.displayName + ": Ối, sếp đi từ từ thôi kẻo đổ đồ!");
            }
        }

        // Nhân viên có thể được thêm giữa chừng (nút "Thêm nhân viên thử") -> quét lại mỗi giây
        void GiveStaffBodies()
        {
            var tasks = RestaurantTasks.Current; if (!tasks) return;
            foreach (var staff in tasks.staff) if (staff) NpcTalkable.AddBody(staff.gameObject, .25f);
        }

        // ================= 4) MỞ / ĐÓNG HỘI THOẠI =================
        static readonly string[] PedestrianHello = { "Ủa, chào bạn! Có chuyện gì hông?", "Dạ, bạn kêu tui hả?", "Chào chủ quán burger! Hôm nay đông khách hông?" };
        static readonly string[] CustomerHello = { "Dạ chào chủ quán!", "Ủa anh/chị là chủ quán hả? Chào nha!", "Chủ quán ơi, món của tui sắp xong chưa?" };
        static readonly string[] FallbackLines = { "Ờ… tui chưa nghĩ ra nói gì, để lát nha.", "Hả? Ồn quá tui nghe không rõ.", "Ừa, vậy hả. Hay ghê!" };

        public void Open(NpcTalkable npc)
        {
            if (IsOpen || !npc) return;
            talking = npc; npc.InConversation = true; IsOpen = true;
            oldControl = player.CanControl; oldLock = Cursor.lockState; oldCursor = Cursor.visible;
            player.CanControl = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;

            var hello = npc.kind == "Khách trong quán" ? CustomerHello : PedestrianHello;
            string line = hello[UnityEngine.Random.Range(0, hello.Length)];
            title.text = npc.displayName + " · " + npc.kind;
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName); // nói chuyện lần trước vẫn còn
            lines.Add(StaffCloudAI.ChatLine(npc.displayName, line, false));
            body.text = StaffCloudAI.FitChat(body, lines);
            npc.Say(line);
            panel.SetActive(true);
            input.text = "";
            StartCoroutine(FocusInput());
        }

        IEnumerator FocusInput()
        {
            yield return null; // đợi qua frame bấm F, nếu không chữ "f" có thể lọt vào ô nhập
            if (IsOpen) input.ActivateInputField();
        }

        public void Close()
        {
            if (pending != null) { StopCoroutine(pending); pending = null; }
            if (!IsOpen) return;
            if (talking) talking.InConversation = false;
            talking = null; IsOpen = false; panel.SetActive(false);
            if (player) player.CanControl = oldControl;
            Cursor.lockState = oldLock; Cursor.visible = oldCursor;
        }

        // ================= 5) GỬI CÂU NÓI LÊN BACKEND =================
        [Serializable]
        class NpcChatRequest
        {
            public string name, kind, personality, situation, message;
            public int hour;
            public bool shop_open;
            public StaffCloudAI.ChatTurn[] history;
        }
        [Serializable] class NpcAnswer { public string reply; }

        void Send(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || !talking || pending != null) return;
            input.text = "";
            var npc = talking;
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName);
            lines.Add(StaffCloudAI.ChatLine("Bạn", text, true));
            lines.Add("<i>" + npc.displayName + " đang trả lời…</i>");
            body.text = StaffCloudAI.FitChat(body, lines);
            pending = StartCoroutine(Ask(npc, text));
            input.ActivateInputField();
        }

        IEnumerator Ask(NpcTalkable npc, string message)
        {
            var day = ShopDay.Current;
            var payload = new NpcChatRequest
            {
                name = npc.displayName, kind = npc.kind, personality = npc.personality,
                situation = npc.Situation, message = message,
                hour = day ? day.Hour : 12,
                shop_open = day && day.shop && day.shop.IsOpen,
                history = npc.history.ToArray()
            };
            string reply = null;
            using (var request = new UnityWebRequest(Endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 25;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { reply = JsonUtility.FromJson<NpcAnswer>(request.downloadHandler.text)?.reply; }
                    catch (Exception e) { Debug.LogWarning("[NPC AI] JSON lỗi: " + e.Message); }
                }
                else Debug.LogWarning($"[NPC AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");
            }
            pending = null;
            bool failed = string.IsNullOrWhiteSpace(reply);
            if (failed) reply = FallbackLines[UnityEngine.Random.Range(0, FallbackLines.Length)];
            else
            {
                Remember(npc, "player", message);
                Remember(npc, "npc", reply);
            }
            if (!npc) yield break;
            npc.Say(reply, 6);
            if (talking != npc) yield break; // người chơi đã đóng hội thoại
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName);
            if (failed) // câu có sẵn không lưu vào lịch sử -> thêm tay để vẫn thấy
            {
                lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
                lines.Add(StaffCloudAI.ChatLine(npc.displayName, reply, false)
                    + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>");
            }
            body.text = StaffCloudAI.FitChat(body, lines);
        }

        static void Remember(NpcTalkable npc, string speaker, string text)
        {
            npc.history.Add(new StaffCloudAI.ChatTurn { speaker = speaker, text = text });
            while (npc.history.Count > MaxHistory) npc.history.RemoveAt(0);
        }

        // ================= 6) GIAO DIỆN: khung chat ở cuối màn hình, tạo bằng code =================
        void BuildUI()
        {
            var root = new GameObject("NPC chat UI", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 55;
            var scaler = root.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>();

            var box = Panel("Khung chat", root.transform, Vector2.zero, new Vector2(900, 430), new Color(.025f, .045f, .065f, .94f));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 0); box.anchoredPosition = new Vector2(0, 30);
            panel = box.gameObject;
            title = Text("Tên", box, new Vector2(24, -14), new Vector2(850, 40), "", 28);
            // Khung cao hơn để hiện các câu cũ; câu mới ở dưới cùng, đầy khung thì câu cũ nhất bị bỏ (FitChat)
            body = Text("Lời thoại", box, new Vector2(24, -62), new Vector2(850, 280), "", 21);
            body.paragraphSpacing = 8; body.overflowMode = TextOverflowModes.Truncate;

            var field = Panel("Ô nhập", box, new Vector2(24, -350), new Vector2(700, 54), new Color(.08f, .13f, .17f));
            field.gameObject.SetActive(false); // tắt tạm để TMP_InputField khởi tạo đúng khi bật lại
            var area = Rect("Text Area", field, new Vector2(14, -7), new Vector2(672, 40));
            area.gameObject.AddComponent<RectMask2D>();
            var placeholder = Text("Placeholder", area, Vector2.zero, new Vector2(672, 40), "Nói gì đó rồi Enter…", 20);
            placeholder.color = new Color(1, 1, 1, .4f);
            var typed = Text("Text", area, Vector2.zero, new Vector2(672, 40), "", 20);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = field.GetComponent<Image>();
            input.textViewport = area; input.textComponent = typed; input.placeholder = placeholder;
            input.characterLimit = 300; input.lineType = TMP_InputField.LineType.SingleLine;
            input.onSubmit.AddListener(Send);
            field.gameObject.SetActive(true);

            var send = Panel("Nút gửi", box, new Vector2(740, -350), new Vector2(136, 54), new Color(.12f, .25f, .3f));
            send.gameObject.AddComponent<Button>().onClick.AddListener(() => Send(input.text));
            Text("Chữ", send, new Vector2(0, -10), new Vector2(136, 34), "Gửi", 20).alignment = TextAlignmentOptions.Center;
            Text("Gợi ý", box, new Vector2(24, -410), new Vector2(850, 24), "Enter để gửi · Esc để kết thúc", 16).color = new Color(1, 1, 1, .55f);
            panel.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        { var r = Rect(name, parent, pos, size); r.gameObject.AddComponent<Image>().color = color; return r; }
        static TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize)
        {
            var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
            if (RestaurantTasks.Current && RestaurantTasks.Current.font) t.font = RestaurantTasks.Current.font;
            t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal; return t;
        }
    }
}
```

---

# BƯỚC 5: `TownPedestrians.cs` (sửa 4 chỗ)

## 5A. Những khúc thay đổi

### Chỗ 1: Walker nhớ `NpcTalkable` của mình (Ctrl+F: `public Transform body;`)
**CŨ**
```csharp
            public Transform body; public Animator animator;
```
**MỚI**
```csharp
            public Transform body; public Animator animator; public NpcTalkable talk;
```
**Vì sao:** `Update` chạy mỗi frame cho từng người đi đường. Giữ sẵn tham chiếu thì khỏi `GetComponent` mỗi frame.

### Chỗ 2: Gắn khi tạo người đi đường (Ctrl+F: `var w = new Walker`)
**CŨ**
```csharp
            var w = new Walker { body = go.transform, animator = animator, from = node, side = Random.Range(-.5f, .5f), toShop = toShop, speed = walkSpeed * Random.Range(.85f, 1.15f) };
```
**MỚI**: giữ dòng đó, thêm **1 dòng ngay dưới**:
```csharp
            var w = new Walker { body = go.transform, animator = animator, from = node, side = Random.Range(-.5f, .5f), toShop = toShop, speed = walkSpeed * Random.Range(.85f, 1.15f) };
            w.talk = NpcTalkable.Attach(go, "Người đi đường", 2.15f, true); // thân va chạm + tên + nói chuyện được
```
**Vì sao:**
- `2.15f` là độ cao chữ trên đầu (mét).
- `true` nghĩa là được tự xoay mặt về phía người chơi khi nói chuyện, vì người đi đường do code này dời vị trí, không có NavMeshAgent giành quyền xoay.
- Dòng ngay trên đó (`foreach ... Destroy(c)`) vẫn xoá collider của **mô hình**. Thân va chạm mới là object riêng nên không bị xoá.

### Chỗ 3: Đứng lại khi cần (Ctrl+F: `if (w.to < 0) { Remove(i); continue; }`, chỗ nằm trong `void Update()`)
**CŨ**
```csharp
                if (w.to < 0) { Remove(i); continue; }
                Vector3 a = nodes[w.from], b = nodes[w.to]; float length = Vector3.Distance(a, b);
```
**MỚI**
```csharp
                if (w.to < 0) { Remove(i); continue; }
                // Đứng lại khi đang nói chuyện với người chơi, hoặc khi người chơi chắn ngay trước mặt
                if (w.talk && w.talk.ShouldWait(Flat(nodes[w.to] - nodes[w.from])))
                {
                    if (w.animator && w.animator.runtimeAnimatorController) w.animator.SetFloat(Speed, 0);
                    continue;
                }
                Vector3 a = nodes[w.from], b = nodes[w.to]; float length = Vector3.Distance(a, b);
```
**Vì sao:**
- Người đi đường **không dùng vật lý**: code dời `position` thẳng theo đồ thị vỉa hè. Collider của họ chặn được người chơi, nhưng **không tự chặn được chính họ**, nên phải chủ động "đứng lại" bằng `continue` (bỏ qua bước di chuyển frame này).
- `Flat(b - a)` là hướng đang đi.
- `SetFloat(Speed, 0)` chuyển animation sang đứng yên. Khi đi tiếp, code cũ lại đặt `Speed = 1.8`.

### Chỗ 4: Vào quán vẫn giữ tên (Ctrl+F: `if(visual)director.Spawn(-1,visual);`)
**CŨ**
```csharp
            if(visual)director.Spawn(-1,visual);
```
**MỚI**
```csharp
            if(!visual)return;
            var actor=director.Spawn(-1,visual);
            // Vào quán thành khách: giữ tên, tính cách và những gì đã nói ngoài đường
            var talk=actor?actor.GetComponent<NpcTalkable>():null;
            if(talk)talk.CopyFrom(w.talk);
```
**Vì sao:**
- Lúc tới cửa, game **chuyển mô hình** sang một object khách mới rồi xoá object người đi đường, nên `NpcTalkable` cũ mất theo.
- `CopyFrom` chép tên và lịch sử sang `NpcTalkable` của khách (được gắn ở bước 6). Nhờ vậy, hỏi "Chị Hoa" ngoài đường xong, vào quán chị vẫn là "Chị Hoa" và nhớ chuyện cũ.
- Viết `actor ? ... : null` thay vì `actor?.GetComponent`, vì toán tử `?.` **không hiểu** object Unity đã bị Destroy. Với object Unity, luôn kiểm tra bằng `if (obj)`.

## 5B. File `TownPedestrians.cs` hoàn chỉnh

<details><summary>Bấm để mở nguyên file</summary>

```csharp
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    // People walking the sidewalks of the street grid. Customers arrive on foot from the street and become
    // regular CustomerActors at the shop door, so queues and orders keep using the shop's own navigation.
    public sealed class TownPedestrians : MonoBehaviour
    {
        public CustomerDirector director;
        public GameObject visualPrefab;
        public RuntimeAnimatorController controller;
        public int strollers = 10;
        public float walkSpeed = 1.5f, sidewalkOffset = 4f, shopFrontZ = -4.75f;
        public int PendingCustomers => walkers.Count(w => w.toShop);

        sealed class Walker
        {
            public Transform body; public Animator animator; public NpcTalkable talk;
            public int from, to, previous = -1; public float along, speed, side; public bool toShop; public readonly Queue<int> route = new Queue<int>();
        }
        readonly List<Vector3> nodes = new List<Vector3>();
        readonly List<List<int>> links = new List<List<int>>();
        readonly HashSet<int> crossings = new HashSet<int>();
        readonly List<Walker> walkers = new List<Walker>();
        int shopFront = -1, shopDoor = -1;
        static readonly int Speed = Animator.StringToHash("Speed"), MotionSpeed = Animator.StringToHash("MotionSpeed"), Grounded = Animator.StringToHash("Grounded");

        void Start()
        {
            BuildGraph();
            for (int i = 0; i < strollers; i++) Spawn(Random.Range(0, nodes.Count), false);
        }

        int Node(Vector3 position) { nodes.Add(position); links.Add(new List<int>()); return nodes.Count - 1; }
        void Link(int a, int b, bool crossing = false)
        {
            links[a].Add(b); links[b].Add(a);
            if (crossing) { crossings.Add(a * 4096 + b); crossings.Add(b * 4096 + a); }
        }

        void BuildGraph()
        {
            int nx = TownGrid.RoadX.Length, nz = TownGrid.RoadZ.Length;
            var corner = new int[nx, nz, 2, 2]; float y = .12f;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) for (int sx = 0; sx < 2; sx++) for (int sz = 0; sz < 2; sz++)
            {
                // Sidewalks outside the outermost roads are off the map.
                bool outside = (i == 0 && sx == 0) || (i == nx - 1 && sx == 1) || (j == 0 && sz == 0) || (j == nz - 1 && sz == 1);
                corner[i, j, sx, sz] = outside ? -1 : Node(new Vector3(TownGrid.RoadX[i] + (sx * 2 - 1) * sidewalkOffset, y, TownGrid.RoadZ[j] + (sz * 2 - 1) * sidewalkOffset));
            }
            void TryLink(int a, int b, bool crossing = false) { if (a >= 0 && b >= 0) Link(a, b, crossing); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) for (int s = 0; s < 2; s++)
            {
                // No sidewalk where the grid leaves a road out (e.g. a park spanning a row of blocks).
                if (j + 1 < nz && TownGrid.HasRoadX(i, j)) TryLink(corner[i, j, s, 1], corner[i, j + 1, s, 0]);
                if (i + 1 < nx && TownGrid.HasRoadZ(i, j)) TryLink(corner[i, j, 1, s], corner[i + 1, j, 0, s]);
                TryLink(corner[i, j, 0, s], corner[i, j, 1, s], true);
                TryLink(corner[i, j, s, 0], corner[i, j, s, 1], true);
            }
            // The shop's front sidewalk gets a node at the door, and the door itself is the last node of a customer's walk.
            // The front road is the one nearest the shop front; the door lies between the two roads either side of it.
            Vector3 door = director.entrance;
            int fj = Enumerable.Range(0, nz).OrderBy(j => Mathf.Abs(TownGrid.RoadZ[j] - shopFrontZ)).First();
            int wi = Enumerable.Range(0, nx - 1).Last(i => TownGrid.RoadX[i] < door.x);
            int west = corner[wi, fj, 1, 1], east = corner[wi + 1, fj, 0, 1];
            shopFront = Node(new Vector3(door.x, y, shopFrontZ));
            links[west].Remove(east); links[east].Remove(west); Link(west, shopFront); Link(shopFront, east);
            shopDoor = Node(new Vector3(door.x, door.y, door.z)); Link(shopFront, shopDoor);
        }

        Walker Spawn(int node, bool toShop)
        {
            var go = new GameObject(toShop ? "Khách đi bộ tới quán" : "Người đi đường"); go.layer = 2; go.transform.SetParent(transform);
            var visual = Instantiate(visualPrefab, go.transform); visual.transform.localPosition = Vector3.zero; visual.transform.localScale *= Random.Range(.94f, 1.06f);
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
            var animator = visual.GetComponentInChildren<Animator>();
            // The customer prefab ships with its animator off (a static pose); pedestrians need it running.
            if (animator) { animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.enabled = true; }
            var w = new Walker { body = go.transform, animator = animator, from = node, side = Random.Range(-.5f, .5f), toShop = toShop, speed = walkSpeed * Random.Range(.85f, 1.15f) };
            w.talk = NpcTalkable.Attach(go, "Người đi đường", 2.15f, true); // thân va chạm + tên + nói chuyện được
            w.to = Next(w); go.transform.position = nodes[node];
            if (w.to >= 0) go.transform.rotation = Quaternion.LookRotation(Flat(nodes[w.to] - nodes[w.from]));
            walkers.Add(w); return w;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < .0001f ? Vector3.forward : v.normalized; }

        int Next(Walker w)
        {
            if (w.route.Count > 0) return w.route.Dequeue();
            var options = links[w.from].Where(n => n != shopDoor).ToList();
            if (options.Count == 0) return -1;
            // Prefer not to turn back; a dead end is the only reason to.
            var forward = options.Where(n => n != w.previous).ToList(); if (forward.Count == 0) forward = options;
            return forward[Random.Range(0, forward.Count)];
        }

        // Called by the shop's customer timer: someone walks over from a nearby corner of the sidewalk network.
        public bool SendCustomer()
        {
            if (shopFront < 0 || !director.day.shop.IsOpen) return false;
            int free = director.actors.Count(a => !a) - PendingCustomers; if (free <= 0) return false;
            var distance = new float[nodes.Count]; var previous = new int[nodes.Count];
            for (int i = 0; i < nodes.Count; i++) { distance[i] = float.MaxValue; previous[i] = -1; }
            var open = new List<int> { shopFront }; distance[shopFront] = 0;
            while (open.Count > 0)
            {
                int best = open.OrderBy(n => distance[n]).First(); open.Remove(best);
                foreach (int n in links[best])
                {
                    if (n == shopDoor) continue;
                    float d = distance[best] + Vector3.Distance(nodes[best], nodes[n]);
                    if (d < distance[n]) { distance[n] = d; previous[n] = best; if (!open.Contains(n)) open.Add(n); }
                }
            }
            var starts = Enumerable.Range(0, nodes.Count).Where(n => n != shopFront && n != shopDoor && distance[n] > 25 && distance[n] < 60).ToList();
            if (starts.Count == 0) return false;
            int start = starts[Random.Range(0, starts.Count)];
            var walker = Spawn(start, true); walker.route.Clear();
            var path = new List<int>(); for (int n = previous[start]; n >= 0; n = previous[n]) path.Add(n);
            walker.to = path.Count > 0 ? path[0] : shopFront; foreach (int n in path.Skip(1)) walker.route.Enqueue(n);
            walker.route.Enqueue(shopDoor);
            walker.body.rotation = Quaternion.LookRotation(Flat(nodes[walker.to] - nodes[walker.from]));
            return true;
        }

        void Update()
        {
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i];
                if (w.to < 0) { Remove(i); continue; }
                // Đứng lại khi đang nói chuyện với người chơi, hoặc khi người chơi chắn ngay trước mặt
                if (w.talk && w.talk.ShouldWait(Flat(nodes[w.to] - nodes[w.from])))
                {
                    if (w.animator && w.animator.runtimeAnimatorController) w.animator.SetFloat(Speed, 0);
                    continue;
                }
                Vector3 a = nodes[w.from], b = nodes[w.to]; float length = Vector3.Distance(a, b);
                w.along += w.speed * Time.deltaTime;
                if (w.along >= length)
                {
                    w.along -= length; w.previous = w.from; w.from = w.to;
                    if (w.from == shopDoor) { Arrive(w); Remove(i); continue; }
                    w.to = Next(w); if (w.to < 0) { Remove(i); continue; }
                    a = nodes[w.from]; b = nodes[w.to]; length = Vector3.Distance(a, b);
                }
                Vector3 heading = Flat(b - a), right = Vector3.Cross(Vector3.up, heading);
                bool crossing = crossings.Contains(w.from * 4096 + w.to) || w.from == shopFront || w.to == shopDoor || w.from == shopDoor || w.to == shopFront;
                w.body.position = Vector3.Lerp(a, b, length > 0 ? w.along / length : 1) + (crossing ? Vector3.zero : right * w.side);
                w.body.rotation = Quaternion.RotateTowards(w.body.rotation, Quaternion.LookRotation(heading), 360 * Time.deltaTime);
                if (w.animator && w.animator.runtimeAnimatorController) { w.animator.SetFloat(Speed, 1.8f); w.animator.SetFloat(MotionSpeed, 1); w.animator.SetBool(Grounded, true); }
            }
        }

        void Arrive(Walker w)
        {
            if (!w.toShop || !director.day.shop.IsOpen || director.day.Hour >= 22 || director.day.Hour < 6) return;
            // Transfer the same visual/rig, preserving this pedestrian's identity.
            var visual=w.animator?w.animator.gameObject:w.body.childCount>0?w.body.GetChild(0).gameObject:null;
            if(!visual)return;
            var actor=director.Spawn(-1,visual);
            // Vào quán thành khách: giữ tên, tính cách và những gì đã nói ngoài đường
            var talk=actor?actor.GetComponent<NpcTalkable>():null;
            if(talk)talk.CopyFrom(w.talk);
        }

        void Remove(int index) { Destroy(walkers[index].body.gameObject); walkers.RemoveAt(index); }

        public void Clear() { foreach (var w in walkers.Where(w => w.toShop).ToArray()) { Destroy(w.body.gameObject); walkers.Remove(w); } }
    }
}
```
</details>

---

# BƯỚC 6: `CustomerDirector.cs` (sửa 1 chỗ)

## 6A. Khúc thay đổi

Ctrl+F: `actor.bubble.Initialize(actor,font);`

**CŨ**
```csharp
            actor.bubble=labelGo.AddComponent<CustomerSpeechBubble>();actor.bubble.Initialize(actor,font);
            actors[slot]=actor;actor.Begin();return actor;
```
**MỚI**
```csharp
            actor.bubble=labelGo.AddComponent<CustomerSpeechBubble>();actor.bubble.Initialize(actor,font);
            // Khách cũng có thân va chạm và nói chuyện được. Không tự xoay vì NavMeshAgent đang điều khiển.
            var talk=NpcTalkable.Attach(go,"Khách trong quán",2.85f,false);
            talk.situation=()=>"đang ở quán burger, đã gọi "+actor.order.Summary
                +(actor.OrderAccepted?", đã được nhận order":", chưa ai nhận order")
                +(actor.IsSeated?", đang ngồi ở bàn":"")
                +", còn kiên nhẫn khoảng "+Mathf.CeilToInt(actor.patience)+" giây";
            actors[slot]=actor;actor.Begin();return actor;
```
**Vì sao:**
- `2.85f`: khách đã có bong bóng gọi món ở khoảng 1,8–2,4 m, nên chữ chat đặt cao hơn để không đè lên nhau.
- `false`: khách đi bằng `NavMeshAgent`, nếu code mình cũng xoay thì hai bên giành nhau, nhân vật bị giật.
- `situation = () => ...` là một **lambda**: chưa chạy ngay, chỉ chạy **lúc gửi câu hỏi**. Nên AI luôn biết đúng thời gian kiên nhẫn **còn lại lúc đó**, ví dụ "còn kiên nhẫn khoảng 12 giây". Khách sắp hết kiên nhẫn sẽ trả lời kiểu *"chờ hơi lâu nha em!"*.

## 6B. File `CustomerDirector.cs` hoàn chỉnh

<details><summary>Bấm để mở nguyên file</summary>

```csharp
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
namespace FastFoodPrototype
{
    public sealed class CustomerDirector : MonoBehaviour
    {
        public ShopDay day; public GameObject visualPrefab; public TMPro.TMP_FontAsset font;
        public TownPedestrians town; public NavMeshSurface surface; public Vector3 entrance = new Vector3(-2.7f,.1f,-.3f);
        public Vector3[] queues = { new Vector3(-5,.1f,15.6f), new Vector3(-2.5f,.1f,15.6f), new Vector3(0,.1f,15.6f) };
        public int burgerPrice = 42; public float spawnInterval = 24, patienceSeconds = 150;
        public Vector2 patienceRange = new Vector2(20, 50);
        public CustomerMotionSet customerMotions;
        public CustomerSeat[] seats = new CustomerSeat[0];
        public RuntimeAnimatorController walkingController;
        public CookingMotionLibrary cookingMotions;
        public float diningSeconds=11;
        public CustomerActor[] actors = new CustomerActor[3];
        float spawnClock = 3; bool navigationReady;
        void Awake()
        {
            if(!customerMotions)customerMotions=Resources.Load<CustomerMotionSet>("CustomerMotions");
            if(!walkingController&&customerMotions)walkingController=customerMotions.walkingController;
            if(seats==null||seats.Length==0)seats=FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None);
        }
        public int ActiveCount => GetComponentsInChildren<CustomerActor>().Length;
        public string OrderSummary => string.Join("  |  ",actors.Select((a,i)=>a ? $"Mâm {i+1}: {(a.IsWaiting ? a.order.Summary+" · $"+a.order.Price : "khách đang tới/rời quán")}" : $"Mâm {i+1}: trống"));
        public int NavigationVersion { get; private set; }
        public void InvalidateNavigation() { navigationReady = false; }
        public bool EnsureNavigation()
        {
            if (navigationReady) return true;
            Physics.SyncTransforms();
            // Bounds proxies avoid requiring Read/Write on third-party FBX meshes at runtime.
            var region=new Bounds(new Vector3(-3.75f,1.4f,12),new Vector3(32,3.2f,44));
            var sources=new System.Collections.Generic.List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(new Vector3(-3.75f,0,12),Quaternion.identity,Vector3.one),size=new Vector3(32,.2f,44),area=0}};
            foreach(var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if(c.GetComponentInParent<FPSController>()||c.GetComponentInParent<NpcMotor>())continue;
                var b=c.bounds;
                if(!c.enabled||c.isTrigger||c.gameObject.layer==2||!b.Intersects(region)||b.max.y<=.4f||b.min.y>2.6f||b.size.x<.1f||b.size.z<.1f||c.GetComponentInParent<StockSlot>()||c.GetComponentInParent<InteractiveDoor>()||c.name.Contains("Entrance")||c.name.Contains("DoorFrame")||c.name.Contains("Door Frame"))continue;
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(b.center,Quaternion.identity,Vector3.one),size=b.size,area=1});
            }
            // The kit entrance is a single mesh with holes; preserve its two staggered openings instead of boxing the holes shut.
            foreach(var wall in new[]{new Vector4(-3.575f,1.25f,.35f,.27f),new Vector4(-.375f,1.25f,3.25f,.27f),new Vector4(-2.125f,3.75f,3.25f,.42f),new Vector4(1.08f,3.75f,.34f,.42f)})
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(new Vector3(wall.x,1.5f,wall.y),Quaternion.identity,Vector3.one),size=new Vector3(wall.z,3,wall.w),area=1});
            var settings=NavMesh.GetSettingsByID(surface.agentTypeID);settings.agentRadius=.28f;settings.agentHeight=1.8f;settings.agentClimb=.25f;settings.overrideVoxelSize=true;settings.voxelSize=.1f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,region,Vector3.zero,Quaternion.identity);
            surface.RemoveData();if(surface.navMeshData)Destroy(surface.navMeshData);surface.navMeshData=data;surface.AddData();NavigationVersion++;
            if (!NavMesh.SamplePosition(entrance,out var start,2,NavMesh.AllAreas)) return false;
            for(int i=0;i<queues.Length;i++)
            {
                if(!NavMesh.SamplePosition(queues[i],out var end,1.8f,NavMesh.AllAreas))return false;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
                queues[i]=end.position;
            }
            entrance=start.position; navigationReady=true; return true;
        }
        void Update()
        {
            if(!day.ready || !day.shop.IsOpen || day.Hour>=22 || day.Hour<6)return;
            spawnClock-=Time.deltaTime;if(spawnClock>0)return;spawnClock=spawnInterval;if(town&&town.isActiveAndEnabled)town.SendCustomer();else Spawn();
        }
        public CustomerActor Spawn(int desired=-1, GameObject arrivingVisual=null)
        {
            if(!day.shop.IsOpen||!customerMotions||!EnsureNavigation())return null;
            int slot=desired>=0?desired:System.Array.FindIndex(actors,a=>!a);
            if(slot<0||slot>=actors.Length||actors[slot])return null;
            var go=new GameObject("Khách / Burger / Mâm "+(slot+1));go.layer=2;go.transform.SetParent(transform);go.transform.position=entrance;
            var visual=arrivingVisual?arrivingVisual:Instantiate(visualPrefab,go.transform);
            visual.transform.SetParent(go.transform,false);visual.transform.localPosition=visualPrefab.transform.localPosition;
            foreach(var c in visual.GetComponentsInChildren<Collider>())Destroy(c);
            var agent=go.AddComponent<NavMeshAgent>();agent.radius=.27f;agent.height=1.75f;agent.speed=1.8f;agent.acceleration=7;agent.stoppingDistance=.12f;agent.angularSpeed=360;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            var actor=go.AddComponent<CustomerActor>();actor.director=this;actor.slot=slot;actor.agent=agent;
            float minimum=Mathf.Clamp(patienceRange.x,15,600);actor.patience=Random.Range(minimum,Mathf.Clamp(patienceRange.y,minimum,600));
            actor.animationDriver=go.AddComponent<CustomerAnimationDriver>();
            actor.animationDriver.Configure(actor,visual,customerMotions,walkingController?walkingController:town?town.controller:null);
            if(cookingMotions)
            {
                var cooking=go.AddComponent<CookingNpcAnimation>();cooking.customer=actor;cooking.animator=actor.animationDriver.animator;cooking.library=cookingMotions;cooking.Initialize();
            }
            if(MealService.Current)MealService.Current.AssignOrder(actor);
            foreach(var door in FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).Where(d=>d.transform.position.z<10))door.SetOpen(true);
            var labelGo=new GameObject("Customer speech and patience",typeof(RectTransform));labelGo.transform.SetParent(go.transform,false);
            actor.bubble=labelGo.AddComponent<CustomerSpeechBubble>();actor.bubble.Initialize(actor,font);
            // Khách cũng có thân va chạm và nói chuyện được. Không tự xoay vì NavMeshAgent đang điều khiển.
            var talk=NpcTalkable.Attach(go,"Khách trong quán",2.85f,false);
            talk.situation=()=>"đang ở quán burger, đã gọi "+actor.order.Summary
                +(actor.OrderAccepted?", đã được nhận order":", chưa ai nhận order")
                +(actor.IsSeated?", đang ngồi ở bàn":"")
                +", còn kiên nhẫn khoảng "+Mathf.CeilToInt(actor.patience)+" giây";
            actors[slot]=actor;actor.Begin();return actor;
        }
        public bool TryReserveSeat(CustomerActor actor,out CustomerSeat seat,out Vector3 approach)
        {
            foreach(var candidate in seats.Where(s=>s&&s.table).OrderBy(s=>Vector3.Distance(s.transform.position,actor.transform.position)))
                if(candidate.TryReserve(actor,out approach)){seat=candidate;return true;}
            seat=null;approach=default;return false;
        }
        public void EndService()
        { if(town)town.Clear();foreach(var a in GetComponentsInChildren<CustomerActor>())if(a){if(!a.leaving)day.missed++;a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public void ClearForLoad() { if(town)town.Clear();foreach(var a in GetComponentsInChildren<CustomerActor>())if(a){a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public void ReleaseCounter(CustomerActor actor){if(actor.slot>=0&&actor.slot<actors.Length&&actors[actor.slot]==actor)actors[actor.slot]=null;}
        public string GreetNearest()
        { var a=actors.FirstOrDefault(c=>c&&c.IsWaiting);return a ? "Khách: Cho tôi "+a.order.Summary+". Mâm "+(a.slot+1)+" · $"+a.order.Price : "Chưa có khách đang chờ gọi món."; }
    }
}
```
</details>

---

# BƯỚC 7: `StaffTaskUI.cs` (sửa 2 chỗ)

## 7A. Những khúc thay đổi

### Chỗ 1: Coi chat với người đi đường cũng là "đang mở cửa sổ" (Ctrl+F: `public static bool IsModal`)
**CŨ**
```csharp
        public static bool IsModal => Current && Current.IsVisible;
```
**MỚI**
```csharp
        public static bool IsModal => Current && Current.IsVisible || NpcChatUI.IsOpen; // chat với người đi đường cũng khoá game
```
**Vì sao:** `StaffTaskUI.IsModal` được hơn 15 file kiểm tra để **tắt phím tắt** khi đang mở cửa sổ, ví dụ phím O đóng/mở quán, X tháo dỡ, E tương tác, camera… Gõ "**o**i chú **e**m hỏi" mà không chặn thì quán sẽ bị đóng giữa chừng! Thêm `|| NpcChatUI.IsOpen` vào **một chỗ này** là cả 15 file đều tự chặn theo, khỏi sửa từng file.

### Chỗ 2: Đang chat với người đi đường thì không bắt phím nhân viên (Ctrl+F: `var keys = Keyboard.current;`, trong `void Update()`)
**CŨ**
```csharp
            var keys = Keyboard.current; if (keys == null || !tasks.day.ready) return;
```
**MỚI**
```csharp
            var keys = Keyboard.current; if (keys == null || !tasks.day.ready) return;
            if (NpcChatUI.IsOpen) { Target = null; return; } // đang chat với người đi đường: không mở bảng / nói với nhân viên
```
**Vì sao:** chính `StaffTaskUI` lại dùng `IsVisible` (cửa sổ của nó) chứ không dùng `IsModal`. Nên gõ chữ **V hoa** (Shift+V) khi chat với người đi đường sẽ mở bảng phân công. Dòng này chặn lại.

## 7B. File `StaffTaskUI.cs` hoàn chỉnh

<details><summary>Bấm để mở nguyên file</summary>

```csharp
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-100)]
    public sealed class StaffTaskUI : MonoBehaviour
    {
        public static StaffTaskUI Current { get; private set; }
        public static bool IsModal => Current && Current.IsVisible || NpcChatUI.IsOpen; // chat với người đi đường cũng khoá game
        public RestaurantTasks tasks;
        public GameObject board, dialog;
        public TMP_Text boardSummary, selectionText, dialogTitle, dialogBody;
        public TMP_Text[] demands, roleBadges, employeeTexts, optionTexts;
        public UnityEngine.UI.Button[] roleButtons, employeeButtons, optionButtons;
        public UnityEngine.UI.Button addButton, closeBoard, pauseButton, clearButton;
        public StaffMember Target { get; private set; }
        public StaffMember selected, talking;
        public bool IsVisible => board && board.activeSelf || dialog && dialog.activeSelf;
        bool oldControl; CursorLockMode oldLock; bool oldCursor;
        Canvas oldHudCanvas; bool oldHudEnabled;
        int dialogPage; float nextRefresh;

        private Coroutine pendingAiReply;
        // AI CHAT: ô nhập chữ tự do
        TMP_InputField chatInput;
        UnityEngine.UI.Button sendButton;
        bool AiEnabled => gameObject.scene.name == "Restaurant_District1";
        bool Typing => chatInput && chatInput.isFocused;
        // AI
        private void StopPendingAiReply()
        {
            if (pendingAiReply == null) return;

            StopCoroutine(pendingAiReply);
            pendingAiReply = null;
        }
        void Awake() { Current = this; Wire(); EnsureChatInput(); }
        void OnDestroy() { if (Current == this) Current = null; }
        void Wire()
        {
            if (roleButtons == null) return;
            for (int i = 0; i < roleButtons.Length; i++) { int n = i; roleButtons[i].onClick.AddListener(() => AssignRole((StaffRole)(n + 1))); }
            for (int i = 0; i < employeeButtons.Length; i++) { int n = i; employeeButtons[i].onClick.AddListener(() => { if (n < tasks.staff.Count) { selected = tasks.staff[n]; Refresh(); } }); }
            for (int i = 0; i < optionButtons.Length; i++) { int n = i; optionButtons[i].onClick.AddListener(() => ChooseOption(n)); }
            addButton.onClick.AddListener(() => { var member = tasks.AddEmployee(); if (member) selected = member; Refresh(); }); closeBoard.onClick.AddListener(Close);
            pauseButton.onClick.AddListener(() => { if (selected) selected.SetPaused(!selected.manuallyPaused); Refresh(); }); clearButton.onClick.AddListener(() => { if (selected) selected.SetRole(StaffRole.None); Refresh(); });
        }
        void Update()
        {
            var keys = Keyboard.current; if (keys == null || !tasks.day.ready) return;
            if (NpcChatUI.IsOpen) { Target = null; return; } // đang chat với người đi đường: không mở bảng / nói với nhân viên
            if (IsVisible)
            { if (GameBindings.Pressed(GameAction.Cancel) || (!Typing && GameBindings.Pressed(GameAction.StaffBoard))) { Close(); return; } if (Time.unscaledTime >= nextRefresh) { Refresh(); nextRefresh = Time.unscaledTime + .2f; } return; }
            if (tasks.day.sleeping || tasks.day.computer.IsVisible || tasks.day.placement.IsPlacing) return;
            if (GameBindings.Pressed(GameAction.StaffBoard)) { OpenBoard(); return; }
            RefreshTarget();
            if (Target && GameBindings.Pressed(GameAction.ContextAction)) { var demo = FindFirstObjectByType<DemolitionTool>(); if (!demo || !demo.IsActive) OpenDialogue(Target); }
        }
        public void RefreshTarget()
        {
            Target = null; if (IsVisible || Cursor.lockState != CursorLockMode.Locked || tasks.day.hud.modes.IsBuildMode) return;
            var camera = tasks.day.hud.interaction.fpsCamera; float best = .85f;
            foreach (var member in tasks.staff.Where(s => s && s.gameObject.activeInHierarchy))
            {
                var point = member.transform.position + Vector3.up * 1.25f; var delta = point - camera.transform.position; float distance = delta.magnitude; if (distance > 2.8f) continue;
                float dot = Vector3.Dot(camera.transform.forward, delta.normalized); if (dot < best) continue;
                if (Physics.Raycast(camera.transform.position, delta.normalized, out var hit, distance - .2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = dot; Target = member;
            }
        }
        void LateUpdate()
        { if (Target && !IsVisible && !tasks.day.computer.IsVisible) tasks.day.hud.promptText.text = "[F] Nói chuyện với " + Target.displayName + "\nShift + V · Bảng công việc và phân công"; }
        void EnterModal()
        {
            var player = tasks.day.burger.carry.GetComponent<FPSController>(); oldControl = player.CanControl; oldLock = Cursor.lockState; oldCursor = Cursor.visible; player.CanControl = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            oldHudCanvas = tasks.day.hud.GetComponentInParent<Canvas>(); if (oldHudCanvas && oldHudCanvas != GetComponent<Canvas>()) { oldHudEnabled = oldHudCanvas.enabled; oldHudCanvas.enabled = false; }
        }
        public void OpenBoard()
        {
            if (IsVisible || tasks.day.sleeping || tasks.day.computer.IsVisible) return; EnterModal(); board.SetActive(true); dialog.SetActive(false); selected = selected ? selected : tasks.staff.FirstOrDefault(); Refresh();
        }
        public void OpenDialogue(StaffMember member)
        {
            if (IsVisible || !member) return; EnterModal(); talking = member; member.conversationPause = true; member.worker.motor.paused = true;
            if (member.worker.motor.agent.enabled && member.worker.motor.agent.isOnNavMesh) { member.worker.motor.agent.isStopped = true; member.worker.motor.agent.velocity = Vector3.zero; }
            var face = tasks.day.burger.carry.transform.position - member.transform.position; face.y = 0; if (face.sqrMagnitude > .01f) member.transform.rotation = Quaternion.LookRotation(face);
            board.SetActive(false); dialog.SetActive(true); dialogPage = 0;
            dialogBody.paragraphSpacing = 8; // khung này nằm sẵn trong scene -> chỉnh lúc chạy
            var lines = StaffCloudAI.ChatLines(member); lines.Add("Bạn muốn giao việc hay trao đổi chuyện gì?"); // còn thấy lần nói chuyện trước
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines); Refresh();
        }
        public void Close()
        {
            //AI 
            StopPendingAiReply();
            if (!IsVisible) return; if (talking) { talking.conversationPause = false; talking.worker.motor.paused = talking.IsPaused; }
            talking = null; board.SetActive(false); dialog.SetActive(false);
            var player = tasks.day.burger.carry.GetComponent<FPSController>(); player.CanControl = oldControl; Cursor.lockState = oldLock; Cursor.visible = oldCursor;
            if (oldHudCanvas) oldHudCanvas.enabled = oldHudEnabled;
        }
        public void AssignRole(StaffRole role)
        { if (selected) { selected.SetRole(role); Refresh(); } }
        public void Refresh()
        {
            if (board.activeSelf)
            {
                boardSummary.text = $"{tasks.staff.Count}/{tasks.maxStaff} nhân viên · {tasks.KitchenWork} phiếu chờ / đang nấu · {tasks.UnrecordedCount} khách chưa nhận order";
                selectionText.text = selected ? "Đang chọn " + selected.displayName + " · Bấm vị trí bên trái để phân công" : "Chọn nhân viên ở danh sách bên phải";
                for (int i = 0; i < 4; i++)
                {
                    var demand = tasks.Demand((StaffRole)(i + 1)); demands[i].text = RestaurantTasks.RoleName((StaffRole)(i + 1)) + $"\nViệc {demand.work} · Đã phân {demand.assigned} · Gợi ý {demand.recommended} người\n" + (i == 0 ? "Một người vẫn làm lần lượt nhiều phiếu." : i == 1 ? "Nhận khách, in phiếu và đặt lên khay." : i == 2 ? "Lau bàn, quét / lau sàn, lau kính." : "Nhận hàng vào kho, tiếp ra tủ / kệ bếp.");
                    roleBadges[i].transform.parent.gameObject.SetActive(demand.Missing > 0); roleBadges[i].text = "!  +" + demand.Missing;
                }
                for (int i = 0; i < employeeButtons.Length; i++)
                {
                    bool visible = i < tasks.staff.Count; employeeButtons[i].gameObject.SetActive(visible); if (!visible) continue; var s = tasks.staff[i]; employeeTexts[i].text = (selected == s ? "● " : "") + s.displayName + " · " + RestaurantTasks.RoleName(s.role) + "\n" + (s.IsPaused ? "Tạm dừng" : s.worker.IsBusy ? s.worker.Status : s.activity);
                    employeeButtons[i].GetComponent<UnityEngine.UI.Image>().color = selected == s ? new Color(.15f, .34f, .4f) : new Color(.11f, .16f, .2f);
                }
                addButton.interactable = tasks.staff.Count < tasks.maxStaff;
            }
            if (dialog.activeSelf && talking)
            {
                dialogTitle.text = talking.displayName + " · " + RestaurantTasks.RoleName(talking.role);
                string[] labels = dialogPage == 1 ? new[] { "Phụ trách bếp", "Phụ trách order và in phiếu", "Phụ trách dọn dẹp", "Phụ trách kho và tiếp hàng", "Bỏ phân công hiện tại", "Quay lại", "Kết thúc" } : dialogPage == 2 ? new[] { "Công việc hiện tại thế nào?", "Nguyên liệu có thiếu không?", "Quy trình phục vụ ra sao?", "Bạn có ổn không?", "Quay lại", "Kết thúc", "" } : new[] { "Giao việc theo vị trí", "Làm một burger", "Nướng một miếng thịt", "Giao burger đã làm xong", "Nói chuyện khác", talking.manuallyPaused ? "Tiếp tục làm việc" : "Tạm dừng làm việc", "Kết thúc" };
                for (int i = 0; i < optionButtons.Length; i++) { optionButtons[i].gameObject.SetActive(!string.IsNullOrEmpty(labels[i])); optionTexts[i].text = labels[i]; }
            }
        }
        public void ChooseOption(int n)
        {
            if (!talking) return;
            if (dialogPage == 1) { if (n < 4) { var actor = talking; Close(); actor.SetRole((StaffRole)(n + 1)); return; } if (n == 4) { talking.SetRole(StaffRole.None); dialogBody.text = "Đã bỏ phân công. Nhân viên chờ việc mới."; } if (n == 5) dialogPage = 0; if (n == 6) Close(); Refresh(); return; }
            if (dialogPage == 2)
            {
                StopPendingAiReply();

                if (n >= 0 && n < 4)
                {
                    string originalReply = talking.Talk(n);

                    if (gameObject.scene.name == "Restaurant_District1")
                    {
                        AskAi(optionTexts[n].text, originalReply);
                    }
                    else
                    {
                        dialogBody.text = originalReply;
                    }
                }
                else if (n == 4)
                {
                    dialogPage = 0;
                    dialogBody.text = "Bạn muốn giao việc hay trao đổi chuyện gì?";
                }
                else if (n == 5)
                {
                    Close();
                }

                Refresh();
                return;
            }
            // AI
            if (n == 0) { dialogPage = 1; dialogBody.text = "Chọn vị trí để nhân viên tự xử lý các việc phát sinh."; }
            else if (n >= 1 && n <= 3) { var actor = talking; Close(); actor.SetRole(StaffRole.None); actor.worker.Assign(n == 1 ? EmployeeJob.MakeBurger : n == 2 ? EmployeeJob.CookMeat : EmployeeJob.DeliverBurger); return; }
            else if (n == 4) { dialogPage = 2; dialogBody.text = "Chọn một chủ đề trao đổi."; }
            else if (n == 5) { talking.SetPaused(!talking.manuallyPaused); dialogBody.text = talking.manuallyPaused ? "Đã tạm dừng. Hãy nhấn tiếp tục khi sẵn sàng." : "Đã tiếp tục công việc."; }
            else Close(); Refresh();
        }
        // ================= AI CHAT =================
        void EnsureChatInput()
        {
            if (chatInput || !dialog || !AiEnabled) return;
            var box = Panel("Chat input", dialog.transform, new Vector2(120, -700), new Vector2(530, 56), new Color(.08f, .13f, .17f));
            box.gameObject.SetActive(false); // tắt tạm để TMP_InputField khởi tạo đúng khi bật lại
            var area = Rect("Text Area", box, new Vector2(14, -8), new Vector2(502, 40));
            area.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var placeholder = Text("Placeholder", area, Vector2.zero, new Vector2(502, 40), "Nói gì đó với nhân viên rồi Enter…", 20);
            placeholder.color = new Color(1, 1, 1, .4f);
            var text = Text("Text", area, Vector2.zero, new Vector2(502, 40), "", 20);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            chatInput = box.gameObject.AddComponent<TMP_InputField>();
            chatInput.targetGraphic = box.GetComponent<UnityEngine.UI.Image>();
            chatInput.textViewport = area;
            chatInput.textComponent = text;
            chatInput.placeholder = placeholder;
            chatInput.characterLimit = 300;
            chatInput.lineType = TMP_InputField.LineType.SingleLine;
            chatInput.onSubmit.AddListener(SendChat);
            box.gameObject.SetActive(true);
            sendButton = Button("Send chat", dialog.transform, new Vector2(660, -700), new Vector2(70, 56), "Gửi", out _);
            sendButton.onClick.AddListener(() => SendChat(chatInput.text));
        }

        void SendChat(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || !talking || pendingAiReply != null) return;
            chatInput.text = "";
            AskAi(text, talking.Talk(0)); // Talk(0) = câu có sẵn, dùng khi AI lỗi
            chatInput.ActivateInputField();
        }

        void AskAi(string message, string fallback)
        {
            if (!talking || pendingAiReply != null) return; // đang chờ AI thì không gửi thêm
            var member = talking;
            var lines = StaffCloudAI.ChatLines(member); // hiện cả các câu đã nói trước đó
            lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
            lines.Add("<i>" + member.displayName + " đang trả lời…</i>");
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines);
            pendingAiReply = StartCoroutine(StaffCloudAI.Ask(member, tasks, message, fallback,
                (reply, action) => OnAiAnswer(member, message, reply, action)));
        }

        void OnAiAnswer(StaffMember member, string message, string reply, StaffCloudAI.StaffAction action)
        {
            pendingAiReply = null;
            if (talking != member) return; // người chơi đã đóng hội thoại
            var lines = StaffCloudAI.ChatLines(member);
            if (lines.Count == 0 || !lines[lines.Count - 1].EndsWith(reply)) // AI lỗi -> câu có sẵn chưa nằm trong lịch sử
            {
                lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
                lines.Add(StaffCloudAI.ChatLine(member.displayName, reply, false));
            }
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines);
            if (StaffAiActions.IsNone(action)) return;
            if (StaffAiActions.ClosesDialog(action)) { StartCoroutine(CloseThenApply(member, action)); return; }
            string error = StaffAiActions.Apply(member, action);
            if (error != null) dialogBody.text += "\n<size=75%><color=#f99>" + error + "</color></size>";
            else if (action.type == "order_stock") dialogBody.text += "\n<size=75%><color=#9f9>(" + tasks.day.delivery.Status + ")</color></size>";
            Refresh();
        }

        IEnumerator CloseThenApply(StaffMember member, StaffCloudAI.StaffAction action)
        {
            dialogBody.text += "\n<size=75%><color=#9f9>(Đang đi làm…)</color></size>";
            yield return new WaitForSecondsRealtime(1.5f); // cho người chơi kịp đọc câu trả lời
            if (talking == member) Close();
            string error = StaffAiActions.Apply(member, action);
            if (error != null) tasks.day.hud.Notify(member.displayName + ": " + error);
        }
        // ================= HẾT AI CHAT =================

        RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize = 20)
        { var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.font = tasks.font; t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; return t; }
        RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        { var r = Rect(name, parent, pos, size); var image = r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; return r; }
        UnityEngine.UI.Button Button(string name, Transform parent, Vector2 pos, Vector2 size, string value, out TMP_Text label)
        { var r = Panel(name, parent, pos, size, new Color(.12f, .25f, .3f)); var button = r.gameObject.AddComponent<UnityEngine.UI.Button>(); label = Text("Label", r, new Vector2(14, -9), size - new Vector2(28, 12), value, 19); return button; }
        public void CreateElements()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60; var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f; gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var br = Panel("Restaurant task board", transform, new Vector2(0, 0), new Vector2(1600, 900), new Color(.025f, .045f, .065f, 1)); br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 1); br.offsetMin = br.offsetMax = Vector2.zero; board = br.gameObject;
            Text("Title", br, new Vector2(40, -25), new Vector2(1300, 45), "PHÂN CÔNG CÔNG VIỆC CỦA QUÁN", 30);
            boardSummary = Text("Summary", br, new Vector2(40, -79), new Vector2(1450, 38), "");
            Text("Role hint", br, new Vector2(40, -119), new Vector2(440, 48), "Dấu đỏ = số người có thể bổ sung.\nĐây là gợi ý, không bắt buộc đủ người.", 17);
            selectionText = Text("Selected employee", br, new Vector2(520, -125), new Vector2(1030, 40), "", 19);
            demands = new TMP_Text[4]; roleBadges = new TMP_Text[4]; roleButtons = new UnityEngine.UI.Button[4];
            for (int i = 0; i < 4; i++)
            {
                roleButtons[i] = Button("Role " + i, br, new Vector2(40, -180 - i * 145), new Vector2(450, 130), "", out demands[i]); demands[i].fontSize = 18; demands[i].rectTransform.sizeDelta = new Vector2(420, 110);
                var badge = Panel("Uncovered work", roleButtons[i].transform, new Vector2(349, -8), new Vector2(90, 29), new Color(.72f, .14f, .16f)); roleBadges[i] = Text("Count", badge, new Vector2(8, -2), new Vector2(80, 26), "", 18);
            }
            employeeTexts = new TMP_Text[8]; employeeButtons = new UnityEngine.UI.Button[8];
            for (int i = 0; i < 8; i++) employeeButtons[i] = Button("Employee " + i, br, new Vector2(520, -180 - i * 67), new Vector2(1035, 59), "", out employeeTexts[i]);
            addButton = Button("Add prototype employee", br, new Vector2(520, -735), new Vector2(315, 48), "Thêm nhân viên thử", out _);
            pauseButton = Button("Pause resume", br, new Vector2(850, -735), new Vector2(295, 48), "Dừng / tiếp tục", out _);
            clearButton = Button("Clear assignment", br, new Vector2(1160, -735), new Vector2(395, 48), "Bỏ phân công người đang chọn", out _);
            Text("Footer hint", br, new Vector2(40, -810), new Vector2(1400, 50), "Chọn nhân viên bên phải rồi bấm vị trí bên trái. Shift + V hoặc Esc để đóng.\nMỗi nhân viên nhận một vị trí; có thể xử lý nhiều việc lần lượt.", 18);
            closeBoard = Button("Close board", br, new Vector2(1450, -25), new Vector2(105, 45), "Đóng", out _);
            var dr = Panel("Employee conversation", transform, Vector2.zero, new Vector2(1600, 900), new Color(.025f, .045f, .065f, 1)); dr.anchorMin = new Vector2(0, 0); dr.anchorMax = new Vector2(1, 1); dr.offsetMin = dr.offsetMax = Vector2.zero; dialog = dr.gameObject;
            dialogTitle = Text("Talk title", dr, new Vector2(120, -80), new Vector2(1300, 70), "", 34);
            dialogBody = Text("Conversation response", dr, new Vector2(120, -180), new Vector2(530, 500), "", 24);
            optionTexts = new TMP_Text[7]; optionButtons = new UnityEngine.UI.Button[7]; for (int i = 0; i < 7; i++) optionButtons[i] = Button("Conversation option " + i, dr, new Vector2(740, -175 - i * 76), new Vector2(730, 60), "", out optionTexts[i]);
            Text("Talk hint", dr, new Vector2(120, -810), new Vector2(1300, 40), "Hội thoại theo lựa chọn · Esc để kết thúc · Shift + V mở bảng khi đã đóng hội thoại", 18);
            board.SetActive(false); dialog.SetActive(false);
        }
    }
}
```
</details>

---

# BƯỚC 8: `ContextInteractionHint.cs` (sửa 1 chỗ)

## 8A. Khúc thay đổi

Ctrl+F: `" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName;`

**CŨ**
```csharp
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target)
            {
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName;
                return;
            }
```
**MỚI**: giữ khối đó, thêm khối mới **ngay dưới**:
```csharp
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target)
            {
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName;
                return;
            }
            if(NpcChatUI.Current&&NpcChatUI.Current.Target)
            {
                var npc=NpcChatUI.Current.Target;
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+npc.displayName+" ("+npc.kind.ToLower()+")";
                return;
            }
```
**Vì sao:**
- Đây là ô gợi ý ở giữa đáy màn hình. Đặt **sau** khối nhân viên để khi nhìn thấy cả hai thì ưu tiên nhân viên, khớp với `Blocked()` bên `NpcChatUI`.
- `GameBindings.Label(...)` ghi đúng tên phím, kể cả khi người chơi đã đổi phím trong menu.

## 8B. File `ContextInteractionHint.cs` hoàn chỉnh

```csharp
using UnityEngine;

namespace FastFoodPrototype
{
    [RequireComponent(typeof(PlayerInteraction))]
    public sealed class ContextInteractionHint : MonoBehaviour
    {
        PlayerInteraction interaction;
        FPSController player;
        GUIStyle style;
        public string CurrentHint { get; private set; }
        void Awake() { interaction = GetComponent<PlayerInteraction>(); player = GetComponent<FPSController>(); }
        void LateUpdate()
        {
            CurrentHint = null;
            var cutting=GetComponent<CookingPlayerAction>();
            if(cutting&&cutting.IsWorking&&!cutting.IsPaused){CurrentHint=GameBindings.FormatHint(cutting.Station.Prompt);return;}
            if (!player || !player.enabled || !player.CanControl || Cursor.lockState != CursorLockMode.Locked ||
                ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow ||
                interaction.computer && interaction.computer.IsVisible || interaction.placement && interaction.placement.IsPlacing) return;
            if (BicycleRide.Active && (BicycleRide.Active.IsRiding || BicycleRide.Active.IsNear)) return;
            var third = GetComponent<IUHThirdPerson>();
            if (third && !string.IsNullOrEmpty(third.ContextHint)) { CurrentHint = GameBindings.FormatHint(third.ContextHint); return; }
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target)
            {
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName;
                return;
            }
            if(NpcChatUI.Current&&NpcChatUI.Current.Target)
            {
                var npc=NpcChatUI.Current.Target;
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+npc.displayName+" ("+npc.kind.ToLower()+")";
                return;
            }
            if (interaction.Target)
            {
                var target = interaction.Target;
                CurrentHint = GameBindings.FormatHint(target.Prompt.Replace("[E]", "E ·").Replace("\n", " · "));
                if (!string.IsNullOrEmpty(target.stationName)) CurrentHint = target.stationName + "   |   " + CurrentHint;
            }
            else if(interaction.placement&&interaction.placement.Target)
                CurrentHint=GameBindings.FormatHint(interaction.placement.Hint.Replace("\n"," · "));
        }
        void OnGUI()
        {
            if (string.IsNullOrEmpty(CurrentHint)) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float width = Mathf.Min(760, Screen.width - 36);
            GUI.Box(new Rect((Screen.width - width) * .5f, Screen.height - 72, width, 48), CurrentHint, style);
        }
    }
}
```

---

# BƯỚC 9: `ControlsMenu.cs` (sửa 1 chỗ, lỗi phím Enter)

## 9A. Khúc thay đổi

**Lỗi:** phím **Enter** đang dùng để mở/đóng menu phím tắt. Vì vậy bấm Enter để gửi tin nhắn (cả chat nhân viên lẫn chat người đi đường) cũng **bật luôn menu**.

Ctrl+F: `k.enterKey.wasPressedThisFrame`

**CŨ**
```csharp
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
```
**MỚI**
```csharp
            // Đang gõ chat (nhân viên / người đi đường) thì Enter là "gửi", không phải mở menu phím
            if (k != null && !StaffTaskUI.IsModal && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
```
**Vì sao:** `IsModal` (đã mở rộng ở bước 7) đúng khi đang mở chat nhân viên **hoặc** chat người đi đường. Lúc đó bỏ qua Enter.

## 9B. File `ControlsMenu.cs` hoàn chỉnh

<details><summary>Bấm để mở nguyên file</summary>

```csharp
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-1000)]
    public sealed class ControlsMenu : MonoBehaviour
    {
        public static ControlsMenu Current { get; private set; }
        public static bool IsOpen => Current && Current.panel && Current.panel.activeSelf;
        static int closedFrame = -10;
        public static bool BlocksGameplay => IsOpen || Time.frameCount <= closedFrame + 1;
        public FPSController player;
        public TMP_FontAsset font;
        GameObject panel;
        TMP_Text status;
        readonly Dictionary<GameAction, TMP_Text> buttons = new Dictionary<GameAction, TMP_Text>();
        Dictionary<GameAction, GameBinding> draft;
        GameAction? listening;
        Key modifier;
        int captureAfter;
        bool previousControl, previousCursor;
        CursorLockMode previousLock;
        float previousTimeScale;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { Current = null; closedFrame = -10; }

        void Awake()
        {
            Current = this;
            if (!player) player = FindFirstObjectByType<FPSController>();
            if (!font)
            {
                var hud = FindFirstObjectByType<PrototypeHUD>();
                font = hud ? hud.modeText.font : TMP_Settings.defaultFontAsset;
            }
            BuildUI();
        }
        void Update()
        {
            var k = Keyboard.current;
            // Đang gõ chat (nhân viên / người đi đường) thì Enter là "gửi", không phải mở menu phím
            if (k != null && !StaffTaskUI.IsModal && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            { if (IsOpen) Close(); else Open(); return; }
            if (!IsOpen) return;
            if (!listening.HasValue)
            { if (k != null && k.escapeKey.wasPressedThisFrame) Close(); return; }
            if (Time.frameCount <= captureAfter) return;
            if (k != null)
            {
                foreach (var key in k.allKeys)
                {
                    if (!key.wasPressedThisFrame) continue;
                    if (GameBinding.Modifier(key.keyCode)) { modifier = key.keyCode; continue; }
                    Assign(new GameBinding(key.keyCode, k.ctrlKey.isPressed, k.shiftKey.isPressed, k.altKey.isPressed));
                    return;
                }
                if (modifier != Key.None && !k.ctrlKey.isPressed && !k.shiftKey.isPressed && !k.altKey.isPressed)
                { Assign(new GameBinding(modifier)); return; }
            }
        }
        public void Open()
        {
            if (IsOpen) return;
            draft = GameBindings.Snapshot(); listening = null;
            previousControl = player && player.CanControl; previousLock = Cursor.lockState; previousCursor = Cursor.visible; previousTimeScale = Time.timeScale;
            foreach (var voice in FindObjectsByType<VietnameseVoice>(FindObjectsSortMode.None)) if (voice.IsRecording) voice.FinishRecording();
            if (player) player.CanControl = false;
            Time.timeScale = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            panel.SetActive(true); RefreshRows();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            status.text = "Bấm ô phím rồi nhấn phím mới. Giữ Ctrl / Shift / Alt để gán tổ hợp.";
        }
        public void BeginRebind(GameAction action)
        {
            if (!IsOpen) return;
            listening = action; modifier = Key.None; captureAfter = Time.frameCount + 1;
            RefreshRows(); status.text = "Đang chờ phím cho: " + GameBindings.Names[action] + ". Enter để đóng bảng.";
        }
        public void Assign(GameBinding binding)
        {
            if (!listening.HasValue || !GameBindings.Valid(binding)) return;
            var action = listening.Value;
            draft[action] = binding; listening = null;
            string shared = string.Join(", ", draft.Where(e => e.Key != action && e.Value.Same(binding)).Select(e => GameBindings.Names[e.Key]));
            status.text = shared.Length == 0 ? "Đã đổi. Bấm LƯU để áp dụng." : "Phím cũng dùng cho: " + shared + ". Có thể dùng chung theo ngữ cảnh; bấm LƯU để áp dụng.";
            RefreshRows();
        }
        public void SaveChanges()
        {
            if (!IsOpen || listening.HasValue) { if (status) status.text = "Hãy chọn phím trước khi lưu."; return; }
            var movement = new[] { GameAction.Forward, GameAction.Backward, GameAction.Left, GameAction.Right };
            for (int a=0;a<movement.Length;a++) for(int b=a+1;b<movement.Length;b++)
                if (draft[movement[a]].Same(draft[movement[b]])) { status.text = "Các hướng di chuyển cần dùng phím khác nhau. Hãy sửa trước khi lưu."; return; }
            GameBindings.Save(draft);
            status.text = "ĐÃ LƯU · Phím mới sẽ dùng khi đóng bảng. Enter hoặc X để quay lại game.";
        }
        public void RestoreDefaults()
        {
            draft = GameBindings.Defaults(); listening = null; RefreshRows();
            status.text = "Đã chọn phím mặc định. Bấm LƯU để áp dụng.";
        }
        public void Close()
        {
            if (!IsOpen) return;
            listening = null; panel.SetActive(false); closedFrame = Time.frameCount;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Time.timeScale = previousTimeScale;
            if (player) player.CanControl = previousControl;
            Cursor.lockState = previousLock; Cursor.visible = previousCursor;
            if (player && previousLock == CursorLockMode.Locked) player.LockCursor();
        }
        void OnDisable() { if (Current == this) { Close(); Current = null; } }
        void OnEnable() { Current = this; }
        void RefreshRows()
        {
            foreach(var pair in buttons) pair.Value.text = listening == pair.Key ? "Nhấn phím mới…" : draft[pair.Key].ToString();
        }
        RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=min;r.anchorMax=max;r.offsetMin=offsetMin;r.offsetMax=offsetMax;return r;
        }
        TMP_Text Text(string name,Transform parent,string value,float size,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
        {
            var r=Rect(name,parent,Vector2.zero,Vector2.one,new Vector2(12,0),new Vector2(-12,0));
            var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.color=new Color(.92f,.95f,1);t.text=value;t.alignment=align;t.raycastTarget=false;return t;
        }
        Button Button(string name,Transform parent,string label,UnityEngine.Events.UnityAction click)
        {
            var r=Rect(name,parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var image=r.gameObject.AddComponent<Image>();image.color=new Color(.15f,.23f,.32f);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(click);
            b.navigation=new Navigation { mode=Navigation.Mode.None };
            Text("Label",r,label,17,TextAlignmentOptions.Center);return b;
        }
        void BuildUI()
        {
            var canvasObject=new GameObject("Controls overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=.7f;
            var dim=Rect("Controls panel",canvasObject.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);panel=dim.gameObject;
            dim.gameObject.AddComponent<Image>().color=new Color(0,0,0,.78f);
            var box=Rect("Window",dim,new Vector2(.06f,.055f),new Vector2(.94f,.945f),Vector2.zero,Vector2.zero);box.gameObject.AddComponent<Image>().color=new Color(.055f,.075f,.105f,.99f);
            var title=Rect("Title",box,new Vector2(0,1),Vector2.one,new Vector2(18,-55),new Vector2(-80,-10));Text("Title text",title,"ĐIỀU KHIỂN · ENTER ĐỂ ĐÓNG",25);
            var close=Rect("Close",box,Vector2.one,Vector2.one,new Vector2(-62,-53),new Vector2(-16,-13));Button("X",close,"X",Close);
            var note=Rect("Note",box,new Vector2(0,1),Vector2.one,new Vector2(18,-102),new Vector2(-18,-57));Text("Instructions",note,"Chọn phím hiện tại → nhấn phím mới → LƯU. Chưa lưu sẽ được bỏ khi đóng.\nDi chuột: xoay góc nhìn · Cuộn chuột: gần / xa · Enter luôn mở / đóng bảng.",16);
            var headings=Rect("Columns",box,new Vector2(0,1),Vector2.one,new Vector2(18,-135),new Vector2(-30,-107));
            var h1=Rect("Action column",headings,Vector2.zero,new Vector2(.53f,1),Vector2.zero,Vector2.zero);Text("Action",h1,"CHỨC NĂNG",15);
            var h2=Rect("Default column",headings,new Vector2(.53f,0),new Vector2(.76f,1),Vector2.zero,Vector2.zero);Text("Default",h2,"MẶC ĐỊNH",15);
            var h3=Rect("Current column",headings,new Vector2(.76f,0),Vector2.one,Vector2.zero,Vector2.zero);Text("Current",h3,"PHÍM HIỆN TẠI · BẤM ĐỂ ĐỔI",14);
            var scrollRect=Rect("Scroll",box,Vector2.zero,Vector2.one,new Vector2(18,132),new Vector2(-18,-140));
            var scroll=scrollRect.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
            var viewport=Rect("Viewport",scrollRect,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-14,0));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=new Color(.08f,.10f,.14f);scroll.viewport=viewport;
            var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,GameBindings.Names.Count*45);scroll.content=content;
            var defaults=GameBindings.Defaults();int index=0;
            foreach(var pair in GameBindings.Names)
            {
                var row=Rect(pair.Key.ToString(),content,new Vector2(0,1),Vector2.one,new Vector2(0,-(index+1)*45),new Vector2(0,-index*45-3));
                row.gameObject.AddComponent<Image>().color=index%2==0?new Color(.10f,.13f,.18f):new Color(.07f,.09f,.13f);
                var a=Rect("Action",row,Vector2.zero,new Vector2(.53f,1),Vector2.zero,Vector2.zero);Text("Name",a,pair.Value,16);
                var d=Rect("Default",row,new Vector2(.53f,0),new Vector2(.76f,1),Vector2.zero,Vector2.zero);Text("Default key",d,defaults[pair.Key].ToString(),15);
                var cell=Rect("Binding",row,new Vector2(.76f,0),Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
                var action=pair.Key;var button=Button("Change",cell,"",()=>BeginRebind(action));buttons[action]=button.GetComponentInChildren<TMP_Text>();index++;
            }
            var bar=Rect("Scrollbar",scrollRect,new Vector2(1,0),Vector2.one,new Vector2(-10,0),Vector2.zero);bar.gameObject.AddComponent<Image>().color=new Color(.10f,.14f,.19f);
            var handle=Rect("Handle",bar,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);handle.gameObject.AddComponent<Image>().color=new Color(.4f,.53f,.66f);
            var sb=bar.gameObject.AddComponent<Scrollbar>();sb.handleRect=handle;sb.targetGraphic=handle.GetComponent<Image>();sb.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=sb;
            var statusRect=Rect("Status",box,Vector2.zero,new Vector2(1,0),new Vector2(18,68),new Vector2(-18,124));status=Text("Message",statusRect,"",16);
            var resetRect=Rect("Defaults",box,Vector2.zero,Vector2.zero,new Vector2(24,18),new Vector2(230,58));Button("Reset",resetRect,"KHÔI PHỤC MẶC ĐỊNH",RestoreDefaults);
            var saveRect=Rect("Save",box,new Vector2(1,0),new Vector2(1,0),new Vector2(-190,18),new Vector2(-24,58));Button("Save",saveRect,"LƯU",SaveChanges);
            panel.SetActive(false);
        }
    }
}
```
</details>

---

# BƯỚC 9B: Sửa thêm sau khi merge `main` (3 chỗ, mỗi chỗ 1 dòng)

Nhánh `main` có thêm phím **I** (túi đồ), **B** (cất đồ), **C** (bảng nguyên liệu) và 14 người dân đứng trước quán. Đang gõ chat mà gõ chữ i, b, c thì các bảng này bật lên, còn 14 người trước quán thì chưa nói chuyện được. Sửa 3 dòng:

### Chỗ 1: `GỐC\Assets\_Game\Scripts\Interaction\PlayerInventory.cs` (Ctrl+F: `BicycleRide.Active)return;`)
**CŨ**
```csharp
            if(ControlsMenu.IsOpen||CityDialogueUI.IsOpen||IngredientStockUI.BlocksGameplay||BicycleRide.Active)return;
```
**MỚI**
```csharp
            if(ControlsMenu.IsOpen||CityDialogueUI.IsOpen||IngredientStockUI.BlocksGameplay||BicycleRide.Active||StaffTaskUI.IsModal)return; // đang gõ chat: I/B là chữ, không phải phím tắt
```

### Chỗ 2: `GỐC\Assets\_Game\Scripts\UI\IngredientStockUI.cs` (Ctrl+F: `GameAction.StockOverview)){`)
**CŨ**
```csharp
            if(GameBindings.Pressed(GameAction.StockOverview)){GameBindings.Consume(GameAction.StockOverview);Open();}
```
**MỚI**
```csharp
            if(!StaffTaskUI.IsModal&&GameBindings.Pressed(GameAction.StockOverview)){GameBindings.Consume(GameAction.StockOverview);Open();} // đang gõ chat: C là chữ
```

### Chỗ 3: `GỐC\Assets\_Game\Scripts\Management\TownPedestrians.cs` (Ctrl+F: `side=0,speed=walkSpeed`)
**CŨ**
```csharp
            walkers.Add(new Walker{body=body,animator=animator,from=from,to=nearest,side=0,speed=walkSpeed*Random.Range(.85f,1.1f)});
```
**MỚI**
```csharp
            walkers.Add(new Walker{body=body,animator=animator,from=from,to=nearest,side=0,speed=walkSpeed*Random.Range(.85f,1.1f),talk=NpcTalkable.Attach(body.gameObject,"Người đi đường",2.15f,true)});
```

**Vì sao:** `StaffTaskUI.IsModal` đúng khi đang mở chat với nhân viên **hoặc** với người đi đường, nên chặn được phím tắt trong cả hai trường hợp. Chỗ 3 nằm trong hàm nhận 14 người dân trước quán vào nhóm người đi đường; thêm `talk=...` thì họ cũng có thân va chạm và nói chuyện được.

---

# BƯỚC 10: Chạy thử

Backend phải đang chạy (bước 2). Trong Unity, đợi Console không còn dòng đỏ, mở `Restaurant_District1` rồi bấm **Play**.

| Thử | Kết quả đúng |
|---|---|
| Đi thẳng vào một người đi đường | **Bị chặn lại**, họ than *"Ối!…"* trên đầu |
| Đứng chắn trước mặt người đang đi tới | Họ dừng, nói *"Cho tui đi nhờ chút nha!"*, khoảng 3 giây sau đi tiếp |
| Nhìn vào người đi đường khi đứng gần | Đáy màn hình hiện **"F · Nói chuyện với … (người đi đường)"** |
| Bấm F | Khung chat hiện ở cuối màn hình, người đó đứng lại và quay mặt về phía bạn |
| Gõ `chú ơi gần đây có gì chơi không` rồi Enter | Chữ trả lời hiện trong khung **và** trên đầu nhân vật. **Không** bật menu phím tắt |
| Gõ chữ có `o`, `e`, `x`, `i`, `b`, `c` hoặc `V` hoa | Chữ hiện đủ trong ô. Quán **không** bị đóng, không bật tháo dỡ, không mở bảng nhân viên, túi đồ hay bảng nguyên liệu |
| Nói chuyện với một người dân đứng trước quán | Cũng chat được như người đi đường |
| Esc | Đóng chat, người đó đi tiếp |
| Nói chuyện với khách đang chờ món: `chị thấy quán sao` | Trả lời theo món đã gọi và thời gian chờ |
| Đi vào nhân viên trong bếp | Bị chặn, góc màn hình báo *"Lan: Ối, sếp đi từ từ…"* |
| Nhìn nhân viên rồi bấm F | Vẫn mở hội thoại **nhân viên** như cũ |
| Chat với nhân viên, gõ rồi Enter | Gửi được, **không** bật menu phím |
| Tắt uvicorn rồi chat với người đi đường | Hiện câu có sẵn kèm dòng đỏ *"(AI chưa trả lời được…)"*, game không treo |

## Gặp lỗi

| Triệu chứng | Cách xử lý |
|---|---|
| `The type or namespace name 'NpcChatUI' could not be found` | Chưa làm bước 4, hoặc tên file và tên class không khớp (`NpcChatUI.cs` ↔ `class NpcChatUI`) |
| Không hiện gợi ý "F · Nói chuyện" | Kiểm tra đang ở scene `Restaurant_District1`. Trong Hierarchy, lúc Play, người chơi phải có component `NpcChatUI` |
| Vẫn đi xuyên người đi đường | Lúc Play, chọn 1 "Người đi đường" trong Hierarchy, phải có object con **"Thân va chạm"** |
| Backend báo `422` khi gọi `/npc` | Tên field C# (`NpcChatRequest` trong `NpcChatUI.cs`) và Python không khớp |
| Uvicorn báo `HTTP 404` cho `/npc` | Chưa lưu `server.py`, hoặc uvicorn chạy không có `--reload` thì phải chạy lại |
| Chữ trên đầu bị ô vuông | Font không có dấu tiếng Việt. Code đã lấy `RestaurantTasks.Current.font`, kiểm tra font đó có được gán không |

Chép dòng đỏ trong Console hoặc log trong cửa sổ uvicorn để tìm nguyên nhân và sửa.

## Muốn lùi lại?
Mọi file đều đã commit trên nhánh `backend-ai-nhan-vien`. Lấy lại bản trước khi làm tính năng này thì chạy ở thư mục GỐC (thay `<mã-commit>` bằng commit trước đó, xem bằng `git log --oneline`):
```powershell
git restore --source <mã-commit> Assets/_Game/Scripts/Management/TownPedestrians.cs Assets/_Game/Scripts/Management/CustomerDirector.cs Assets/_Game/Scripts/UI/ContextInteractionHint.cs Assets/_Game/Scripts/UI/ControlsMenu.cs
```
Hai file mới thì xoá trong Unity: `NpcTalkable.cs`, `NpcChatUI.cs`.
