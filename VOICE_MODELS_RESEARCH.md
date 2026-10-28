# Mô hình giọng nói cho game quán ăn

Ngày đối chiếu tài liệu: 24/10/2026. Đây là so sánh tài liệu và hướng triển khai, chưa phải kết quả đo trên máy chạy game.

## Công thức ở mốc 4

Chưa cần thêm công thức. Một burger hoàn chỉnh đủ kiểm tra chu trình mua nguyên liệu, nhập kho, trừ nguyên liệu khi chế biến, giao đúng đơn, nhận tiền, tính lãi/lỗ và lưu game. Có thể thêm cheeseburger hoặc khoai chiên sau khi vòng này ổn định.

## Phân biệt ba thành phần

- Nhận diện lời nói (STT): âm thanh người chơi thành văn bản.
- Hiểu ý định và hội thoại: chuyển văn bản thành lệnh nhân viên, ý định thương lượng hoặc yêu cầu cầu cứu; tạo/chọn câu trả lời trong phạm vi game hỗ trợ.
- Tổng hợp giọng nói (TTS): phát câu trả lời của NPC thành tiếng.

Một mô hình STT không tự tạo nhân viên biết làm việc hoặc NPC có khả năng hội thoại. Mỗi yêu cầu vẫn phải đi qua luật gameplay và trạng thái nhiệm vụ.

## Các lựa chọn

### Whisper base hoặc small đa ngôn ngữ qua whisper.unity

- Vai trò: STT chạy tại máy người chơi. Bản đa ngôn ngữ hỗ trợ tiếng Việt; tránh chọn bản đuôi .en.
- Điểm phù hợp game: có package Unity, mẫu ghi âm micro và thư viện native dựng sẵn cho Windows cùng một số nền tảng khác. Có tùy chọn tăng tốc GPU trên nền tảng được hỗ trợ.
- Ưu: offline, không cần tiền API theo mỗi phút; có thể thay kích thước mô hình để cân đối tốc độ/chất lượng; giấy phép MIT của wrapper và Whisper gốc.
- Nhược: model lớn hơn dùng thêm tài nguyên cạnh tranh với game; thời gian phản hồi phụ thuộc CPU/GPU và độ dài câu; tiếng ồn, tên nhân vật và tiếng hét phải kiểm tra thực tế. Wrapper công bố phụ thuộc phiên bản whisper.cpp, không thể mặc định mọi model mới đều tương thích.
- Đề xuất: thử small trước trên PC; dùng base để so sánh nếu cần nhẹ hơn. Bật thu âm khi giữ nút nói, xử lý bất đồng bộ và đo tác động lên FPS.
- Nguồn: https://github.com/Macoron/whisper.unity và https://github.com/openai/whisper

### Vosk với vosk-model-small-vn-0.4

- Vai trò: STT offline; có model tiếng Việt 32 MB theo danh mục chính thức.
- Điểm phù hợp game: Vosk có mẫu tích hợp Unity/C# chính thức.
- Ưu: model tải nhỏ, có nhận dạng liên tục; đáng thử cho câu lệnh ngắn và máy cấu hình thấp; model tiếng Việt nêu giấy phép Apache 2.0.
- Nhược: cần đo lại độ chính xác với hội thoại tự do, giọng địa phương và âm thanh bếp; gói tải nhỏ không đồng nghĩa mức RAM bằng kích thước tệp. Khả năng giới hạn từ vựng tùy model, phải kiểm tra model Việt cụ thể.
- Đề xuất: phương án đối chiếu cho lệnh “lấy thịt”, “dọn bàn”, “gọi công an”; không khẳng định chính xác hơn/kém Whisper nếu chưa thử cùng dữ liệu.
- Nguồn: https://alphacephei.com/vosk/models và https://alphacephei.com/vosk/unity

### PhoWhisper small hoặc base của VinAI

- Vai trò: STT tập trung tiếng Việt; có các kích thước tiny, base, small, medium, large.
- Ưu: fine-tune trên 844 giờ giọng Việt nhiều vùng; có checkpoint sẵn, có thể tự vận hành offline; thích hợp so sánh khi hội thoại tiếng Việt là trọng tâm.
- Nhược: tài liệu chính thức minh họa bằng Python Transformers, không phải SDK Unity cắm là chạy. Muốn dùng whisper.unity cần chuyển định dạng và xác minh tương thích; hoặc vận hành dịch vụ local riêng. Bản lớn cũng cạnh tranh tài nguyên với game.
- Đề xuất: ứng viên thử nghiệm tiếp theo sau khi có đường ghi âm và giao tiếp gameplay hoạt động.
- Nguồn: https://github.com/VinAIResearch/PhoWhisper

### ElevenLabs Scribe v2 Realtime

- Vai trò: STT trực tuyến, nhận dạng luồng âm thanh thời gian thực, có tiếng Việt trong phạm vi ngôn ngữ được công bố.
- Ưu: giảm việc chạy mô hình nặng trên máy người chơi; phù hợp hội thoại có âm thanh gửi lên máy chủ theo luồng.
- Nhược: cần mạng, tài khoản và chi phí dịch vụ; phải xử lý gián đoạn, độ trễ mạng và máy chủ trung gian cho bản phát hành. Độ trễ quảng cáo của mô hình không phải tổng thời gian phản hồi NPC trong game.
- Đề xuất: phù hợp bản demo chấp nhận online; không cần để hoàn thiện mốc 4.
- Nguồn: https://elevenlabs.io/docs/overview/capabilities/speech-to-text và https://elevenlabs.io/realtime-speech-to-text

### Convai

- Đây là nền tảng NPC hội thoại và SDK, không phải một model STT tải về.
- Ưu: hướng trực tiếp tới game, có Unity SDK, hội thoại và hành vi NPC; giúp dựng mẫu NPC trao đổi bằng giọng nói.
- Nhược: phụ thuộc dịch vụ/gói sử dụng; việc NPC thực hiện đúng luật nợ, kinh tế và nhiệm vụ vẫn cần tự tích hợp. Tiếng Việt và giọng phát ra phải thử trên cấu hình tài khoản thực tế; tính năng tùy chỉnh phát âm/từ mới trong tài liệu hiện chỉ hỗ trợ tiếng Anh.
- Đề xuất: thử nếu ưu tiên có NPC trò chuyện nhanh; không dùng câu trả lời tự do của NPC làm quyền quyết định trực tiếp đối với tiền, nhiệm vụ hoặc kết thúc.
- Nguồn: https://docs.convai.com/api-docs/plugins-and-integrations/unity-plugin và https://docs.convai.com/api-docs/convai-playground/character-customization/language-and-speech

## NPC trả lời bằng tiếng Việt

Eleven Flash v2.5 là một lựa chọn TTS riêng: tài liệu chính thức liệt kê tiếng Việt và ứng dụng tương tác/game. Ưu điểm là dịch vụ sinh giọng với phản hồi nhanh; hạn chế là cần mạng và tính phí khi tạo giọng theo thời gian thực, đồng thời các số tiền/ngày tháng nên được chuẩn hóa trước khi đọc. Các con số độ trễ công bố không bao gồm độ trễ mạng và ứng dụng.

Với hội thoại cố định của Tín, Lan, cô Hạnh và Minh, có thể thu âm hoặc tạo sẵn các câu rồi phát trong game; chỉ dùng TTS thời gian thực cho câu trả lời động. Quyền sử dụng âm thanh cần theo gói/điều khoản nguồn giọng đã chọn.

Nguồn: https://elevenlabs.io/docs/overview/models

## Lựa chọn đề xuất cho dự án

1. STT đầu tiên: Whisper small đa ngôn ngữ qua whisper.unity trên PC; đối chiếu base nếu cần nhẹ hơn.
2. Nếu ưu tiên cấu hình thấp: thử Vosk model Việt trên cùng bộ câu lệnh.
3. Nếu ưu tiên chất lượng tiếng Việt: so sánh PhoWhisper với cùng bản ghi âm trước khi quyết định.
4. NPC trả lời: dùng lời thoại định sẵn trước; bổ sung TTS khi đã có cơ chế hội thoại và nhiệm vụ.
5. Cầu cứu: nhận ý định từ các câu như “cứu với”, “có người phá quán”; âm lượng lớn chỉ là tín hiệu hỗ trợ, không đủ để kết luận đang cầu cứu. Nút cầu cứu dự phòng vẫn cần có.

Bộ kiểm tra nên gồm câu lệnh nhân viên, hội thoại, tên nhân vật, tiếng Việt xen từ burger/ketchup, giọng ba miền và âm thanh nền của chính game. Đo tỷ lệ hiểu đúng ý định, thời gian từ nhả nút nói tới hành động và tác động FPS; không chỉ so văn bản chép lại.

## Phòng kho đã thêm

- Scene: Assets/_Game/Scenes/Restaurant_Stage3.unity.
- Hierarchy: Neighborhood Expansion > STORAGE / Empty stockroom.
- Cạnh văn phòng, kích thước ngoài khoảng 7,5 × 7,5 m, cao khoảng 4 m; tái sử dụng module và vật liệu Fast Food Kit có sẵn trong scene.
- Cửa thông với phòng máy tính, nhấn E mở/đóng; có sàn, trần, mái, đèn và biển KHO; bên trong để trống.
- Bổ sung vùng bố trí thiết bị và lối đi bảo vệ qua cửa kho; giữ nguyên khu nhận hàng và tuyến xe hiện có.
- Kiểm tra: PrototypePreview/StorageRoom_Checks.txt. Ảnh: StorageRoom_Exterior.png, StorageRoom_Interior.png, StorageRoom_Overview.png trong PrototypePreview.
- Bản sao scene trước khi thêm kho: PrototypePreview/Backups/Restaurant_Stage3_BeforeStorage.unity.
