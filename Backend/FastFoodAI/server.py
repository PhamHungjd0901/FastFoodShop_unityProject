from fastapi import FastAPI, HTTPException
from google import genai
from google.genai import errors, types
from pydantic import BaseModel, Field

app = FastAPI(title="FastFood AI")
# Tự động lấy API key từ biến môi trường GEMINI_API_KEY
client = genai.Client()


class StaffQuestion(BaseModel):
    employee: str = Field(min_length=1, max_length=100)
    role: str = Field(min_length=1, max_length=100)
    question: str = Field(min_length=1, max_length=300)
    kitchen_tickets: int = Field(ge=0)
    waiting_customers: int = Field(ge=0)
    game_reply: str = ""


@app.post("/chat")
async def chat(data: StaffQuestion):
    try:
        response = await client.aio.models.generate_content(
            model="gemini-2.5-flash",
            contents=data.model_dump_json(),
            config=types.GenerateContentConfig(
                system_instruction=(
                    "Bạn là nhân viên trong một quán thức ăn nhanh ở Quận 1. "
                    "Người hỏi là quản lý. Hãy xưng 'em' và trả lời bằng tiếng Việt "
                    "trong một hoặc hai câu ngắn. "
                    "employee là tên bạn, role là công việc của bạn. "
                    "kitchen_tickets là số phiếu bếp đang chờ hoặc đang làm. "
                    "waiting_customers là số khách chưa được nhận order. "
                    "game_reply là thông tin nhân viên đã biết từ game. "
                    "Chỉ dùng dữ liệu được cung cấp. Nếu thiếu thông tin, hãy nói rõ."
                ),
                max_output_tokens=180,
                temperature=0.3,
            ),
        )
    except errors.APIError as error:
        print(f"Gemini trả về HTTP {error.code}: {error.message}", flush=True)
        if error.code == 429:
            raise HTTPException(429, "Vượt giới hạn lượt gọi miễn phí của Gemini, thử lại sau ít giây.")
        raise HTTPException(502, f"Gemini trả về HTTP {error.code}.")
    except Exception as error:
        print(f"Lỗi kết nối tới Gemini: {error}", flush=True)
        raise HTTPException(503, "Backend chưa kết nối được tới Gemini.")

    reply = (response.text or "").strip()
    if not reply:
        raise HTTPException(502, "Model trả về câu trả lời trống.")
    return {"reply": reply}


@app.post("/chat/test")
async def test_staff_chat(data: StaffQuestion):
    return {
        "reply": (
            f"Dạ, em là {data.employee}. "
            f"Bếp đang có {data.kitchen_tickets} phiếu "
            f"và còn {data.waiting_customers} khách chờ nhận order."
        )
    }


@app.get("/health")
async def health():
    return {"status": "ok"}