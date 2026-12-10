# Hướng dẫn: Nhân viên AI (chat tự do + giao việc bằng câu nói)

Thư mục gốc dự án (gọi tắt là **GỐC**): `G:\CongNgheMoi\PROJECT_CK\FastFoodShop_unityProject_latest`

AI chạy **trên máy** bằng Ollama + model `gemma2:9b`: không cần API key, không cần internet, không bị giới hạn lượt gọi.

Có tất cả **4 file**. Mỗi file được trình bày theo 2 phần:
- **Phần A: Những khúc thay đổi.** Đặt code CŨ cạnh code MỚI, kèm giải thích vì sao phải đổi.
- **Phần B: File hoàn chỉnh.** Dán đè cả file cho chắc, hoặc dùng để đối chiếu sau khi tự sửa theo Phần A.

| Bước | Thư mục | File | Mức thay đổi |
|---|---|---|---|
| 0 | (cài phần mềm) | Ollama + `gemma2:9b` | Cài một lần |
| 1 | `GỐC\Backend\FastFoodAI` | `server.py` | Dán đè cả file (AI chạy trên máy bằng Ollama) |
| 2 | `GỐC\Backend\FastFoodAI` | `requirements.txt`, `chay_backend.bat` | Cài thư viện, chạy backend và test |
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
server.py hỏi gemma2:9b (Ollama) và nhận JSON   ← server.py (Bước 1)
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

# BƯỚC 0: Cài Ollama và model `gemma2:9b` (làm một lần)

1. Tải Ollama **bản Windows** ở https://ollama.com/download, cài rồi mở lên (có biểu tượng Ollama ở khay hệ thống, góc phải thanh taskbar).
2. Mở PowerShell, tải model (5,4 GB, chỉ tải một lần):
```powershell
ollama pull gemma2:9b
```
3. Kiểm tra: chạy `ollama list` phải thấy `gemma2:9b`. Mở http://localhost:11434 phải thấy chữ *Ollama is running*.

**Cấu hình máy:** nên có GPU rời **8 GB VRAM trở lên** (`gemma2:9b` chiếm khoảng 6,3 GB). Máy không có GPU rời vẫn chạy được nhưng rất chậm; trả lời quá 20 giây thì game tự dùng câu có sẵn, không bị treo.

> Ollama cài trong WSL (Ubuntu) cũng được: `chay_backend.bat` ở Bước 2 sẽ tự đánh thức WSL.

---
---

# BƯỚC 1: `server.py`

📁 `GỐC\Backend\FastFoodAI\server.py` (mở bằng VS Code). **Dán đè cả file** bằng bản ở mục 1B.

## 1A. File gồm những phần nào

| Phần trong file | Làm gì |
|---|---|
| `1) CẤU HÌNH` | Mặc định gọi Ollama ở `http://localhost:11434/v1`, model `gemma2:9b`. **Không cần file `.env`** |
| `keep_warm()` | Ollama tự bỏ model khỏi GPU sau 5 phút không dùng, nạp lại mất tới ~27 giây (Unity chỉ chờ 25 giây). Nên backend nạp model ngay lúc bật, rồi cứ 4 phút nhắc Ollama giữ model |
| `SYSTEM_PROMPT` | Câu dặn AI đóng vai nhân viên, kèm **QUY TẮC** (nói sẽ làm gì thì `action` phải đúng việc đó) và **11 ví dụ mẫu**. Thiếu ví dụ thì model 9B hay nói "Dạ em làm liền" mà không chọn hành động |
| `status_text()` | Viết số liệu quán thành câu: *"TÌNH HÌNH QUÁN: Bây giờ là NGÀY 3 · 14:20. Hôm nay quán đã bán 7 đơn… doanh thu $84, lãi/lỗ $51.5… Bếp còn 2 phiếu chưa làm. 3 khách đang chờ…"*. Model đọc câu thì không bịa số. Có cả **sổ sách** (số đơn, doanh thu, lãi/lỗ, tiền quán, báo cáo kết ca gần nhất) nên hỏi nhân viên chuyện tiền là trả lời đúng số |
| `parse_reply()` | Cắt lấy phần `{...}` trong câu trả lời. Câu bị cắt giữa chừng thì trả `None` để hỏi lại |
| `clean_action()` | Sửa hành động model trả sai kiểu: ghi vị trí bằng tiếng Việt (`"Bếp"` → `Kitchen`, `"Kho"` → `Stock`), sai hoa thường, hoặc lệnh nghỉ / làm tiếp mà kèm `role` thừa. Sửa không được thì bỏ hành động, chỉ giữ câu nói |
| `3a) guess_action()` | **Lưới an toàn**: model trả `none` mà câu của quản lý rõ ràng là lệnh thì đoán lệnh bằng từ khóa (bảng bên dưới) |
| `3b) NpcChatRequest`, `NPC_PROMPT`, `npc_intro()` | Người đi đường / khách: chỉ nói chuyện, xưng hô theo tên. Trả lời trùng câu cũ thì `/npc` hỏi lại 1 lần (xem `HUONG_DAN_NPC.md`) |
| `ask_model()` | Gọi AI. JSON hỏng thì hỏi lại (mỗi model tối đa 2 lần, tổng không quá 20 giây). Lỗi thì báo rõ: chưa tải model, Ollama chưa bật… |
| `/chat`, `/npc` | Nhân viên / người đi đường |
| `/chat/test`, `/npc/test` | Không gọi AI, dùng khi đặt `StaffCloudAI.UseTestEndpoint = true` để test giao diện |
| `/health` | Xem đang dùng model nào |

**Bảng từ khóa** (dùng trong `guess_action` và `/chat/test`):

| Hành động | Ví dụ câu bắt được |
|---|---|
| Làm tiếp (`resume`) | làm tiếp, tiếp tục, quay lại làm |
| Nghỉ (`pause`) | nghỉ tay, nghỉ chút, nghỉ ngơi, tạm dừng, dừng tay |
| Giao món (`DeliverBurger`) | giao burger, giao món, bưng, ra món |
| Nướng thịt (`CookMeat`) | nướng |
| Làm burger (`MakeBurger`) | làm burger, làm cho anh 2 cái burger, làm bánh |
| Bếp (`Kitchen`) | vào bếp, phụ bếp, đứng bếp, xuống bếp |
| Order (`Order`) | order, thu ngân, đứng quầy, in phiếu |
| Dọn dẹp (`Cleaning`) | dọn, lau, quét, vệ sinh, rửa |
| Nhập hàng (`order_stock`) | mua thêm thịt, nhập hàng, gọi thêm 3 thùng bánh, đặt hàng (phải có tên hàng: "đi mua cà phê" không tính) |
| Kho (`Stock`) | kho, tiếp hàng, nguyên liệu |

Câu có `?` hoặc có "đừng / không / chưa / khỏi / sao / hả" thì **không** đoán: "đừng dọn nữa", "sao chưa dọn" không bị hiểu thành lệnh dọn. Gõ không dấu cũng bắt được ("vao bep di"). Muốn thêm cách nói: thêm chữ vào đúng dòng trong `KEYWORDS` ở `server.py`.

Kết quả test thật (gemma2:9b, RTX 12 GB): 27/27 lệnh đúng, đúng số phiếu bếp, khoảng **1,1 giây** mỗi câu.

## 1B. File `server.py` hoàn chỉnh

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

---

# BƯỚC 2: Chạy và test backend

📁 `GỐC\Backend\FastFoodAI`

**Lần đầu trên máy mới**, cài thư viện. Mở PowerShell trong thư mục này (mẹo: mở thư mục trong File Explorer, gõ `powershell` vào thanh địa chỉ rồi Enter), chạy lần lượt:
```powershell
py -m venv .venv
```
```powershell
.venv\Scripts\pip install -r requirements.txt
```
Cần Python 3.10 trở lên (đang dùng 3.12).

**Mỗi lần chơi:** bấm đúp **`chay_backend.bat`**. File này kiểm tra Ollama (Ollama trong WSL thì đánh thức WSL), rồi bật backend ở cổng 8011. Chờ tới dòng:
```
[AI] gemma2:9b đã nạp sẵn vào GPU -> chat được rồi
```
rồi mới Play Unity (lần đầu sau khi bật máy mất khoảng 30 giây). **Giữ nguyên cửa sổ này** trong lúc chơi; đóng cửa sổ là tắt backend.

Thích gõ lệnh thì thay cho file `.bat`: `.venv\Scripts\uvicorn.exe server:app --port 8011 --reload`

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
    // Sổ sách: số đơn, doanh thu, lãi/lỗ hôm nay + báo cáo kết ca gần nhất
    public string clock, last_report;
    public int sales, missed, revenue, money;
    public float profit;
    public StaffInfo[] staff;
    public ChatTurn[] history;
}

[Serializable] public class OrderLine { public string item; public int qty; } // món + số thùng (order_stock)
[Serializable] public class StaffAction { public string type = "none", role = "None", job = "None"; public OrderLine[] items; }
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
**CŨ:** chỉ có 6 field. **MỚI:** thêm tính cách, việc đang làm, trạng thái quán, tồn kho, số chỗ bẩn, sổ sách (giờ, số đơn, doanh thu, lãi/lỗ, tiền quán, báo cáo kết ca), danh sách nhân viên và lịch sử:
```csharp
dirty_spots = tasks.DirtyCount,
inventory = tasks.day.inventory.Summary,
clock = tasks.day.Clock,
sales = tasks.day.sales,
missed = tasks.day.missed,
revenue = tasks.day.revenue,
profit = tasks.day.Profit,
money = tasks.day.shop.Money,
last_report = tasks.day.lastReport,
staff = tasks.staff.Where(s => s != null).Select(s => new StaffInfo { ... }).ToArray(),
history = history.ToArray(),
```
**Giải thích:** tất cả dữ liệu này **đã có sẵn trong game**: `DirtyCount` ở `RestaurantTasks`, `inventory.Summary` ở `FoodInventory`, sổ sách ở `ShopDay` (cũng là số hiện ở góc màn hình và báo cáo trên PC). Ở đây chỉ việc lấy ra. `Where(...).Select(...).ToArray()` là LINQ, có nghĩa: lọc ra nhân viên còn tồn tại, biến mỗi người thành một `StaffInfo`, rồi gom lại thành mảng.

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
using TMPro;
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
            // Sổ sách: số đơn, doanh thu, lãi/lỗ hôm nay + báo cáo kết ca gần nhất
            public string clock, last_report;
            public int sales, missed, revenue, money;
            public float profit;
            public StaffInfo[] staff;
            public ChatTurn[] history;
        }

        // ===== Dữ liệu nhận về =====
        [Serializable] public class OrderLine { public string item; public int qty; } // món + số thùng (order_stock)
        [Serializable] public class StaffAction { public string type = "none", role = "None", job = "None"; public OrderLine[] items; }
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

        // ===== Hiện lịch sử trong khung chat (dùng chung cho nhân viên và người đi đường) =====
        public static string ChatLine(string who, string text, bool mine) =>
            (mine ? "<color=#8cf>" : "<color=#fc8>") + who + ":</color> " + text;

        public static List<string> ChatLines(List<ChatTurn> turns, string otherName) =>
            turns.Select(t => t.speaker == "manager" || t.speaker == "player"
                ? ChatLine("Bạn", t.text, true) : ChatLine(otherName, t.text, false)).ToList();

        public static List<string> ChatLines(StaffMember member) => ChatLines(HistoryOf(member), member.displayName);

        // Ghép các câu thành đoạn chat. Dài quá khung thì bỏ bớt câu cũ nhất, câu mới nhất luôn hiện.
        public static string FitChat(TMP_Text box, List<string> lines)
        {
            var size = box.rectTransform.rect.size;
            int start = 0;
            string text = string.Join("\n", lines);
            while (start < lines.Count - 1 && box.GetPreferredValues(text, size.x, 0).y > size.y)
            {
                start++;
                text = string.Join("\n", lines.GetRange(start, lines.Count - start));
            }
            return text;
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
                clock = tasks.day.Clock,
                sales = tasks.day.sales,
                missed = tasks.day.missed,
                revenue = tasks.day.revenue,
                profit = tasks.day.Profit,
                money = tasks.day.shop.Money,
                last_report = tasks.day.lastReport,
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
using System.Linq;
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

                case "order_stock":
                    return OrderStock(a.items);

                default:
                    return "Lệnh không hỗ trợ: " + a.type;
            }
        }

        // Nhân viên gọi nhà cung cấp: dùng đúng hàm đặt hàng của PC (TruckDelivery.TryOrder)
        // -> cùng luật: 1-8 thùng mỗi chuyến, tối đa 3 thùng mỗi món, đủ tiền, sân sau còn chỗ.
        static string OrderStock(StaffCloudAI.OrderLine[] items)
        {
            var day = ShopDay.Current;
            if (!day || !day.delivery || !day.delivery.catalogue) return "Chưa gọi được nhà cung cấp.";
            var products = day.delivery.catalogue.products;
            var cart = new int[products.Length];

            int ProductOf(IngredientKind kind)
            {
                for (int i = 0; i < products.Length; i++)
                    if (!products[i].IsEquipment && products[i].ingredient && products[i].ingredient.ingredient == kind) return i;
                return -1;
            }

            if (items != null && items.Length > 0) // quản lý nói rõ món + số thùng
            {
                foreach (var line in items)
                {
                    if (line == null || !System.Enum.TryParse(line.item, out IngredientKind kind) || kind == IngredientKind.None) continue;
                    int index = ProductOf(kind);
                    if (index >= 0) cart[index] = Mathf.Clamp(cart[index] + Mathf.Max(1, line.qty), 0, 3);
                }
            }
            else // không nói món nào -> mua 1 thùng mỗi món sắp hết
            {
                int low = day.tasks ? day.tasks.lowStockPortions : 2;
                for (int i = 0; i < products.Length; i++)
                    if (!products[i].IsEquipment && products[i].ingredient && day.inventory.Count(products[i].ingredient.ingredient) <= low)
                        cart[i] = 1;
                if (cart.Sum() == 0) return "Kho còn đủ hàng, chưa cần nhập thêm.";
            }

            // Mỗi chuyến tối đa 8 thùng: dư thì bớt từ món cuối danh sách
            for (int i = cart.Length - 1; i >= 0 && cart.Sum() > 8; i--)
                cart[i] = Mathf.Max(0, cart[i] - (cart.Sum() - 8));
            if (cart.Sum() == 0) return "Không có món nào trong danh mục để đặt.";

            Debug.Log("[Staff AI] đặt hàng: " + string.Join(", ",
                cart.Select((n, i) => n > 0 ? products[i].title + " x" + n : null).Where(s => s != null)));
            return day.delivery.TryOrder(cart, out string message) ? null : message;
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
```
Giải thích từng hàm:

| Hàm | Làm gì |
|---|---|
| `EnsureChatInput()` | Tạo ô nhập chữ ở dưới khung trả lời, cạnh đó là nút "Gửi". Dùng lại các hàm `Panel`, `Rect`, `Text`, `Button` **có sẵn** trong file. Mẹo: tắt `box` trước rồi mới `AddComponent<TMP_InputField>`, gán xong mọi thứ mới bật lại, để TMP khởi tạo con trỏ nhập chữ cho đúng. |
| `SendChat(text)` | Chạy khi bấm Enter hoặc nút Gửi. Bỏ qua nếu ô trống hoặc AI đang trả lời câu trước. Gọi `AskAi` với câu dự phòng là `talking.Talk(0)`. |
| `AskAi(message, fallback)` | Hiện các câu đã nói trước đó, thêm "Bạn: ..." và dòng "Lan đang trả lời…" ở dưới cùng, rồi gọi coroutine `StaffCloudAI.Ask`. Khung đầy thì `StaffCloudAI.FitChat` bỏ bớt câu cũ nhất. |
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

1. Cửa sổ `chay_backend.bat` ở Bước 2 phải đang chạy và đã hiện dòng *đã nạp sẵn vào GPU*.
2. Quay lại Unity, chờ biên dịch xong. Cửa sổ **Console** không có dòng đỏ là được.
3. Mở `Assets > _Game > Scenes > Restaurant_District1`, bấm **Play**.
4. Chơi 2–3 phút xem game có giật hơn bình thường không (gemma2 đang chiếm khoảng 6,3 GB VRAM). Giật thì xem mục *Tuỳ chọn* bên dưới.
5. Lại gần nhân viên, bấm **F**, rồi gõ vào ô "Nói gì đó với nhân viên…":

| Gõ | Kết quả đúng |
|---|---|
| Quán đang sao rồi em? | Chỉ trả lời, có nhắc số phiếu hoặc số khách |
| Bếp còn mấy phiếu vậy? | Trả đúng số phiếu đang có |
| Hôm nay bán được bao nhiêu đơn rồi em? | Trả đúng số đơn (so với góc màn hình) |
| Hôm nay lời hay lỗ vậy em? | Trả đúng số lãi/lỗ, có dấu $ |
| Hôm qua quán lãi bao nhiêu? | Lấy số trong báo cáo kết ca gần nhất (ngày đầu chưa kết ca thì nói chưa có) |
| Em qua bếp giúp anh | Trả lời, 1,5 giây sau đóng hội thoại, nhãn trên đầu đổi thành **Bếp** |
| Lau dọn quán giùm anh | Nhãn đổi thành **Dọn dẹp** |
| Nướng cho anh 1 miếng thịt | Nhân viên đi nướng |
| Làm cho anh 2 cái burger | Nhân viên đi làm burger |
| Em nghỉ tay chút đi | Tạm dừng (hội thoại vẫn mở) |
| Làm tiếp đi em | Làm tiếp |
| Gọi thêm 2 thùng thịt với 2 thùng bánh đi | Trừ tiền quán, xe tải chạy tới sân sau, hội thoại hiện dòng xanh *Đã thanh toán $…* |
| Hết hàng rồi, đi nhập nguyên liệu đi em | Tự mua 1 thùng mỗi món sắp hết. Xe đang giao đơn trước thì hiện dòng đỏ báo chờ |
| Đi mua cà phê cho anh | Từ chối lịch sự, không làm gì |
| (Tắt cửa sổ backend rồi hỏi) | Hiện câu có sẵn, kèm dòng đỏ "(AI chưa trả lời được…)" |

Cửa sổ backend in từng câu hỏi và câu AI trả lời. Thấy dòng `[AI] từ khóa -> ...` nghĩa là model quên chọn việc và lưới từ khóa đã bắt giúp.

## Gặp lỗi

| Triệu chứng (cửa sổ backend hoặc Unity Console) | Cách xử lý |
|---|---|
| Console đỏ khi biên dịch | Đọc tên file và số dòng trong lỗi. Thường do dán thiếu hoặc thừa dấu `}`. So lại với file hoàn chỉnh |
| `chay_backend.bat` báo `Chua cai thu vien` | Làm phần "Lần đầu trên máy mới" ở Bước 2 |
| `chay_backend.bat` báo `Khong ket noi duoc Ollama` | Mở Ollama (Bước 0). Ollama trong WSL thì mở Ubuntu một lần rồi chạy lại file `.bat` |
| `Cannot connect to destination host` | Chưa chạy backend, hoặc sai port 8011 |
| `Không kết nối được Ollama ... Ollama đã bật chưa?` (HTTP 503) | Như dòng trên: Ollama đang tắt |
| `Ollama chưa có model gemma2:9b. Chạy: ollama pull gemma2:9b` | Chạy đúng lệnh đó (Bước 0) |
| `AI phản hồi quá chậm` (HTTP 504) | Model đang nạp vào GPU. Chờ dòng *đã nạp sẵn* rồi hỏi lại. Máy không có GPU rời thì sẽ hay bị lỗi này |
| `JSON hỏng hoặc bị cắt, hỏi lại` | Bình thường, thỉnh thoảng gặp; backend đã tự hỏi lại. Hai lần liền vẫn hỏng thì Unity dùng câu có sẵn |
| HTTP 422 | Tên field C# và Python không khớp |
| Game giật khi bật backend | GPU đầy. Xem mục *Tuỳ chọn* |
| Không thấy ô nhập | Ô này chỉ có ở scene `Restaurant_District1` |

Chép dòng đỏ trong Console hoặc log trong cửa sổ backend để tìm nguyên nhân và sửa.

## (Tuỳ chọn) Đổi cấu hình bằng file `.env`

Không có `.env` thì backend dùng mặc định. Muốn đổi thì tạo file `GỐC\Backend\FastFoodAI\.env` (file này **không** được đưa lên git), ghi dòng cần đổi:
```env
# Đổi model (phải ollama pull trước). Ghi nhiều model cách dấu phẩy: model đầu lỗi thì dùng model sau
AI_MODEL=gemma2:9b
# Game giật vì GPU đầy -> không giữ model trong GPU (câu đầu tiên sau 5 phút không chat sẽ chậm hoặc lỗi)
AI_KEEP_WARM=0
# Ollama chạy ở máy khác / cổng khác
AI_BASE_URL=http://localhost:11434/v1
```
**LM Studio** thay cho Ollama:
```env
AI_BASE_URL=http://localhost:1234/v1
AI_MODEL=tên-model-trong-LM-Studio
AI_KEEP_WARM=0
AI_FORCE_JSON=0
```
Đổi xong thì đóng cửa sổ backend rồi chạy lại. Mở `http://127.0.0.1:8011/health` để kiểm tra đang dùng model nào.


---
---

# PHỤ LỤC: Nhân viên bếp tự phụ nhau trong một đơn

**Trước đây:** một người Bếp nhận cả phiếu và tự làm hết burger → khoai → nước. Người Bếp thứ hai không còn phiếu thì đứng chờ, dù đơn kia còn khoai/nước chưa ai làm.

**Bây giờ:** người Bếp rảnh (không còn phiếu nào để nhận) sẽ **tự phụ làm nước hoặc khoai** cho phiếu người khác đang nấu, rồi tự bưng ra đúng mâm. Không cần ra lệnh. Trên đầu người phụ hiện câu kiểu *"Em phụ Phong làm nước mâm 1"*.

Chỉ sửa 1 file: `GỐC\Assets\_Game\Scripts\Management\StaffMember.cs` (5 chỗ).

| Chỗ | Ctrl+F | Làm gì |
|---|---|---|
| 1 | `public bool sideSucceeded;` | Thêm 2 biến `makingFor`, `makingKind`: đang làm món gì cho phiếu nào |
| 2 | `ClaimKitchen(this,out currentTicket` | Không nhận được phiếu → gọi `TryHelp()` để đi phụ |
| 3 | `foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})` trong `Kitchen()` | Người giữ phiếu **bỏ qua món đã có người phụ làm**, làm xong phần mình thì chờ người phụ giao xong rồi mới trả phiếu |
| 4 | (ngay dưới `Kitchen()`) | Thêm 3 hàm `OthersMaking`, `TryHelp`, `Help` |
| 5 | `FinishKitchen` và `CancelWork` | Xóa `makingFor` khi xong hoặc bị đổi việc, để không ai chờ mãi |

**Không làm trùng món:** mỗi người ghi `makingFor` = phiếu đang làm và `makingKind` = khoai hoặc nước. Trước khi làm, ai cũng kiểm tra `OthersMaking`: có người đang làm món này cho phiếu này rồi thì bỏ qua. Máy khoai/nước vẫn dùng `owner` như cũ nên 2 người không giành một máy.

**Người phụ làm hỏng** (hết nguyên liệu, kẹt đường…): người giữ phiếu chạy thêm vòng 2 và tự làm nốt món còn thiếu.

**Người phụ chỉ đi khi chắc làm được:** đủ nguyên liệu và máy đang trống. Người phụ ưu tiên **nước**, vì người giữ phiếu làm khoai trước.

### Chỗ 1: thêm biến
```csharp
        public bool sideSucceeded;
        // Đang làm khoai / nước cho phiếu nào (người giữ phiếu hoặc người phụ) -> để 2 người không làm trùng một món
        public OrderTicket makingFor;
        public MealKind makingKind;
```

### Chỗ 2: trong `Update()`
```csharp
            {if(tasks.ClaimKitchen(this,out currentTicket,out currentLane)){BeginJob(Kitchen());return;}if(TryHelp())return;}
```

### Chỗ 3: cuối hàm `Kitchen()` (thay vòng `foreach` cũ)
Cũ:
```csharp
            if(MealService.Current)
            foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})
            {if(!currentTicket||!currentTicket.customer){FinishKitchen(true);yield break;}if(currentTicket.customer.order.Wants(kind)&&!MealService.Current.Has(currentTicket.slot,kind)){yield return MealService.Current.Prepare(this,currentTicket,kind);if(!sideSucceeded){MealService.Current.CancelSide(this);FinishKitchen(false);yield break;}}}
```
Mới:
```csharp
            if(MealService.Current)
            for(int pass=0;pass<2;pass++) // vòng 2: người phụ làm hỏng thì tự làm nốt
            {
                foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})
                {
                    if(!currentTicket||!currentTicket.customer){FinishKitchen(true);yield break;}
                    if(!currentTicket.customer.order.Wants(kind)||MealService.Current.Has(currentTicket.slot,kind)||OthersMaking(currentTicket,kind))continue; // đã có, hoặc đang có người phụ làm
                    makingFor=currentTicket;makingKind=kind;
                    yield return MealService.Current.Prepare(this,currentTicket,kind);
                    makingFor=null;makingKind=MealKind.None;
                    if(!sideSucceeded){MealService.Current.CancelSide(this);FinishKitchen(false);yield break;}
                }
                while(currentTicket&&OthersMaking(currentTicket,MealKind.None)){activity="Chờ người phụ làm xong món";yield return Ready();yield return null;}
            }
```

### Chỗ 4: 3 hàm mới (dán ngay trên `void FinishKitchen(bool success)`)
```csharp
        // ================= PHỤ BẾP: người bếp rảnh làm khoai / nước cho phiếu người khác đang nấu =================
        bool OthersMaking(OrderTicket ticket,MealKind kind)=>tasks.staff.Any(s=>s&&s!=this&&s.makingFor==ticket&&(kind==MealKind.None||s.makingKind==kind));
        bool TryHelp()
        {
            var meals=MealService.Current;if(!meals)return false;
            var stations=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None);
            foreach(var ticket in tasks.tickets.Where(t=>t&&t.state==TicketState.Cooking&&t.owner&&t.owner!=this&&t.customer&&!t.customer.leaving).OrderBy(t=>t.number))
                foreach(var kind in new[]{MealKind.Drink,MealKind.Fries}) // người giữ phiếu làm khoai trước -> người phụ ưu tiên nước
                {
                    if(!ticket.customer.order.Wants(kind)||meals.Has(ticket.slot,kind)||OthersMaking(ticket,kind))continue;
                    if(!meals.HasIngredients(kind)||!stations.Any(s=>s.kind==kind&&!s.owner))continue; // thiếu hàng / máy bận -> khỏi phụ
                    makingFor=ticket;makingKind=kind;BeginJob(Help());return true;
                }
            return false;
        }
        IEnumerator Help()
        {
            var ticket=makingFor;var kind=makingKind;int slot=ticket.slot;string what=kind==MealKind.Fries?"khoai":"nước";
            worker.Say("Em phụ "+(ticket.owner?ticket.owner.displayName:"bếp")+" làm "+what+" mâm "+(slot+1));
            yield return MealService.Current.Prepare(this,ticket,kind);
            bool ok=sideSucceeded;if(!ok)MealService.Current.CancelSide(this);
            makingFor=null;makingKind=MealKind.None;routine=null;retry=Time.time+(ok?1:3);
            activity=ok?"Đã phụ giao "+what+" mâm "+(slot+1)+", chờ việc tiếp":"Chưa phụ được "+what+", sẽ thử lại";
        }
```

### Chỗ 5: xóa dấu khi xong việc
Trong `FinishKitchen` và `CancelWork`, ngay sau dòng `currentTicket=null;currentLane=null;...`, thêm:
```csharp
            makingFor=null;makingKind=MealKind.None;
```

### Chạy thử
1. Xếp **2 người Bếp** và **1 người Order**, mở quán (**O**).
2. Chờ khách gọi combo (*Burger + khoai + nước*). Một người nhận phiếu đi làm burger.
3. Người Bếp còn lại phải tự ra máy nước, nói *"Em phụ … làm nước mâm …"*, rồi bưng nước ra đúng mâm. Người giữ phiếu chỉ làm burger và khoai.
4. Đơn giao đủ 3 món, khách trả tiền. Không có ly nước thứ hai bị làm thừa.

Kết quả lúc test: Phong giữ phiếu #30 (mâm 1) làm burger + khoai, Lan tự phụ làm nước. Khách trả $72, Console không có lỗi.
