# Hướng dẫn: Nhân viên AI (chat tự do + giao việc bằng câu nói)

Thư mục gốc dự án (gọi tắt là **GỐC**): `G:\CongNgheMoi\PROJECT_CK\FastFoodShop_unityProject_latest`

Có tất cả **4 file**. Mỗi file được trình bày theo 2 phần:
- **Phần A: Những khúc thay đổi.** Đặt code CŨ cạnh code MỚI, kèm giải thích vì sao phải đổi.
- **Phần B: File hoàn chỉnh.** Dán đè cả file cho chắc, hoặc dùng để đối chiếu sau khi tự sửa theo Phần A.

| Bước | Thư mục | File | Mức thay đổi |
|---|---|---|---|
| 1 | `GỐC\Backend\FastFoodAI` | `server.py` | Viết lại gần hết (đổi thư viện gọi AI) |
| 2 | (không có file) | | Chạy backend và test |
| 3 | `GỐC\Assets\_Game\Scripts\AI` | `StaffCloudAI.cs` | Sửa nhiều chỗ (gửi thêm dữ liệu, nhận thêm lệnh) |
| 4 | `GỐC\Assets\_Game\Scripts\AI` | `StaffAiActions.cs` | **File mới** |
| 5 | `GỐC\Assets\_Game\Scripts\Management` | `StaffTaskUI.cs` | Sửa 6 chỗ nhỏ |
| 6 | Unity | scene `Restaurant_District1` | Chạy thử |

**Luồng chạy sau khi sửa** (đọc kỹ sơ đồ này thì hiểu được cả 4 file):
```
Người chơi gõ "Lan qua bếp giúp anh"           ← StaffTaskUI.cs (ô chat, Bước 5)
   ▼
StaffCloudAI.Ask(): gom trạng thái quán         ← StaffCloudAI.cs (Bước 3)
   ▼  POST http://127.0.0.1:8011/chat (JSON)
server.py gửi prompt cho Gemini và nhận JSON    ← server.py (Bước 1)
   ▼  {"reply":"Dạ em qua liền!","action":{"type":"set_role","role":"Kitchen"}}
StaffTaskUI hiện câu trả lời
   ▼
StaffAiActions.Apply(): chạy lệnh thật          ← StaffAiActions.cs (Bước 4)
   member.SetRole(StaffRole.Kitchen)
```

**Ý tưởng chính:** AI chỉ được *đề xuất* lệnh. Unity mới là bên *quyết định* có làm hay không, và chỉ chạy những lệnh nằm trong danh sách cho phép. Khi backend lỗi, game dùng câu trả lời có sẵn nên không bao giờ bị kẹt.

> **Lỡ sửa hỏng thì sao?** 3 file cũ đều đã được commit, chạy lệnh này ở thư mục GỐC để lấy lại bản cũ:
> ```powershell
> git restore Backend/FastFoodAI/server.py Assets/_Game/Scripts/AI/StaffCloudAI.cs Assets/_Game/Scripts/Management/StaffTaskUI.cs
> ```

---
---

# BƯỚC 1: `server.py`

📁 `GỐC\Backend\FastFoodAI\server.py` (mở bằng VS Code)

## 1A. Những khúc thay đổi

### Thay đổi 1: Đổi thư viện, từ `google-genai` sang `openai`

**CŨ** (dòng 1–8):
```python
from fastapi import FastAPI, HTTPException
from google import genai
from google.genai import errors, types
from pydantic import BaseModel, Field

app = FastAPI(title="FastFood AI")
# Tự động lấy API key từ biến môi trường GEMINI_API_KEY
client = genai.Client()
```
**MỚI:**
```python
import json
import os
from typing import Literal

from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from openai import APIConnectionError, APIStatusError, AsyncOpenAI, RateLimitError
from pydantic import BaseModel, Field, ValidationError

load_dotenv()
AI_BASE_URL = os.getenv("AI_BASE_URL", "https://generativelanguage.googleapis.com/v1beta/openai/")
AI_MODEL = os.getenv("AI_MODEL", "gemini-3.5-flash")
AI_API_KEY = os.getenv("AI_API_KEY") or os.getenv("GEMINI_API_KEY") or "local"
AI_MAX_TOKENS = int(os.getenv("AI_MAX_TOKENS", "1024"))
AI_REASONING = os.getenv("AI_REASONING", "low")
AI_FORCE_JSON = os.getenv("AI_FORCE_JSON", "1") == "1"

client = AsyncOpenAI(base_url=AI_BASE_URL, api_key=AI_API_KEY, timeout=20)
app = FastAPI(title="FastFood AI")
```
**Vì sao đổi:**
- Thư viện `google-genai` chỉ gọi được Gemini. Thư viện `openai` gọi được **cả Gemini, Ollama và LM Studio**, vì cả ba đều có cổng "tương thích OpenAI". Muốn đổi sang AI khác chỉ cần sửa `AI_BASE_URL` và `AI_MODEL` trong `.env`, không phải viết lại code.
- `load_dotenv()` đọc file `.env`, còn `os.getenv("TÊN", "mặc định")` lấy từng giá trị trong đó. Thiếu dòng nào thì dùng giá trị mặc định.
- Model mặc định đổi sang `gemini-3.5-flash`, vì **`gemini-2.5-flash` không còn mở cho tài khoản mới** (gọi sẽ báo 404).
- `AI_MAX_TOKENS=1024` và `AI_REASONING="low"`: model mới có bước "suy nghĩ" trước khi trả lời, và phần suy nghĩ này cũng ăn vào giới hạn token. Code cũ để giới hạn 180 token nên câu trả lời dễ bị cụt giữa chừng (đã test thật và bị cắt).
- Hai thư viện `openai` và `python-dotenv` **đã có sẵn** trong `.venv`, không cần cài thêm.

### Thay đổi 2: Mở rộng dữ liệu Unity gửi lên

**CŨ:**
```python
class StaffQuestion(BaseModel):
    employee: str = Field(min_length=1, max_length=100)
    role: str = Field(min_length=1, max_length=100)
    question: str = Field(min_length=1, max_length=300)
    kitchen_tickets: int = Field(ge=0)
    waiting_customers: int = Field(ge=0)
    game_reply: str = ""
```
**MỚI:**
```python
class StaffInfo(BaseModel):          # thông tin 1 nhân viên khác trong quán
    name: str
    role: str
    activity: str = ""
    paused: bool = False


class ChatTurn(BaseModel):           # 1 câu trong lịch sử hội thoại
    speaker: str  # "manager" hoặc "staff"
    text: str


class StaffChatRequest(BaseModel):
    employee: str = Field(min_length=1, max_length=100)
    role: str
    personality: str = ""            # MỚI: tính cách
    activity: str = ""               # MỚI: đang làm gì
    paused: bool = False             # MỚI: có đang tạm dừng không
    message: str = Field(min_length=1, max_length=300)   # ĐỔI TÊN: question -> message
    shop_open: bool = True           # MỚI
    kitchen_tickets: int = Field(ge=0)
    waiting_customers: int = Field(ge=0)
    dirty_spots: int = Field(ge=0, default=0)            # MỚI: số chỗ bẩn
    inventory: str = ""              # MỚI: tồn kho
    staff: list[StaffInfo] = []      # MỚI: danh sách nhân viên
    history: list[ChatTurn] = []     # MỚI: lịch sử chat
    game_reply: str = ""
```
**Vì sao đổi:**
- Trước đây AI chỉ biết 2 con số, nên hỏi "kho còn thịt không?" là nó chịu. Gửi thêm tồn kho, chỗ bẩn, danh sách nhân viên thì AI trả lời đúng tình hình quán.
- `history` giúp AI nhớ những câu vừa nói, nên hỏi nối tiếp vẫn hiểu.
- Đổi tên `question` thành `message`, vì giờ người chơi có thể gõ lệnh chứ không chỉ đặt câu hỏi.
- ⚠️ **Tên field ở đây phải trùng 100% với tên field bên C#** (Bước 3). Lệch tên là backend báo lỗi 422.

### Thay đổi 3 (MỚI): Định nghĩa dữ liệu trả về, gồm câu nói và hành động

Code cũ chỉ trả về `{"reply": "..."}`. Code mới thêm:
```python
class StaffAction(BaseModel):
    type: Literal["none", "set_role", "assign_job", "pause", "resume"] = "none"
    role: Literal["None", "Kitchen", "Order", "Cleaning", "Stock"] = "None"
    job: Literal["None", "MakeBurger", "CookMeat", "DeliverBurger"] = "None"


class StaffReply(BaseModel):
    reply: str
    action: StaffAction = StaffAction()
```
**Giải thích:**
- `Literal[...]` có nghĩa là **chỉ được nhận đúng các giá trị liệt kê**. AI có bịa ra `"type": "fly"` thì cũng bị loại ngay tại đây.
- Các giá trị `Kitchen`, `MakeBurger`… đặt **trùng tên** với enum `StaffRole` và `EmployeeJob` trong game, để bên C# dễ đối chiếu.

### Thay đổi 4: Câu dặn AI (system prompt)

**CŨ** (viết thẳng bên trong hàm `chat`):
```python
system_instruction=(
    "Bạn là nhân viên trong một quán thức ăn nhanh ở Quận 1. "
    ...
    "Chỉ dùng dữ liệu được cung cấp. Nếu thiếu thông tin, hãy nói rõ."
),
```
**MỚI** (tách ra thành biến `SYSTEM_PROMPT` riêng): giữ ý cũ, thêm 3 phần:
1. Trả lời theo `personality` (tính cách).
2. **Danh sách hành động** AI được phép chọn, có giải thích từng cái (`set_role`, `assign_job`, `pause`, `resume`, `none`).
3. **Bắt buộc trả về JSON** đúng dạng `{"reply": "...", "action": {...}}`.

**Vì sao:** AI không tự biết game có những lệnh gì. Phải liệt kê rõ trong prompt thì nó mới chọn đúng. Tách ra thành biến riêng cũng giúp dễ chỉnh câu dặn mà không phải đụng tới logic.

### Thay đổi 5 (MỚI): Hàm `parse_reply()` để "dọn" câu trả lời của AI

```python
def parse_reply(raw: str) -> StaffReply | None:
    text = raw.strip()
    start, end = text.find("{"), text.rfind("}")
    if start != -1 and end > start:
        try:
            data = json.loads(text[start : end + 1])
            ...
```
**Giải thích:** AI không phải lúc nào cũng trả JSON sạch. Có lúc nó bọc trong <code>```json</code>, có lúc thêm chữ thừa, có lúc bị cắt giữa chừng. Hàm này:
- Cắt lấy phần nằm giữa `{` đầu tiên và `}` cuối cùng.
- `action` sai danh sách thì bỏ lệnh, chỉ giữ câu nói.
- JSON hỏng hẳn thì trả về `None` để báo lỗi, khi đó Unity sẽ dùng câu có sẵn.
- AI trả chữ thường (không có JSON) thì coi cả đoạn là câu nói.

### Thay đổi 6: Thân hàm `/chat`, đổi cách gọi AI

**CŨ:**
```python
@app.post("/chat")
async def chat(data: StaffQuestion):
    try:
        response = await client.aio.models.generate_content(
            model="gemini-2.5-flash",
            contents=data.model_dump_json(),
            config=types.GenerateContentConfig(...),
        )
    except errors.APIError as error:
        ...
    reply = (response.text or "").strip()
    ...
    return {"reply": reply}
```
**MỚI:**
```python
@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    kwargs = dict(
        model=AI_MODEL,
        messages=[
            {"role": "system", "content": SYSTEM_PROMPT},
            {"role": "user", "content": data.model_dump_json()},
        ],
        temperature=0.5,
        max_tokens=AI_MAX_TOKENS,
    )
    if AI_FORCE_JSON:
        kwargs["response_format"] = {"type": "json_object"}
    ...
    response = await client.chat.completions.create(**kwargs)
    ...
    result = parse_reply(raw)
    ...
    return result
```
**Giải thích:**
- `messages` là cách gọi chuẩn kiểu OpenAI. `system` là câu dặn, `user` là toàn bộ dữ liệu game dạng JSON.
- `response_format={"type":"json_object"}` ép AI trả về JSON. LM Studio không hỗ trợ tuỳ chọn này nên có công tắc `AI_FORCE_JSON` để tắt.
- Bắt lỗi theo từng loại: `RateLimitError` (429, hết lượt), `APIStatusError` (AI trả lỗi), `APIConnectionError` (mất mạng). Loại nào cũng báo về Unity bằng mã HTTP rõ ràng.
- Có thêm dòng `print(...)` in ra câu gốc AI trả về, để debug ngay trong cửa sổ uvicorn.

### Thay đổi 7: `/chat/test` biết đoán lệnh

**CŨ:** chỉ trả về một câu cố định. **MỚI:** dò từ khoá ("bếp", "nướng", "dừng"…) để tạo `action`.
**Vì sao:** để test phía Unity (đổi vị trí, giao việc) mà **không tốn lượt gọi AI**.

### Thay đổi 8: `/health` in thêm model đang dùng
Mở `http://127.0.0.1:8011/health` là biết backend đang gọi model nào.

## 1B. File `server.py` hoàn chỉnh

`Ctrl + A`, `Delete`, dán đè, `Ctrl + S`.

```python
import json
import os
from typing import Literal

from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from openai import APIConnectionError, APIStatusError, AsyncOpenAI, RateLimitError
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
# 4) ENDPOINT
# ---------------------------------------------------------------------------
@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    kwargs = dict(
        messages=[
            {"role": "system", "content": SYSTEM_PROMPT},
            {"role": "user", "content": data.model_dump_json()},
        ],
        temperature=0.5,
        max_tokens=AI_MAX_TOKENS,
    )
    if AI_FORCE_JSON:
        kwargs["response_format"] = {"type": "json_object"}
    if AI_REASONING:
        kwargs["reasoning_effort"] = AI_REASONING

    response, last_error = None, None
    for model in AI_MODELS:  # thử lần lượt từng model cho tới khi có 1 cái trả lời
        try:
            response = await client.chat.completions.create(model=model, **kwargs)
            break
        except APIStatusError as error:  # RateLimitError (429) cũng là APIStatusError
            print(f"[AI] {model}: HTTP {error.status_code}", flush=True)
            last_error = error
            if error.status_code not in RETRY_STATUS:
                break  # lỗi khác (sai key, sai tên model...) -> đổi model cũng vô ích
        except APIConnectionError as error:  # gồm cả hết thời gian chờ (timeout)
            print(f"[AI] {model}: không kết nối được ({error})", flush=True)
            last_error = error

    if response is None:
        if isinstance(last_error, RateLimitError):
            raise HTTPException(429, "AI đang bị giới hạn lượt gọi, thử lại sau ít giây.")
        if isinstance(last_error, APIStatusError):
            raise HTTPException(502, f"AI trả về HTTP {last_error.status_code}.")
        raise HTTPException(503, "Backend chưa kết nối được tới AI.")

    raw = response.choices[0].message.content or ""
    print(f"[AI] {response.model} | {data.employee} <- {data.message!r}\n[AI] -> {raw}", flush=True)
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


@app.get("/health")
async def health():
    return {"status": "ok", "model": AI_MODEL, "models": AI_MODELS, "base_url": AI_BASE_URL}
```

---

# BƯỚC 2: Chạy và test backend

📁 Mở PowerShell tại `GỐC\Backend\FastFoodAI`. Mẹo: mở thư mục trong File Explorer, gõ `powershell` vào thanh địa chỉ rồi Enter.
```powershell
.\.venv\Scripts\uvicorn.exe server:app --port 8011 --reload
```
Thấy dòng `[AI] gemini-3.5-flash @ ...` là backend đã chạy. **Giữ nguyên cửa sổ này** trong lúc chơi.

**Test:** mở `http://127.0.0.1:8011/docs`, chọn **POST /chat**, bấm **Try it out**, dán đoạn sau rồi bấm **Execute**:
```json
{"employee":"Lan","role":"Bếp","message":"Lan qua quầy nhận order giúp anh","kitchen_tickets":3,"waiting_customers":2}
```
Kết quả đúng: `"type": "set_role"` và `"role": "Order"`.

---
---

# BƯỚC 3: `StaffCloudAI.cs`

📁 `GỐC\Assets\_Game\Scripts\AI\StaffCloudAI.cs`
(Trong Unity: cửa sổ Project, vào `Assets > _Game > Scripts > AI`, rồi double-click file.)

## 3A. Những khúc thay đổi

### Thay đổi 1: Thêm `using`
**CŨ:**
```csharp
using System;
using System.Collections;
using System.Text;
```
**MỚI:**
```csharp
using System;
using System.Collections;
using System.Collections.Generic;   // MỚI: cho Dictionary, List (lưu lịch sử chat)
using System.Linq;                  // MỚI: cho .Where() .Select() (gom danh sách nhân viên)
using System.Text;
```

### Thay đổi 2: Địa chỉ backend có công tắc test / thật
**CŨ:**
```csharp
private const string Endpoint = "http://127.0.0.1:8011/chat/test";
```
**MỚI:**
```csharp
public static bool UseTestEndpoint = false;
const string BaseUrl = "http://127.0.0.1:8011";
static string Endpoint => BaseUrl + (UseTestEndpoint ? "/chat/test" : "/chat");
const int MaxHistory = 6;
```
**Vì sao:** code cũ luôn gọi `/chat/test`, tức là **chưa bao giờ gọi AI thật**. Giờ chỉ cần đổi 1 chữ `true`/`false` là chuyển qua lại. `MaxHistory = 6` nghĩa là nhớ 6 câu gần nhất.

### Thay đổi 3: Class dữ liệu gửi đi và nhận về
**CŨ:**
```csharp
[Serializable]
private class StaffQuestion
{
    public string employee;
    public string role;
    public string question;
    public int kitchen_tickets;
    public int waiting_customers;
    public string game_reply;
}

[Serializable]
private class StaffAnswer
{
    public string reply;
}
```
**MỚI:**
```csharp
[Serializable] public class StaffInfo { public string name, role, activity; public bool paused; }
[Serializable] public class ChatTurn { public string speaker, text; }

[Serializable]
class StaffChatRequest
{
    public string employee, role, personality, activity, message, inventory, game_reply;
    public bool paused, shop_open;
    public int kitchen_tickets, waiting_customers, dirty_spots;
    public StaffInfo[] staff;
    public ChatTurn[] history;
}

[Serializable] public class StaffAction { public string type = "none", role = "None", job = "None"; }
[Serializable] class StaffAnswer { public string reply; public StaffAction action; }
```
**Giải thích:**
- Đây là "bản sao" bên C# của các class Python ở Bước 1, **cùng tên field**. `JsonUtility.ToJson()` biến class thành JSON, còn `JsonUtility.FromJson()` làm ngược lại.
- `StaffAnswer` có thêm `action`, vì giờ AI trả về cả lệnh.
- `StaffAction` là `public`, vì file khác (`StaffAiActions.cs`, `StaffTaskUI.cs`) cần dùng tới.
- Cách viết `public string name, role, activity;` chỉ là khai báo gộp nhiều field trên một dòng cho gọn, ý nghĩa y như code cũ.

### Thay đổi 4 (MỚI): Trí nhớ hội thoại
```csharp
static readonly Dictionary<string, List<ChatTurn>> histories = new Dictionary<string, List<ChatTurn>>();

static List<ChatTurn> HistoryOf(StaffMember member) { ... }        // lấy lịch sử của 1 người
static void Remember(List<ChatTurn> history, string speaker, string text) { ... } // thêm câu, quá 6 câu thì xoá câu cũ nhất
```
**Giải thích:** `Dictionary` dùng `id` của nhân viên làm khoá, nên **mỗi người có lịch sử riêng**. Nói chuyện với Lan xong quay sang Minh thì Minh không biết Lan vừa nói gì. Lịch sử giới hạn 6 câu để không gửi quá dài, đỡ tốn token.

### Thay đổi 5 (MỚI): Tính cách
```csharp
static readonly string[] Personalities = { "chăm chỉ, lễ phép nhưng hay lo lắng", ... };
static string PersonalityOf(StaffMember member) { ... }
```
**Giải thích:** cộng mã các chữ cái trong tên rồi chia lấy dư cho số tính cách. Nhờ vậy **cùng một tên thì luôn ra cùng một tính cách**, mà không phải sửa prefab hay scene.

### Thay đổi 6: Tham số của hàm `Ask()`
**CŨ:**
```csharp
public static IEnumerator Ask(
    StaffMember employee, RestaurantTasks tasks,
    string question, string originalReply,
    Action<string> showReply)
```
**MỚI:**
```csharp
public static IEnumerator Ask(
    StaffMember member, RestaurantTasks tasks,
    string message, string fallbackReply,
    Action<string, StaffAction> done)
```
**Giải thích:** hàm callback cũ chỉ nhận về 1 chuỗi (`Action<string>`). Giờ nó nhận **2 thứ: câu nói và lệnh** (`Action<string, StaffAction>`). Đổi tên `originalReply` thành `fallbackReply` cho rõ nghĩa: đây là câu dự phòng khi AI lỗi.

### Thay đổi 7: Gom thêm dữ liệu vào `payload`
**CŨ:** chỉ có 6 field. **MỚI:** thêm tính cách, việc đang làm, trạng thái quán, tồn kho, số chỗ bẩn, danh sách nhân viên và lịch sử:
```csharp
dirty_spots = tasks.DirtyCount,
inventory = tasks.day.inventory.Summary,
staff = tasks.staff.Where(s => s != null).Select(s => new StaffInfo { ... }).ToArray(),
history = history.ToArray(),
```
**Giải thích:** tất cả dữ liệu này **đã có sẵn trong game**: `DirtyCount` ở `RestaurantTasks`, `inventory.Summary` ở `FoodInventory`. Ở đây chỉ việc lấy ra. `Where(...).Select(...).ToArray()` là LINQ, có nghĩa: lọc ra nhân viên còn tồn tại, biến mỗi người thành một `StaffInfo`, rồi gom lại thành mảng.

### Thay đổi 8: Khi lỗi thì dùng câu có sẵn
**CŨ:**
```csharp
showReply("Chưa lấy được câu trả lời từ backend.");
```
**MỚI:**
```csharp
Debug.LogWarning($"[Staff AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");
done(fallbackReply + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>", null);
```
**Vì sao:** khi backend tắt hoặc mất mạng lúc demo, người chơi vẫn nhận được câu trả lời hợp lý, không bị kẹt. Log cũng in thêm mã lỗi và nội dung lỗi để dễ debug.

### Thay đổi 9: Timeout và ghi nhớ
- `request.timeout = 10` đổi thành `25`, vì AI có lúc trả lời chậm.
- Sau khi có câu trả lời thì gọi `Remember(...)` hai lần (câu của quản lý và câu của nhân viên) rồi mới gọi `done(reply, answer?.action)`.

## 3B. File `StaffCloudAI.cs` hoàn chỉnh

`Ctrl + A`, `Delete`, dán đè, `Ctrl + S`.

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace FastFoodPrototype
{
    // Gửi câu nói + trạng thái quán lên backend Python, nhận lại câu trả lời + 1 hành động.
    public static class StaffCloudAI
    {
        // true = gọi /chat/test (không tốn lượt AI, đoán lệnh bằng từ khóa) · false = gọi AI thật
        public static bool UseTestEndpoint = false;
        const string BaseUrl = "http://127.0.0.1:8011";
        static string Endpoint => BaseUrl + (UseTestEndpoint ? "/chat/test" : "/chat");
        const int MaxHistory = 6; // nhớ 6 câu gần nhất (3 lượt hỏi-đáp) cho mỗi nhân viên

        // ===== Dữ liệu gửi đi: tên field phải TRÙNG với class Python trong server.py =====
        [Serializable] public class StaffInfo { public string name, role, activity; public bool paused; }
        [Serializable] public class ChatTurn { public string speaker, text; }

        [Serializable]
        class StaffChatRequest
        {
            public string employee, role, personality, activity, message, inventory, game_reply;
            public bool paused, shop_open;
            public int kitchen_tickets, waiting_customers, dirty_spots;
            public StaffInfo[] staff;
            public ChatTurn[] history;
        }

        // ===== Dữ liệu nhận về =====
        [Serializable] public class StaffAction { public string type = "none", role = "None", job = "None"; }
        [Serializable] class StaffAnswer { public string reply; public StaffAction action; }

        // ===== Trí nhớ hội thoại: mỗi nhân viên một danh sách riêng =====
        static readonly Dictionary<string, List<ChatTurn>> histories = new Dictionary<string, List<ChatTurn>>();

        static List<ChatTurn> HistoryOf(StaffMember member)
        {
            string key = string.IsNullOrEmpty(member.id) ? member.displayName : member.id;
            if (!histories.TryGetValue(key, out var list)) histories[key] = list = new List<ChatTurn>();
            return list;
        }

        static void Remember(List<ChatTurn> history, string speaker, string text)
        {
            history.Add(new ChatTurn { speaker = speaker, text = text });
            while (history.Count > MaxHistory) history.RemoveAt(0);
        }

        // ===== Tính cách: chọn theo tên để mỗi người luôn giữ một tính cách =====
        static readonly string[] Personalities =
        {
            "chăm chỉ, lễ phép nhưng hay lo lắng",
            "vui tính, hay pha trò nhẹ nhàng",
            "ít nói, làm nhanh, trả lời thẳng thắn",
            "nhiệt tình, hay khen đồng nghiệp",
        };

        static string PersonalityOf(StaffMember member)
        {
            int sum = 0;
            foreach (char c in member.displayName) sum += c;
            return Personalities[sum % Personalities.Length];
        }

        static string ActivityOf(StaffMember s) => s.worker.IsBusy ? s.worker.Status : s.activity;

        public static IEnumerator Ask(
            StaffMember member,
            RestaurantTasks tasks,
            string message,
            string fallbackReply,
            Action<string, StaffAction> done)
        {
            var history = HistoryOf(member);

            // 1) Gom trạng thái game
            var payload = new StaffChatRequest
            {
                employee = member.displayName,
                role = RestaurantTasks.RoleName(member.role),
                personality = PersonalityOf(member),
                activity = ActivityOf(member),
                paused = member.manuallyPaused,
                message = message,
                shop_open = tasks.day.shop.IsOpen,
                kitchen_tickets = tasks.KitchenWork,
                waiting_customers = tasks.UnrecordedCount,
                dirty_spots = tasks.DirtyCount,
                inventory = tasks.day.inventory.Summary,
                staff = tasks.staff.Where(s => s != null).Select(s => new StaffInfo
                {
                    name = s.displayName,
                    role = RestaurantTasks.RoleName(s.role),
                    activity = ActivityOf(s),
                    paused = s.manuallyPaused
                }).ToArray(),
                history = history.ToArray(),
                game_reply = fallbackReply
            };

            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

            // 2) Gửi POST lên backend
            using (var request = new UnityWebRequest(Endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 25;

                yield return request.SendWebRequest();

                // 3) Lỗi (backend tắt, mất mạng, hết lượt 429...) -> dùng câu trả lời có sẵn của game
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Staff AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");
                    done(fallbackReply + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>", null);
                    yield break;
                }

                // 4) Đọc JSON trả về
                StaffAnswer answer = null;
                try { answer = JsonUtility.FromJson<StaffAnswer>(request.downloadHandler.text); }
                catch (Exception e) { Debug.LogWarning("[Staff AI] JSON lỗi: " + e.Message); }

                string reply = string.IsNullOrWhiteSpace(answer?.reply) ? fallbackReply : answer.reply;

                Remember(history, "manager", message);
                Remember(history, "staff", reply);
                done(reply, answer?.action);
            }
        }
    }
}
```

---
---

# BƯỚC 4: `StaffAiActions.cs` (FILE MỚI)

📁 Thư mục: `GỐC\Assets\_Game\Scripts\AI` (cùng chỗ với Bước 3)

**Tạo file** bằng một trong hai cách:
- **VS Code / File Explorer:** chuột phải vào thư mục, chọn New File, đặt tên `StaffAiActions.cs`.
- **Unity:** trong cửa sổ Project, vào `Assets > _Game > Scripts > AI`, chuột phải, chọn **Create > Scripting > Empty C# Script**, đặt tên `StaffAiActions`.

Tên file phải đúng chữ hoa, chữ thường. File `.meta` thì Unity tự tạo.

## 4A. File này làm gì

Đây là **"người gác cổng"** đứng giữa AI và game:

| AI trả về | Hàm game được gọi | Hàm này có sẵn ở đâu |
|---|---|---|
| `set_role` + `Kitchen` / `Order` / `Cleaning` / `Stock` / `None` | `member.SetRole(StaffRole.X)` | `StaffMember.cs` |
| `assign_job` + `MakeBurger` / `CookMeat` / `DeliverBurger` | `member.SetRole(None)` rồi `member.worker.Assign(EmployeeJob.X)` | `EmployeeWorker.cs` |
| `pause` / `resume` | `member.SetPaused(true/false)` | `StaffMember.cs` |
| Bất kỳ giá trị nào khác | **Không làm gì**, trả về câu báo lỗi | |

**Điểm quan trọng:**
- Dùng `switch` trên **chuỗi cố định**, không dùng `Enum.Parse`. Nếu dùng `Enum.Parse` thì AI gửi `"3"` vẫn ra được một enum hợp lệ.
- Toàn bộ là **gọi lại các hàm có sẵn**, giống y như khi người chơi bấm nút trong menu cũ (xem `ChooseOption` trong `StaffTaskUI.cs`). Vì vậy không phải viết thêm logic gameplay mới.
- `ClosesDialog()`: đổi vị trí và giao việc thì phải đóng hội thoại để nhân viên đi làm, giống menu cũ.

## 4B. File `StaffAiActions.cs` hoàn chỉnh

```csharp
using UnityEngine;

namespace FastFoodPrototype
{
    // Biến "action" AI trả về thành lệnh thật trong game.
    // QUAN TRỌNG: chỉ chạy những lệnh nằm trong switch dưới đây -> AI trả sai cũng không phá game.
    public static class StaffAiActions
    {
        public static bool IsNone(StaffCloudAI.StaffAction a) =>
            a == null || string.IsNullOrEmpty(a.type) || a.type == "none";

        // Đổi vị trí / giao việc thì nên đóng hội thoại để nhân viên đi làm (giống menu cũ)
        public static bool ClosesDialog(StaffCloudAI.StaffAction a) =>
            a != null && (a.type == "set_role" || a.type == "assign_job");

        // Trả về null nếu làm được, hoặc câu báo lỗi nếu không làm được
        public static string Apply(StaffMember member, StaffCloudAI.StaffAction a)
        {
            if (!member || IsNone(a)) return null;
            Debug.Log($"[Staff AI] {member.displayName}: {a.type} role={a.role} job={a.job}");

            switch (a.type)
            {
                case "set_role":
                    StaffRole role;
                    switch (a.role)
                    {
                        case "Kitchen": role = StaffRole.Kitchen; break;
                        case "Order": role = StaffRole.Order; break;
                        case "Cleaning": role = StaffRole.Cleaning; break;
                        case "Stock": role = StaffRole.Stock; break;
                        case "None": role = StaffRole.None; break;
                        default: return "Vị trí không hợp lệ: " + a.role;
                    }
                    member.SetRole(role);
                    return null;

                case "assign_job":
                    EmployeeJob job;
                    switch (a.job)
                    {
                        case "MakeBurger": job = EmployeeJob.MakeBurger; break;
                        case "CookMeat": job = EmployeeJob.CookMeat; break;
                        case "DeliverBurger": job = EmployeeJob.DeliverBurger; break;
                        default: return "Việc không hợp lệ: " + a.job;
                    }
                    member.SetRole(StaffRole.None);          // giống nút menu cũ: bỏ vị trí rồi làm việc lẻ
                    return member.worker.Assign(job) ? null : "Chưa giao được việc (xem thông báo trên HUD).";

                case "pause":
                    member.SetPaused(true);
                    return null;

                case "resume":
                    member.SetPaused(false);
                    return null;

                default:
                    return "Lệnh không hỗ trợ: " + a.type;
            }
        }
    }
}
```

---
---

# BƯỚC 5: `StaffTaskUI.cs` (sửa 6 chỗ)

📁 `GỐC\Assets\_Game\Scripts\Management\StaffTaskUI.cs`

## 5A. Những khúc thay đổi

Mỗi chỗ đều có từ khoá để `Ctrl + F` cho nhanh.

### Chỗ 1: Thêm `using` (dòng 1–2)
**CŨ:**
```csharp
using System;
using System.Linq;
```
**MỚI:**
```csharp
using System;
using System.Collections;
using System.Linq;
```
**Vì sao:** hàm mới `CloseThenApply()` trả về `IEnumerator` (coroutine), mà kiểu này nằm trong `System.Collections`.

### Chỗ 2: Thêm biến (Ctrl+F: `private Coroutine pendingAiReply;`)
**CŨ:**
```csharp
        private Coroutine pendingAiReply;
```
**MỚI:** giữ dòng cũ, **thêm 5 dòng ngay bên dưới**:
```csharp
        private Coroutine pendingAiReply;
        // AI CHAT: ô nhập chữ tự do
        TMP_InputField chatInput;
        UnityEngine.UI.Button sendButton;
        bool AiEnabled => gameObject.scene.name == "Restaurant_District1";
        bool Typing => chatInput && chatInput.isFocused;
```
**Giải thích:**
- `chatInput` và `sendButton` là ô nhập chữ và nút Gửi.
- `AiEnabled`: chỉ bật AI ở scene Quận 1, giống điều kiện `if (gameObject.scene.name == ...)` mà code cũ đã có.
- `Typing`: kiểm tra người chơi có đang gõ chữ trong ô không. Biến này dùng ở Chỗ 4.

### Chỗ 3: Hàm `Awake` (Ctrl+F: `void Awake()`)
**CŨ:**
```csharp
void Awake(){Current=this;Wire();}
```
**MỚI:**
```csharp
void Awake(){Current=this;Wire();EnsureChatInput();}
```
**Vì sao:** giao diện hội thoại được dựng bằng code trong `CreateElements()` từ trước, rồi lưu sẵn vào scene. Thêm ô nhập bằng cách chỉnh scene thì phải dựng lại scene. Thay vào đó, ô nhập **được tạo lúc game chạy** (trong `Awake`), nên không phải đụng tới scene.

### Chỗ 4: Hàm `Update` (Ctrl+F: `GameAction.StaffBoard))){Close`)
**CŨ:**
```csharp
if(GameBindings.Pressed(GameAction.Cancel)||(GameBindings.Pressed(GameAction.StaffBoard))){Close();return;}
```
**MỚI:**
```csharp
if(GameBindings.Pressed(GameAction.Cancel)||(!Typing&&GameBindings.Pressed(GameAction.StaffBoard))){Close();return;}
```
**Vì sao:** phím tắt đóng bảng là **Shift + V**. Nếu không sửa thì người chơi gõ chữ "V" hoa (ví dụ "Vào bếp đi") sẽ **đóng luôn hội thoại**. Thêm `!Typing&&` nghĩa là chỉ xét phím tắt khi người chơi **không** đang gõ chữ.

### Chỗ 5: Bốn câu hỏi có sẵn (Ctrl+F: `Đang hỏi`)
**CŨ** (9 dòng, nằm trong `if (dialogPage == 2)`):
```csharp
            dialogBody.text = "Đang hỏi " + talking.displayName + "…";
            pendingAiReply = StartCoroutine(
                StaffCloudAI.Ask(talking, tasks, optionTexts[n].text, originalReply,
                    reply =>
                    {
                        dialogBody.text = reply;
                        pendingAiReply = null;
                    })
            );
```
**MỚI** (1 dòng):
```csharp
            AskAi(optionTexts[n].text, originalReply);
```
**Vì sao:**
- Hàm `Ask()` ở Bước 3 đã đổi kiểu callback (giờ nhận 2 tham số), nên code cũ sẽ **báo lỗi biên dịch** nếu để nguyên.
- Gõ chữ tự do và bấm câu hỏi có sẵn giờ **dùng chung một hàm `AskAi`**, tránh lặp code.

### Chỗ 6: Thêm 5 hàm mới (Ctrl+F: `RectTransform Rect(`)
Đặt con trỏ ở **đầu dòng** `RectTransform Rect(string name,...`, bấm Enter để tạo dòng trống, rồi dán khối code dưới đây:
```csharp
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
            dialogBody.text = "<color=#8cf>Bạn:</color> " + message + "\n\n<i>" + member.displayName + " đang trả lời…</i>";
            pendingAiReply = StartCoroutine(StaffCloudAI.Ask(member, tasks, message, fallback,
                (reply, action) => OnAiAnswer(member, message, reply, action)));
        }

        void OnAiAnswer(StaffMember member, string message, string reply, StaffCloudAI.StaffAction action)
        {
            pendingAiReply = null;
            if (talking != member) return; // người chơi đã đóng hội thoại
            dialogBody.text = "<color=#8cf>Bạn:</color> " + message + "\n\n<color=#fc8>" + member.displayName + ":</color> " + reply;
            if (StaffAiActions.IsNone(action)) return;
            if (StaffAiActions.ClosesDialog(action)) { StartCoroutine(CloseThenApply(member, action)); return; }
            string error = StaffAiActions.Apply(member, action);
            if (error != null) dialogBody.text += "\n<size=75%><color=#f99>" + error + "</color></size>";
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
```
Giải thích từng hàm:

| Hàm | Làm gì |
|---|---|
| `EnsureChatInput()` | Tạo ô nhập chữ ở dưới khung trả lời, cạnh đó là nút "Gửi". Dùng lại các hàm `Panel`, `Rect`, `Text`, `Button` **có sẵn** trong file. Mẹo: tắt `box` trước rồi mới `AddComponent<TMP_InputField>`, gán xong mọi thứ mới bật lại, để TMP khởi tạo con trỏ nhập chữ cho đúng. |
| `SendChat(text)` | Chạy khi bấm Enter hoặc nút Gửi. Bỏ qua nếu ô trống hoặc AI đang trả lời câu trước. Gọi `AskAi` với câu dự phòng là `talking.Talk(0)`. |
| `AskAi(message, fallback)` | Hiện "Bạn: ..." kèm dòng "Lan đang trả lời…", rồi gọi coroutine `StaffCloudAI.Ask`. |
| `OnAiAnswer(...)` | Chạy khi AI trả lời xong. Hiện câu trả lời. Nếu có lệnh thì: đổi vị trí hoặc giao việc chạy `CloseThenApply`, còn tạm dừng hoặc làm tiếp thì `Apply` ngay. |
| `CloseThenApply(...)` | Coroutine: chờ 1,5 giây cho người chơi đọc, đóng hội thoại, rồi chạy lệnh. Thứ tự giống menu cũ (`Close()` trước, giao việc sau). |

**Những chỗ đáng chú ý:**
- `if (talking != member) return;`: nếu người chơi đã đóng hội thoại trong lúc chờ AI thì bỏ qua câu trả lời.
- `WaitForSecondsRealtime` thay cho `WaitForSeconds`: vẫn chạy đúng kể cả khi game đang bị dừng thời gian (`timeScale = 0`).

## 5B. File `StaffTaskUI.cs` hoàn chỉnh (sau khi sửa đủ 6 chỗ)

Dùng để đối chiếu. Cũng có thể `Ctrl + A`, `Delete`, dán đè.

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
        public static StaffTaskUI Current {get;private set;}
        public static bool IsModal=>Current&&Current.IsVisible;
        public RestaurantTasks tasks;
        public GameObject board,dialog;
        public TMP_Text boardSummary,selectionText,dialogTitle,dialogBody;
        public TMP_Text[] demands,roleBadges,employeeTexts,optionTexts;
        public UnityEngine.UI.Button[] roleButtons,employeeButtons,optionButtons;
        public UnityEngine.UI.Button addButton,closeBoard,pauseButton,clearButton;
        public StaffMember Target {get;private set;}
        public StaffMember selected,talking;
        public bool IsVisible=>board&&board.activeSelf||dialog&&dialog.activeSelf;
        bool oldControl;CursorLockMode oldLock;bool oldCursor;
        Canvas oldHudCanvas;bool oldHudEnabled;
        int dialogPage;float nextRefresh;
        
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
        void Awake(){Current=this;Wire();EnsureChatInput();}
        void OnDestroy(){if(Current==this)Current=null;}
        void Wire()
        {
            if(roleButtons==null)return;
            for(int i=0;i<roleButtons.Length;i++){int n=i;roleButtons[i].onClick.AddListener(()=>AssignRole((StaffRole)(n+1)));}
            for(int i=0;i<employeeButtons.Length;i++){int n=i;employeeButtons[i].onClick.AddListener(()=>{if(n<tasks.staff.Count){selected=tasks.staff[n];Refresh();}});}
            for(int i=0;i<optionButtons.Length;i++){int n=i;optionButtons[i].onClick.AddListener(()=>ChooseOption(n));}
            addButton.onClick.AddListener(()=>{var member=tasks.AddEmployee();if(member)selected=member;Refresh();});closeBoard.onClick.AddListener(Close);
            pauseButton.onClick.AddListener(()=>{if(selected)selected.SetPaused(!selected.manuallyPaused);Refresh();});clearButton.onClick.AddListener(()=>{if(selected)selected.SetRole(StaffRole.None);Refresh();});
        }
        void Update()
        {
            var keys=Keyboard.current;if(keys==null||!tasks.day.ready)return;
            if(IsVisible)
            {if(GameBindings.Pressed(GameAction.Cancel)||(!Typing&&GameBindings.Pressed(GameAction.StaffBoard))){Close();return;}if(Time.unscaledTime>=nextRefresh){Refresh();nextRefresh=Time.unscaledTime+.2f;}return;}
            if(tasks.day.sleeping||tasks.day.computer.IsVisible||tasks.day.placement.IsPlacing)return;
            if(GameBindings.Pressed(GameAction.StaffBoard)){OpenBoard();return;}
            RefreshTarget();
            if(Target&&GameBindings.Pressed(GameAction.ContextAction)){var demo=FindFirstObjectByType<DemolitionTool>();if(!demo||!demo.IsActive)OpenDialogue(Target);}
        }
        public void RefreshTarget()
        {
            Target=null;if(IsVisible||Cursor.lockState!=CursorLockMode.Locked||tasks.day.hud.modes.IsBuildMode)return;
            var camera=tasks.day.hud.interaction.fpsCamera;float best=.85f;
            foreach(var member in tasks.staff.Where(s=>s&&s.gameObject.activeInHierarchy))
            {
                var point=member.transform.position+Vector3.up*1.25f;var delta=point-camera.transform.position;float distance=delta.magnitude;if(distance>2.8f)continue;
                float dot=Vector3.Dot(camera.transform.forward,delta.normalized);if(dot<best)continue;
                if(Physics.Raycast(camera.transform.position,delta.normalized,out var hit,distance-.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                best=dot;Target=member;
            }
        }
        void LateUpdate()
        {if(Target&&!IsVisible&&!tasks.day.computer.IsVisible)tasks.day.hud.promptText.text="[F] Nói chuyện với "+Target.displayName+"\nShift + V · Bảng công việc và phân công";}
        void EnterModal()
        {
            var player=tasks.day.burger.carry.GetComponent<FPSController>();oldControl=player.CanControl;oldLock=Cursor.lockState;oldCursor=Cursor.visible;player.CanControl=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            oldHudCanvas=tasks.day.hud.GetComponentInParent<Canvas>();if(oldHudCanvas&&oldHudCanvas!=GetComponent<Canvas>()){oldHudEnabled=oldHudCanvas.enabled;oldHudCanvas.enabled=false;}
        }
        public void OpenBoard()
        {
            if(IsVisible||tasks.day.sleeping||tasks.day.computer.IsVisible)return;EnterModal();board.SetActive(true);dialog.SetActive(false);selected=selected?selected:tasks.staff.FirstOrDefault();Refresh();
        }
        public void OpenDialogue(StaffMember member)
        {
            if(IsVisible||!member)return;EnterModal();talking=member;member.conversationPause=true;member.worker.motor.paused=true;
            if(member.worker.motor.agent.enabled&&member.worker.motor.agent.isOnNavMesh){member.worker.motor.agent.isStopped=true;member.worker.motor.agent.velocity=Vector3.zero;}
            var face=tasks.day.burger.carry.transform.position-member.transform.position;face.y=0;if(face.sqrMagnitude>.01f)member.transform.rotation=Quaternion.LookRotation(face);
            board.SetActive(false);dialog.SetActive(true);dialogPage=0;dialogBody.text="Bạn muốn giao việc hay trao đổi chuyện gì?";Refresh();
        }
        public void Close()
        {
            //AI 
            StopPendingAiReply();
            if(!IsVisible)return;if(talking){talking.conversationPause=false;talking.worker.motor.paused=talking.IsPaused;}talking=null;board.SetActive(false);dialog.SetActive(false);
            var player=tasks.day.burger.carry.GetComponent<FPSController>();player.CanControl=oldControl;Cursor.lockState=oldLock;Cursor.visible=oldCursor;
            if(oldHudCanvas)oldHudCanvas.enabled=oldHudEnabled;
        }
        public void AssignRole(StaffRole role)
        {if(selected){selected.SetRole(role);Refresh();}}
        public void Refresh()
        {
            if(board.activeSelf)
            {
                boardSummary.text=$"{tasks.staff.Count}/{tasks.maxStaff} nhân viên · {tasks.KitchenWork} phiếu chờ / đang nấu · {tasks.UnrecordedCount} khách chưa nhận order";
                selectionText.text=selected?"Đang chọn "+selected.displayName+" · Bấm vị trí bên trái để phân công":"Chọn nhân viên ở danh sách bên phải";
                for(int i=0;i<4;i++)
                {
                    var demand=tasks.Demand((StaffRole)(i+1));demands[i].text=RestaurantTasks.RoleName((StaffRole)(i+1))+$"\nViệc {demand.work} · Đã phân {demand.assigned} · Gợi ý {demand.recommended} người\n"+(i==0?"Một người vẫn làm lần lượt nhiều phiếu.":i==1?"Nhận khách, in phiếu và đặt lên khay.":i==2?"Lau bàn, quét / lau sàn, lau kính.":"Nhận hàng vào kho, tiếp ra tủ / kệ bếp.");
                    roleBadges[i].transform.parent.gameObject.SetActive(demand.Missing>0);roleBadges[i].text="!  +"+demand.Missing;
                }
                for(int i=0;i<employeeButtons.Length;i++)
                {
                    bool visible=i<tasks.staff.Count;employeeButtons[i].gameObject.SetActive(visible);if(!visible)continue;var s=tasks.staff[i];employeeTexts[i].text=(selected==s?"● ":"")+s.displayName+" · "+RestaurantTasks.RoleName(s.role)+"\n"+(s.IsPaused?"Tạm dừng":s.worker.IsBusy?s.worker.Status:s.activity);
                    employeeButtons[i].GetComponent<UnityEngine.UI.Image>().color=selected==s?new Color(.15f,.34f,.4f):new Color(.11f,.16f,.2f);
                }
                addButton.interactable=tasks.staff.Count<tasks.maxStaff;
            }
            if(dialog.activeSelf&&talking)
            {
                dialogTitle.text=talking.displayName+" · "+RestaurantTasks.RoleName(talking.role);
                string[] labels=dialogPage==1?new[]{"Phụ trách bếp","Phụ trách order và in phiếu","Phụ trách dọn dẹp","Phụ trách kho và tiếp hàng","Bỏ phân công hiện tại","Quay lại","Kết thúc"}:dialogPage==2?new[]{"Công việc hiện tại thế nào?","Nguyên liệu có thiếu không?","Quy trình phục vụ ra sao?","Bạn có ổn không?","Quay lại","Kết thúc",""}:new[]{"Giao việc theo vị trí","Làm một burger","Nướng một miếng thịt","Giao burger đã làm xong","Nói chuyện khác",talking.manuallyPaused?"Tiếp tục làm việc":"Tạm dừng làm việc","Kết thúc"};
                for(int i=0;i<optionButtons.Length;i++){optionButtons[i].gameObject.SetActive(!string.IsNullOrEmpty(labels[i]));optionTexts[i].text=labels[i];}
            }
        }
        public void ChooseOption(int n)
        {
            if(!talking)return;
            if(dialogPage==1){if(n<4){var actor=talking;Close();actor.SetRole((StaffRole)(n+1));return;}if(n==4){talking.SetRole(StaffRole.None);dialogBody.text="Đã bỏ phân công. Nhân viên chờ việc mới.";}if(n==5)dialogPage=0;if(n==6)Close();Refresh();return;}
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
            if(n==0){dialogPage=1;dialogBody.text="Chọn vị trí để nhân viên tự xử lý các việc phát sinh.";}
            else if(n>=1&&n<=3){var actor=talking;Close();actor.SetRole(StaffRole.None);actor.worker.Assign(n==1?EmployeeJob.MakeBurger:n==2?EmployeeJob.CookMeat:EmployeeJob.DeliverBurger);return;}
            else if(n==4){dialogPage=2;dialogBody.text="Chọn một chủ đề trao đổi.";}
            else if(n==5){talking.SetPaused(!talking.manuallyPaused);dialogBody.text=talking.manuallyPaused?"Đã tạm dừng. Hãy nhấn tiếp tục khi sẵn sàng.":"Đã tiếp tục công việc.";}
            else Close();Refresh();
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
            dialogBody.text = "<color=#8cf>Bạn:</color> " + message + "\n\n<i>" + member.displayName + " đang trả lời…</i>";
            pendingAiReply = StartCoroutine(StaffCloudAI.Ask(member, tasks, message, fallback,
                (reply, action) => OnAiAnswer(member, message, reply, action)));
        }

        void OnAiAnswer(StaffMember member, string message, string reply, StaffCloudAI.StaffAction action)
        {
            pendingAiReply = null;
            if (talking != member) return; // người chơi đã đóng hội thoại
            dialogBody.text = "<color=#8cf>Bạn:</color> " + message + "\n\n<color=#fc8>" + member.displayName + ":</color> " + reply;
            if (StaffAiActions.IsNone(action)) return;
            if (StaffAiActions.ClosesDialog(action)) { StartCoroutine(CloseThenApply(member, action)); return; }
            string error = StaffAiActions.Apply(member, action);
            if (error != null) dialogBody.text += "\n<size=75%><color=#f99>" + error + "</color></size>";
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

        RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
        TMP_Text Text(string name,Transform parent,Vector2 pos,Vector2 size,string value,int fontSize=20)
        {var t=Rect(name,parent,pos,size).gameObject.AddComponent<TextMeshProUGUI>();t.font=tasks.font;t.fontSize=fontSize;t.color=Color.white;t.text=value;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
        RectTransform Panel(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {var r=Rect(name,parent,pos,size);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;return r;}
        UnityEngine.UI.Button Button(string name,Transform parent,Vector2 pos,Vector2 size,string value,out TMP_Text label)
        {var r=Panel(name,parent,pos,size,new Color(.12f,.25f,.3f));var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();label=Text("Label",r,new Vector2(14,-9),size-new Vector2(28,12),value,19);return button;}
        public void CreateElements()
        {
            var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;var scaler=gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var br=Panel("Restaurant task board",transform,new Vector2(0,0),new Vector2(1600,900),new Color(.025f,.045f,.065f,1));br.anchorMin=new Vector2(0,0);br.anchorMax=new Vector2(1,1);br.offsetMin=br.offsetMax=Vector2.zero;board=br.gameObject;
            Text("Title",br,new Vector2(40,-25),new Vector2(1300,45),"PHÂN CÔNG CÔNG VIỆC CỦA QUÁN",30);
            boardSummary=Text("Summary",br,new Vector2(40,-79),new Vector2(1450,38),"");
            Text("Role hint",br,new Vector2(40,-119),new Vector2(440,48),"Dấu đỏ = số người có thể bổ sung.\nĐây là gợi ý, không bắt buộc đủ người.",17);
            selectionText=Text("Selected employee",br,new Vector2(520,-125),new Vector2(1030,40),"",19);
            demands=new TMP_Text[4];roleBadges=new TMP_Text[4];roleButtons=new UnityEngine.UI.Button[4];
            for(int i=0;i<4;i++)
            {
                roleButtons[i]=Button("Role "+i,br,new Vector2(40,-180-i*145),new Vector2(450,130),"",out demands[i]);demands[i].fontSize=18;demands[i].rectTransform.sizeDelta=new Vector2(420,110);
                var badge=Panel("Uncovered work",roleButtons[i].transform,new Vector2(349,-8),new Vector2(90,29),new Color(.72f,.14f,.16f));roleBadges[i]=Text("Count",badge,new Vector2(8,-2),new Vector2(80,26),"",18);
            }
            employeeTexts=new TMP_Text[8];employeeButtons=new UnityEngine.UI.Button[8];
            for(int i=0;i<8;i++)employeeButtons[i]=Button("Employee "+i,br,new Vector2(520,-180-i*67),new Vector2(1035,59),"",out employeeTexts[i]);
            addButton=Button("Add prototype employee",br,new Vector2(520,-735),new Vector2(315,48),"Thêm nhân viên thử",out _);
            pauseButton=Button("Pause resume",br,new Vector2(850,-735),new Vector2(295,48),"Dừng / tiếp tục",out _);
            clearButton=Button("Clear assignment",br,new Vector2(1160,-735),new Vector2(395,48),"Bỏ phân công người đang chọn",out _);
            Text("Footer hint",br,new Vector2(40,-810),new Vector2(1400,50),"Chọn nhân viên bên phải rồi bấm vị trí bên trái. Shift + V hoặc Esc để đóng.\nMỗi nhân viên nhận một vị trí; có thể xử lý nhiều việc lần lượt.",18);
            closeBoard=Button("Close board",br,new Vector2(1450,-25),new Vector2(105,45),"Đóng",out _);
            var dr=Panel("Employee conversation",transform,Vector2.zero,new Vector2(1600,900),new Color(.025f,.045f,.065f,1));dr.anchorMin=new Vector2(0,0);dr.anchorMax=new Vector2(1,1);dr.offsetMin=dr.offsetMax=Vector2.zero;dialog=dr.gameObject;
            dialogTitle=Text("Talk title",dr,new Vector2(120,-80),new Vector2(1300,70),"",34);
            dialogBody=Text("Conversation response",dr,new Vector2(120,-180),new Vector2(530,500),"",24);
            optionTexts=new TMP_Text[7];optionButtons=new UnityEngine.UI.Button[7];for(int i=0;i<7;i++)optionButtons[i]=Button("Conversation option "+i,dr,new Vector2(740,-175-i*76),new Vector2(730,60),"",out optionTexts[i]);
            Text("Talk hint",dr,new Vector2(120,-810),new Vector2(1300,40),"Hội thoại theo lựa chọn · Esc để kết thúc · Shift + V mở bảng khi đã đóng hội thoại",18);
            board.SetActive(false);dialog.SetActive(false);
        }
    }
}
```

---
---

# BƯỚC 6: Chạy thử

1. Cửa sổ backend ở Bước 2 phải đang chạy.
2. Quay lại Unity, chờ biên dịch xong. Cửa sổ **Console** không có dòng đỏ là được.
3. Mở `Assets > _Game > Scenes > Restaurant_District1`, bấm **Play**.
4. Lại gần nhân viên, bấm **F**, rồi gõ vào ô "Nói gì đó với nhân viên…":

| Gõ | Kết quả đúng |
|---|---|
| Quán đang sao rồi em? | Chỉ trả lời, có nhắc số phiếu và số khách |
| Em qua bếp giúp anh | Trả lời, 1,5 giây sau đóng hội thoại, nhãn trên đầu đổi thành **Bếp** |
| Nướng cho anh 1 miếng thịt | Nhân viên đi nướng |
| Em nghỉ tay chút đi | Tạm dừng (hội thoại vẫn mở) |
| Làm tiếp đi em | Làm tiếp |
| Hát cho anh nghe | Từ chối lịch sự, không làm gì |
| (Tắt cửa sổ uvicorn rồi hỏi) | Hiện câu có sẵn, kèm dòng đỏ "(AI chưa trả lời được…)" |

## Gặp lỗi

| Triệu chứng | Cách xử lý |
|---|---|
| Console đỏ khi biên dịch | Đọc tên file và số dòng trong lỗi. Thường do dán thiếu hoặc thừa dấu `}`. So lại với file hoàn chỉnh |
| `Cannot connect to destination host` | Chưa chạy backend, hoặc sai port 8011 |
| uvicorn báo `HTTP 404` | Sai tên model. Thêm `AI_MODEL=gemini-3.5-flash-lite` vào `.env` |
| uvicorn báo `HTTP 503` / Unity báo `AI trả về HTTP 503` | Google đang quá tải model đó. Xem mục **Sửa lỗi 1** ở cuối file |
| HTTP 429 | Hết lượt miễn phí. Đợi một lúc, hoặc tạm đặt `UseTestEndpoint = true` |
| HTTP 422 | Tên field C# và Python không khớp |
| Lỗi 502 "JSON hỏng" | Thêm `AI_MAX_TOKENS=2048` vào `.env` |
| Không thấy ô nhập | Ô này chỉ có ở scene `Restaurant_District1` |

Gửi Claude dòng đỏ trong Console hoặc log trong cửa sổ uvicorn để được sửa giúp.

## (Tuỳ chọn) Đổi sang Ollama / LM Studio: chỉ sửa `.env`

Thêm các dòng sau vào `GỐC\Backend\FastFoodAI\.env` (giữ nguyên dòng `GEMINI_API_KEY`).

**Ollama** (chạy `ollama pull qwen2.5:7b` trước):
```env
AI_BASE_URL=http://localhost:11434/v1
AI_MODEL=qwen2.5:7b
AI_API_KEY=ollama
AI_REASONING=
```
**LM Studio:**
```env
AI_BASE_URL=http://localhost:1234/v1
AI_MODEL=tên-model-trong-LM-Studio
AI_API_KEY=lmstudio
AI_REASONING=
AI_FORCE_JSON=0
```
Đổi xong thì tắt uvicorn (`Ctrl + C`) rồi chạy lại. Mở `/health` để kiểm tra đang dùng model nào.

---

# SỬA LỖI 1: Gemini báo 503 (quá tải), Lan trả lời "AI chưa trả lời được"

**Triệu chứng:** Lan trả lời bằng câu có sẵn, kèm dòng đỏ *(AI chưa trả lời được, dùng câu có sẵn)*. Unity Console có dòng:
```
[Staff AI] HTTP 502 ... {"detail":"AI trả về HTTP 503."}
```

**Nguyên nhân:** code không sai. Unity gửi tới backend được, backend gọi Google được, nhưng Google trả **503**, tức là model `gemini-3.5-flash` đang quá tải. Gọi thử thêm thì còn bị **429**, tức là tài khoản miễn phí hết lượt. Trong khi đó, `gemini-3.5-flash-lite` vẫn trả lời bình thường.

**Cách sửa:** chỉ sửa `server.py`, Unity không cần đổi gì.
1. Cho phép ghi **nhiều model**. Model đầu lỗi 503 hoặc 429 thì tự thử model sau.
2. Dùng `flash-lite` trước: nhanh hơn và ít bị quá tải hơn.
3. Tắt chế độ tự thử lại của thư viện `openai`. Mặc định nó thử lại 2 lần với cùng model, nên mất khoảng 14 giây mới báo lỗi, gần chạm mốc 25 giây mà Unity chịu chờ.

### Thay đổi 1: Danh sách model (Ctrl+F: `AI_MODEL = os.getenv`)

**CŨ**
```python
AI_MODEL = os.getenv("AI_MODEL", "gemini-3.5-flash")
```
**MỚI**
```python
# Có thể ghi nhiều model, cách nhau dấu phẩy: model đầu bị quá tải (503) / hết lượt (429) -> thử model sau
AI_MODELS = [m.strip() for m in os.getenv("AI_MODEL", "gemini-3.5-flash-lite,gemini-3.5-flash").split(",") if m.strip()]
AI_MODEL = AI_MODELS[0]
```
**Vì sao:** `"a,b".split(",")` cho ra danh sách `["a", "b"]`. Biến `AI_MODEL` vẫn giữ lại, bằng model đầu tiên, để `/health` và dòng `print` dùng như cũ. Trong `.env` cũng có thể ghi `AI_MODEL=gemini-3.5-flash-lite,gemini-3.5-flash`.

### Thay đổi 2: Client không tự thử lại (Ctrl+F: `client = AsyncOpenAI`)

**CŨ**
```python
client = AsyncOpenAI(base_url=AI_BASE_URL, api_key=AI_API_KEY, timeout=20)
app = FastAPI(title="FastFood AI")
print(f"[AI] {AI_MODEL} @ {AI_BASE_URL}", flush=True)
```
**MỚI**
```python
# max_retries=0: tự thử lại thì chậm (SDK mặc định thử lại 2 lần) -> để vòng lặp bên dưới đổi model luôn
client = AsyncOpenAI(base_url=AI_BASE_URL, api_key=AI_API_KEY, timeout=15, max_retries=0)
app = FastAPI(title="FastFood AI")
print(f"[AI] {', '.join(AI_MODELS)} @ {AI_BASE_URL}", flush=True)
RETRY_STATUS = {429, 500, 502, 503, 504}  # lỗi phía nhà cung cấp -> đáng thử model khác
```
**Vì sao:** khi một model đang quá tải, gọi lại chính model đó thường vẫn lỗi. Chuyển ngay sang model khác thì nhanh hơn. `RETRY_STATUS` là các mã lỗi do phía Google; lỗi kiểu sai API key (401) thì đổi model cũng không có tác dụng.

### Thay đổi 3: Bỏ `model=` khỏi `kwargs` (trong hàm `chat`)

**CŨ**
```python
    kwargs = dict(
        model=AI_MODEL,
        messages=[
```
**MỚI**
```python
    kwargs = dict(
        messages=[
```
**Vì sao:** từ giờ model được truyền riêng ở từng lần thử, trong vòng lặp bên dưới.

### Thay đổi 4: Vòng lặp thử từng model (Ctrl+F: `response = await client`)

**CŨ**
```python
    try:
        response = await client.chat.completions.create(**kwargs)
    except RateLimitError:
        raise HTTPException(429, "AI đang bị giới hạn lượt gọi, thử lại sau ít giây.")
    except APIStatusError as error:
        print(f"[AI] HTTP {error.status_code}: {error.message}", flush=True)
        raise HTTPException(502, f"AI trả về HTTP {error.status_code}.")
    except APIConnectionError as error:
        print(f"[AI] Không kết nối được: {error}", flush=True)
        raise HTTPException(503, "Backend chưa kết nối được tới AI.")

    raw = response.choices[0].message.content or ""
    print(f"[AI] {data.employee} <- {data.message!r}\n[AI] -> {raw}", flush=True)
```
**MỚI**
```python
    response, last_error = None, None
    for model in AI_MODELS:  # thử lần lượt từng model cho tới khi có 1 cái trả lời
        try:
            response = await client.chat.completions.create(model=model, **kwargs)
            break
        except APIStatusError as error:  # RateLimitError (429) cũng là APIStatusError
            print(f"[AI] {model}: HTTP {error.status_code}", flush=True)
            last_error = error
            if error.status_code not in RETRY_STATUS:
                break  # lỗi khác (sai key, sai tên model...) -> đổi model cũng vô ích
        except APIConnectionError as error:  # gồm cả hết thời gian chờ (timeout)
            print(f"[AI] {model}: không kết nối được ({error})", flush=True)
            last_error = error

    if response is None:
        if isinstance(last_error, RateLimitError):
            raise HTTPException(429, "AI đang bị giới hạn lượt gọi, thử lại sau ít giây.")
        if isinstance(last_error, APIStatusError):
            raise HTTPException(502, f"AI trả về HTTP {last_error.status_code}.")
        raise HTTPException(503, "Backend chưa kết nối được tới AI.")

    raw = response.choices[0].message.content or ""
    print(f"[AI] {response.model} | {data.employee} <- {data.message!r}\n[AI] -> {raw}", flush=True)
```
**Vì sao:**
- `break` ở nhánh thành công: có câu trả lời rồi thì thoát vòng lặp, không gọi thêm.
- `RateLimitError` là một loại con của `APIStatusError`, nên chỉ cần một `except` cho cả hai. Sau đó dùng `isinstance` để vẫn báo đúng mã 429 về Unity.
- Nếu thử hết các model mà vẫn lỗi (`response is None`), backend báo lỗi như trước, và Unity dùng câu có sẵn.
- Dòng `print` in thêm `response.model`, để nhìn cửa sổ uvicorn là biết lần đó model nào đã trả lời.

### Thay đổi 5: `/health` in cả danh sách
```python
    return {"status": "ok", "model": AI_MODEL, "models": AI_MODELS, "base_url": AI_BASE_URL}
```

**Kết quả test sau khi sửa** (gọi thẳng `/chat`):

| Câu | AI trả về | Thời gian |
|---|---|---|
| Quán đang sao rồi em? | "Dạ quán mình đang có 2 phiếu bếp và 3 khách chờ…", không có lệnh | ~1 s |
| em qua đứng quầy order đi | `set_role` → `Order` | ~1,5 s |
| nướng thịt đi em | `assign_job` → `CookMeat` | ~0,8 s |

Nếu chạy uvicorn có `--reload` thì server tự nạp lại sau khi lưu file. Nếu không, `Ctrl + C` rồi chạy lại.
