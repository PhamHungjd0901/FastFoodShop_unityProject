Learning API:
Để hiểu và làm chủ phần này, bạn chỉ cần học 4 mảnh ghép chính:
Prompt Engineering & Structured Output (JSON): Cách viết SYSTEM_PROMPT ép LLM vừa nói chuyện tự nhiên, vừa trả đúng định dạng JSON (reply + action).
Intent-to-Action Mapping (StaffAiActions.cs): Cách kiểm soát an toàn để chữ do AI trả về chỉ kích hoạt được những hàm cho phép trong game.
REST API cơ bản (FastAPI ở Python + UnityWebRequest ở C#): Cách hai ngôn ngữ khác nhau gửi/nhận JSON qua cổng HTTP.
LLM Local vs Cloud (Ollama / OpenAI SDK): Cách chạy model miễn phí trên GPU máy cá nhân (keep_warm) hoặc trỏ sang API ngoài bằng .env.
###
Thi đưa lên Android / iOS, thực tế có 3 hướng giải quyết:

1. Deploy server.py lên Cloud (Cách phổ biến nhất)
Đúng như bạn hình dung: mỗi lần người chơi chat với NPC, app sẽ gửi request lên server của bạn trên Cloud.

Cách làm: Đưa nguyên thư mục Backend/FastFoodAI/ lên một dịch vụ hosting/VPS (Render, Railway, AWS, Google Cloud...), lấy địa chỉ [https://api-game-cua-ban.com](https://api-game-cua-ban.com) thay cho [http://127.0.0.1:8011](http://127.0.0.1:8011) trong Unity.

Model trên Cloud: Server của bạn sẽ dùng file .env để gọi các model nhanh và chi phí rất thấp (như Gemini Flash, Groq Llama, hoặc GPT-4o-mini).

Tại sao phải qua server của bạn chứ không gọi thẳng từ Unity? Để giấu API Key trên server. Nếu nhét API key vào file APK/IPA, người khác rất dễ dịch ngược app để lấy trộm key của bạn.

Cách chống tốn tiền / spam: Giới hạn số lượt chat AI mỗi ngày/người chơi (rate limit), giữ lịch sử ngắn (MaxHistory = 6), hoặc chỉ bật AI cho nhân vật chính (Nhân viên, Punk).

2. Chạy AI siêu nhỏ ngay trên điện thoại (On-device AI — ít dùng cho game 3D)
Vẫn có thể nhúng các model rất nhỏ (1B–1.5B tham số như Qwen 1.5B hoặc Llama 3.2 1B) trực tiếp vào app thông qua thư viện C++ (llama.cpp / MediaPipe).

Nhược điểm lớn: Dung lượng game tăng thêm 1–2 GB, điện thoại tầm trung dễ bị nóng máy, tụt FPS và tràn RAM vì phải gánh cả đồ họa 3D Unity lẫn mô hình AI cùng lúc. Vì vậy hầu hết game mobile hiện nay đều chọn gọi Cloud.

3. Kết hợp (Hybrid) để tiết kiệm chi phí
Các câu giao tiếp cơ bản hoặc lúc người chơi mất mạng: chạy bằng hệ thống bắt từ khóa (guess_action) + câu thoại dựng sẵn ngay trong game (0 đồng, không cần mạng).

Chỉ những tình huống đặc biệt (thương lượng với Punk, giao việc tự do cho nhân viên) mới gửi lên Cloud API.
###
Cơ Chế FallBackReply:

`fallbackReply` (câu trả lời dự phòng) là câu thoại có sẵn trong game. Nó giúp hội thoại vẫn có câu trả lời khi AI không kết nối được hoặc không trả về nội dung hợp lệ. Cơ chế này được chuẩn bị ở Unity, trong [`Assets/_Game/Scripts/AI/StaffCloudAI.cs`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs); giao diện gọi nó từ [`Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs`](../../Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs).

### 1. Lấy câu thoại dự phòng từ đâu?

Khi người chơi chọn một chủ đề hội thoại:

```csharp
string originalReply = talking.Talk(n);
AskAi(optionTexts[n].text, originalReply);
```

- `talking.Talk(n)` lấy câu trả lời dựng sẵn thứ `n` của nhân viên.
- `optionTexts[n].text` là nội dung chủ đề người chơi chọn.
- `AskAi(...)` nhận chủ đề và câu dựng sẵn. Ở đây câu dựng sẵn tên là `originalReply`, nhưng khi truyền vào `AskAi` thì nó được dùng làm câu dự phòng.

Nếu người chơi tự nhập nội dung, game vẫn chuẩn bị một câu thoại có sẵn:

```csharp
AskAi(text, talking.Talk(0));
```

- `text` là nội dung người chơi vừa nhập.
- `talking.Talk(0)` là câu dự phòng sẽ dùng nếu AI không trả lời được.

### 2. Truyền câu dự phòng vào hàm gọi AI

```csharp
void AskAi(string message, string fallback)
{
    // ...
    pendingAiReply = StartCoroutine(
        StaffCloudAI.Ask(member, tasks, message, fallback,
            (reply, action) => OnAiAnswer(member, message, reply, action)));
}
```

- `message`: nội dung người chơi gửi.
- `fallback`: câu trả lời có sẵn.
- `StartCoroutine(...)`: bắt đầu tiến trình gửi request và chờ phản hồi mà không khóa game.
- `StaffCloudAI.Ask(...)`: hàm thực hiện việc gửi request lên backend.
- `done` là callback nhận kết quả: `reply` là câu trả lời, `action` là hành động AI đề nghị. Callback này chuyển kết quả về `OnAiAnswer(...)` để cập nhật giao diện.

Trong `StaffCloudAI.Ask`, tham số tương ứng được đặt tên rõ hơn:

```csharp
public static IEnumerator Ask(
    StaffMember member,
    RestaurantTasks tasks,
    string message,
    string fallbackReply,
    Action<string, StaffAction> done)
```

`fallbackReply` chính là giá trị `fallback` vừa truyền từ `AskAi`. `IEnumerator` cho phép hàm tạm dừng tại lúc chờ mạng rồi tiếp tục khi request hoàn tất. `Action<string, StaffAction> done` mô tả callback nhận hai giá trị: chuỗi trả lời và một `StaffAction`.

### 3. Gửi câu dự phòng cùng dữ liệu lên backend

Trong object dữ liệu gửi đi có dòng:

```csharp
game_reply = fallbackReply
```

Unity đặt câu dự phòng vào trường JSON tên `game_reply`. Backend khai báo trường nhận dữ liệu này trong `StaffChatRequest` ở [`server.py`](./server.py):

```python
game_reply: str = ""
```

Điểm cần phân biệt: tên `game_reply` là tên trường JSON gửi qua mạng; còn `fallbackReply` là tên biến C# dùng trong Unity. Việc quyết định dùng câu AI hay câu dự phòng được thực hiện ở phía Unity.

### 4. Dùng câu dự phòng khi request thất bại

```csharp
if (request.result != UnityWebRequest.Result.Success)
{
    Debug.LogWarning(
        $"[Staff AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");

    done(
        fallbackReply + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>",
        null);
    yield break;
}
```

- `request.result != ...Success`: kiểm tra request có thất bại không, chẳng hạn backend chưa chạy, mất mạng, timeout hoặc server trả lỗi.
- `Debug.LogWarning(...)`: ghi thông tin lỗi vào Unity Console để tiện kiểm tra.
- `done(...)`: báo giao diện hiển thị `fallbackReply` và dòng thông báo AI chưa trả lời được.
- `null`: không có hành động nào từ AI trong trường hợp request lỗi.
- `yield break`: kết thúc coroutine ngay; không chạy tiếp phần đọc phản hồi.

### 5. Dùng câu dự phòng khi phản hồi không có câu trả lời hợp lệ

```csharp
StaffAnswer answer = null;
try
{
    answer = JsonUtility.FromJson<StaffAnswer>(request.downloadHandler.text);
}
catch (Exception e)
{
    Debug.LogWarning("[Staff AI] JSON lỗi: " + e.Message);
}
```

- Khởi tạo `answer` là `null`.
- `FromJson<StaffAnswer>(...)` thử chuyển JSON backend trả về thành object C#.
- Nếu JSON sai định dạng, `catch` ghi cảnh báo; `answer` vẫn là `null`.

Sau đó chọn nội dung trả lời:

```csharp
string reply = string.IsNullOrWhiteSpace(answer?.reply)
    ? fallbackReply
    : answer.reply;
```

- `answer?.reply`: lấy `reply` nếu `answer` tồn tại; nếu `answer` là `null` thì kết quả cũng là `null`.
- `string.IsNullOrWhiteSpace(...)`: kiểm tra nội dung là `null`, chuỗi rỗng hoặc chỉ có khoảng trắng.
- Nếu không có câu trả lời hợp lệ thì chọn `fallbackReply`.
- Nếu AI có câu trả lời hợp lệ thì chọn `answer.reply`.

Cuối cùng:

```csharp
Remember(history, "manager", message);
Remember(history, "staff", reply);
done(reply, answer?.action);
```

Lưu câu người chơi và câu cuối cùng được chọn (`reply`) vào lịch sử, rồi gọi callback để giao diện hiển thị câu trả lời và xử lý hành động nếu có.

**Tóm tắt luồng:** câu thoại dựng sẵn được truyền vào `fallbackReply` → Unity gửi request tới backend → nếu request lỗi thì dùng câu dự phòng ngay → nếu request thành công thì ưu tiên câu AI, nhưng dùng câu dự phòng nếu JSON lỗi hoặc `reply` rỗng.

### 6. Các file được nối với nhau và tác động của fallback

Luồng gọi thực tế đi theo thứ tự:

```text
StaffMember.Talk(...)
    → StaffTaskUI.ChooseOption(...) / SendChat(...)
    → StaffTaskUI.AskAi(...)
    → StaffCloudAI.Ask(...)
    → Backend server.py: /chat hoặc /chat/test
    → StaffCloudAI gọi callback
    → StaffTaskUI.OnAiAnswer(...)
```

#### A. `StaffMember.cs` — tạo câu trả lời dựng sẵn

[`StaffMember.cs:555-560`](../../Assets/_Game/Scripts/Management/Staff/StaffMember.cs#L555) định nghĩa `Talk(int topic)`. Hàm này trả về câu thoại mẫu theo chủ đề, ví dụ tình trạng công việc, hàng trong kho hoặc quy trình order. Nó không gọi AI và không gửi request; nó chỉ tạo chuỗi để giao diện có thể dùng làm `fallbackReply`.

#### B. `StaffTaskUI.cs` — chọn lúc nào gọi AI và cung cấp fallback

- [`StaffTaskUI.cs:190-200`](../../Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs#L190): khi chọn một chủ đề, UI lấy câu mẫu bằng `talking.Talk(n)`. Ở scene `Restaurant_District1`, nó gọi `AskAi(...)`; scene khác chỉ hiện câu mẫu, không gọi AI. Lý do là chỉ scene được cấu hình chat AI mới cần gửi request.
- [`StaffTaskUI.cs:248-254`](../../Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs#L248): khi người chơi tự nhập, UI truyền tin nhắn đó cùng `talking.Talk(0)` làm câu dự phòng.
- [`StaffTaskUI.cs:257-267`](../../Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs#L257): `AskAi` kiểm tra đang có nhân viên và không có request nào đang chờ, hiện trạng thái “đang trả lời…”, rồi gọi `StaffCloudAI.Ask(...)`. Đây là điểm nối giữa giao diện và lớp giao tiếp backend.

#### C. `StaffCloudAI.cs` — gửi request và quyết định có dùng fallback không

- [`StaffCloudAI.cs:15-18`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs#L15): tạo URL endpoint. Bình thường là `/chat`; khi bật `UseTestEndpoint` thì là `/chat/test`.
- [`StaffCloudAI.cs:102-140`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs#L102): `Ask` nhận `fallbackReply`, gom thông tin game vào payload và đặt câu dự phòng vào `game_reply`.
- [`StaffCloudAI.cs:143-153`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs#L143): chuyển payload thành JSON, gửi POST và chờ backend trả lời.
- [`StaffCloudAI.cs:155-160`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs#L155): nếu request lỗi, dùng `fallbackReply`, thêm thông báo AI lỗi, trả `action = null` và dừng coroutine. Vì không có hành động AI hợp lệ, fallback trong nhánh này chỉ thay câu thoại, không đổi công việc của nhân viên.
- [`StaffCloudAI.cs:163-172`](../../Assets/_Game/Scripts/AI/StaffCloudAI.cs#L163): nếu request thành công, đọc JSON. Câu trả lời rỗng hoặc JSON không đọc được sẽ khiến `reply` dùng fallback; sau đó kết quả được lưu lịch sử và chuyển về UI.

#### D. `server.py` — nhận request, không tự chọn fallback hiện tại

- [`server.py:95-117`](./server.py#L95): `StaffChatRequest` định nghĩa dữ liệu backend nhận, trong đó có `game_reply`.
- [`server.py:501-509`](./server.py#L501): endpoint `/chat` chuyển request vào `ask_model(...)` và trả kết quả AI.
- [`server.py:512-516`](./server.py#L512): endpoint `/chat/test` tạo câu test và hành động để kiểm tra tích hợp Unity.

Trong `server.py` hiện tại, `game_reply` chỉ được khai báo trong model request; không có chỗ đọc `data.game_reply` để làm câu trả lời dự phòng. Vì vậy, dù Unity gửi trường này lên, fallback đang được chọn và hiển thị ở `StaffCloudAI.cs`, không phải do backend chọn.

#### E. Quay lại `StaffTaskUI.cs` — hiện câu trả lời và xử lý action

[`StaffTaskUI.cs:269-294`](../../Assets/_Game/Scripts/Management/Staff/StaffTaskUI.cs#L269) nhận callback trong `OnAiAnswer`, cập nhật nội dung hội thoại, rồi mới kiểm tra và xử lý `action`. Do đó:

- Request lỗi: `StaffCloudAI` trả câu fallback cùng `action = null`; UI hiện câu fallback và không áp dụng lệnh AI.
- JSON lỗi: `answer` vẫn là `null`, nên câu trả lời là fallback và action cũng `null`.
- JSON hợp lệ nhưng `reply` rỗng: câu hiển thị là fallback. Tuy nhiên nếu JSON vẫn có `action`, action đó vẫn được chuyển về UI và có thể được áp dụng. Đây là vì fallback chỉ thay phần **lời thoại**, không tự hủy action.
- Có reply hợp lệ: UI hiện reply AI và có thể áp dụng action nếu action không phải `none`.

**Kết luận về phạm vi tác động:** fallback bảo đảm khung chat có câu trả lời khi AI gặp sự cố. Nó không tự giao việc, đổi vai trò hay đặt hàng; các việc đó thuộc luồng `StaffAction` riêng. Trường `game_reply` hiện được gửi để backend nhận diện được, nhưng chưa được dùng trong logic backend.

### 7. Luồng gọi model và nhận kết quả trong `server.py`

Khi Unity gửi request tới endpoint `/chat`, backend chạy theo luồng:

```text
POST /chat
    → chat(data)
    → ask_model(SYSTEM_PROMPT, data, ...)
    → ghép prompt và dữ liệu request
    → client.chat.completions.create(...)
    → lấy nội dung model trả về
    → parse_reply(raw)
    → trả StaffReply về endpoint
    → endpoint trả JSON cho Unity
```

#### Bước 1: Endpoint nhận request và chuyển cho hàm gọi model

Trong [`server.py:501-509`](./server.py#L501):

```python
@app.post("/chat", response_model=StaffReply)
async def chat(data: StaffChatRequest):
    result = await ask_model(SYSTEM_PROMPT, data, intro=status_text(data))
    # ...
    return result
```

- `@app.post("/chat"...` đăng ký endpoint nhận HTTP POST tại `/chat`.
- `data` chứa JSON Unity gửi lên, được FastAPI kiểm tra theo `StaffChatRequest`.
- `ask_model(...)` là hàm thực hiện việc chuẩn bị nội dung và gọi model.
- `SYSTEM_PROMPT` hướng dẫn vai trò/cách trả lời của AI; `status_text(data)` bổ sung tình hình quán.
- `return result` trả kết quả đã phân tích về cho Unity dưới định dạng `StaffReply`.

#### Bước 2: Chuẩn bị nội dung gửi model

Trong [`server.py:429-440`](./server.py#L429), hàm `ask_model(...)` tạo nội dung đầu vào:

```python
user_text = (intro + "\n" if intro else "") + data.model_dump_json()
kwargs = dict(
    messages=[
        {"role": "system", "content": system_prompt},
        {"role": "user", "content": user_text}
    ],
    temperature=temperature,
    max_tokens=AI_MAX_TOKENS,
)
```

- `intro` là phần tóm tắt tình hình quán.
- `data.model_dump_json()` chuyển dữ liệu request thành JSON để đưa vào tin nhắn user.
- `messages` gửi cả hướng dẫn hệ thống (`system_prompt`) và dữ liệu/cuộc hội thoại (`user_text`).
- `temperature` và `max_tokens` là các tùy chọn điều khiển cách sinh câu trả lời và độ dài kết quả.

#### Bước 3: Gọi model

Lệnh gọi model nằm ở [`server.py:454`](./server.py#L454):

```python
response = await client.chat.completions.create(
    model=model,
    timeout=wait,
    **kwargs
)
```

`client` là client đã cấu hình cho nhà cung cấp AI. `model` là model đang được thử; `kwargs` chứa prompt và các tùy chọn đã chuẩn bị. `await` chờ phản hồi mạng mà không chặn toàn bộ server.

#### Bước 4: Nhận nội dung thô và chuyển thành dữ liệu game hiểu được

Các dòng [`server.py:455-459`](./server.py#L455) lấy và đọc kết quả:

```python
raw = response.choices[0].message.content or ""
result = parse_reply(raw)
if result is not None and result.reply:
    return result
```

- `response.choices[0].message.content` lấy phần nội dung model vừa sinh; `or ""` dùng chuỗi rỗng nếu nội dung bị thiếu.
- `raw` vẫn là nội dung thô từ model, chưa phải kết quả đã được game xác nhận.
- `parse_reply(raw)` chuyển nội dung thô thành cấu trúc `StaffReply` mà backend mong đợi, gồm `reply` và `action`.
- Chỉ khi parse thành công và có câu `reply`, `ask_model` mới trả kết quả đó.
- Nếu JSON sai, bị cắt hoặc không có `reply`, hàm ghi nhận lỗi và thử lại theo cơ chế retry ở các dòng tiếp theo. Nếu hết lượt thử mà vẫn thất bại, backend trả lỗi HTTP; Unity khi đó mới dùng `fallbackReply`.

#### Bước 5: Backend trả kết quả về Unity

Khi `ask_model` trả `result`, endpoint `/chat` có thể bổ sung `action` nếu model chưa chọn action, rồi `return result` ([`server.py:503-509`](./server.py#L503)). FastAPI chuyển object `StaffReply` thành JSON response. Unity nhận JSON đó, đọc `reply` và `action` trong `StaffCloudAI.Ask`.

**Phân biệt hai kiểu dự phòng:** nếu model trả JSON hỏng/trống, `server.py` sẽ thử gọi lại model; nếu backend cuối cùng trả HTTP lỗi hoặc không kết nối được, request ở Unity bị xem là thất bại và Unity mới hiển thị `fallbackReply`. Nếu model trả kết quả hợp lệ nhưng trường `reply` rỗng, Unity cũng có thể tự dùng `fallbackReply` như đã giải thích ở mục trên.

