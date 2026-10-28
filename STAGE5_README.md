# Mốc 5 Nhân viên và công việc của quán

Scene chính tiếp tục là `Assets/_Game/Scenes/Restaurant_Stage4.unity`. Tên scene được giữ để tương thích bản lưu. Có bản sao trước nâng cấp tại `PrototypePreview/Backups/Restaurant_BeforeStage5.unity`.

## Điều khiển

- Tới gần nhân viên trong khoảng 2,8 m, nhìn vào nhân vật, nhấn **F** để nói chuyện. NPC quay về phía người chơi và tạm dừng riêng trong lúc trao đổi.
- **Shift + V** mở hoặc đóng bảng công việc. **Esc** đóng bảng/hội thoại. Tổ hợp Shift + V không bật thu âm.
- **V** vẫn là giữ để nói rồi thả để nhận diện Vosk. Các lệnh cũ tiếp tục dùng được. Có thêm lệnh phân vị trí như “Lan phụ trách bếp”, “phụ trách order”, “dọn dẹp”, “phụ trách kho”.
- Dời thiết bị vẫn giữ **F 2 giây** khi quán đóng. Khi đang nhìn nhân viên, F ưu tiên hội thoại.

## Hội thoại và bảng phân công

Hội thoại có các nhánh giao vị trí, làm một việc lẻ, trao đổi về tình hình công việc/nguyên liệu/quy trình phục vụ, tạm dừng và tiếp tục. Phản hồi hiện là chữ theo chủ đề được định sẵn, chưa phải hội thoại LLM hoặc giọng nói tổng hợp.

Bảng có danh sách nhân viên và bốn vị trí. Chọn nhân viên bên phải, bấm vị trí bên trái để giao việc. Có thể bỏ phân công, dừng/tiếp tục và thêm nhân viên thử. Ban đầu có Lan, Nam và Hoa dùng asset NPC Casual; bản thử cho tối đa 8 người. Thêm nhân viên thử chưa có cơ chế tuyển dụng hay trừ lương.

Mỗi người nhận một vị trí tại một thời điểm và tự lấy việc tiếp theo thuộc vị trí đó. Một nhân viên bếp có thể nấu nhiều phiếu liên tiếp. Người chơi vẫn có thể tự nấu burger và nhận order bằng E để hỗ trợ.

## Luồng order và bếp

1. O mở quán; khách tới một trong ba mâm và chờ nhận order.
2. Nhân viên Order đi tới quầy nhận món, tới máy in và đặt phiếu lên khay ở bàn chuẩn bị trong bếp. Người chơi có thể nhìn quầy order rồi nhấn E để nhận đơn thay.
3. Mỗi phiếu có số riêng, số mâm, một burger và giá thử nghiệm $42. Phiếu chưa in không được xem là đã nhận order.
4. Nhân viên bếp lấy một phiếu chưa có người nhận, mang phiếu tới khu bếp và dùng một trạm còn trống. Có ba quy trình nấu riêng: bếp burger ban đầu và hai bếp NPC bổ sung trên mặt quầy phía trong.
5. Nhân viên ra tủ/kệ lấy nguyên liệu, nướng hai mặt, lật, ghép burger rồi mang tới đúng mâm. Kho bếp trừ đúng phần thịt, bánh, rau và sốt.
6. Khách nhận món, tiền cộng một lần và phiếu kết thúc. Nếu khách bỏ đi, phiếu bị hủy; món dở được giữ tại trạm để tránh bắt đầu lại và trừ nguyên liệu lần nữa.

Đổi vị trí giữa lúc làm sẽ trả phiếu về khay, nhả trạm và đặt món đang cầm về trạm an toàn. Nhân viên khác có thể nhận làm tiếp. Hiện chỉ có món burger trong luồng order này.

## Dấu đỏ và số nhân viên gợi ý

- Mỗi vị trí hiện **Việc**, **Đã phân** và **Gợi ý**.
- Bếp: số người gợi ý bằng số phiếu đang chờ/đang làm, giới hạn bởi số bếp hoạt động. Một phiếu với ba bếp chỉ gợi ý một người; ba phiếu với ba bếp gợi ý ba người.
- Dấu đỏ **! +N** là số người có thể bổ sung so với số đã phân đang hoạt động. Ba phiếu và một người ở bếp sẽ hiện +2; một người vẫn được làm lần lượt cả ba.
- Order gợi ý tối đa một người tại quầy hiện có. Dọn dẹp và Kho gợi ý tối đa hai người dựa trên số việc thực tế.
- Không có việc thì không báo thiếu người. Dấu đỏ không khóa mở quán và không bắt buộc phải tuyển đủ người.

## Dọn dẹp và kho

Có các công việc lau bàn, quét sàn, lau sàn và lau cửa kính. Khi hoàn tất quét, có thể phát sinh bước lau sàn. Vết bẩn hiện trên map và biến mất khi dọn xong. Lượt khách hoàn tất tạo thêm việc ở bàn/sàn; kính có thể bẩn dần khi quán hoạt động. Dụng cụ và động tác dọn hiện là bản thể hiện tạm.

Phòng kho sau có hai kệ và 12 ô cất hàng. Nhân viên Kho ưu tiên mang hàng từ bàn nhận xe tải vào kho. Khi một nguyên liệu dùng cho burger trong khu bếp còn tối đa hai phần, người kho tìm gói tương ứng trong kho sau và chuyển ra ô tủ/kệ phù hợp còn trống. Thịt/rau vào tủ mát, bánh/sốt vào kệ khô theo loại bảo quản của gói. Không có hàng hoặc không có ô phù hợp thì chưa thể tiếp.

Hàng trong kho sau và hàng ngoài bàn nhận chưa được tính vào kho sẵn sàng nấu. Bếp phải chờ tiếp hàng nếu tủ/kệ bếp hết nguyên liệu. Gói hàng được mang thật giữa các ô, không tạo thêm bản sao. Kho chưa mô phỏng hạn sử dụng hoặc nhiệt độ bảo quản.

## Lưu game và giới hạn

Lưu khi ngủ hoặc 06:00 vẫn dùng đường lưu cũ. Bổ sung lưu danh sách nhân viên, phân vị trí, trạng thái dừng, vết bẩn và món dở ở các bếp NPC. Hàng ở các ô kho dùng chung cơ chế lưu nguyên liệu. Kết ngày dừng việc và hủy lượt khách/phiếu tạm trước khi lưu; ngày mới nhận các đơn mới.

Chưa có tiền lương, năng lực nhân viên, độ mệt, hoạt ảnh hoàn chỉnh, order khoai/nước hoặc các arc cốt truyện. Những mục này không bị coi là đã hoàn thành bởi bảng phân công.

## Nguồn kiểm tra

- `PrototypePreview/Stage5_Checks.txt`: nhật ký Play Mode.
- `PrototypePreview/Stage5_FinalChecks.txt`: tổng hợp kết quả cuối của mỗi kiểm tra, giữ nhật ký các lần chạy ở file trên.
- `D:/CongNgheMoi/tmp/Stage5Checks.cs`: bài kiểm tra điều khiển, phiếu, phục vụ, dọn dẹp, kho và lưu tải.
- Các phép thử dùng `Temp/Stage5Checks/save.json`, tách khỏi tiến độ thật.
- Các file chính: `RestaurantTasks.cs`, `StaffMember.cs`, `StaffTaskUI.cs`, `CookingLane.cs`, `OrderTicket.cs`, `OrderCounterStation.cs`, `CleaningSpot.cs`, `StockArea.cs` và `Editor/Stage5SceneBuilder.cs`.
