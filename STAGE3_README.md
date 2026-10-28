# Giai đoạn 3 — Máy tính, mua hàng và bố trí quán

Bản mới nhất có khách, thu chi, ngủ/lưu và Vosk ở `Restaurant_Stage4.unity`. Xem [STAGE4_README.md](STAGE4_README.md). Nội dung dưới đây mô tả scene giai đoạn 3.

Mở `Assets/_Game/Scenes/Restaurant_Stage3.unity`, nhấn **Play**. Scene mới giữ khu phố, kho, văn phòng và quy trình burger từ các mốc trước. Các scene cũ vẫn còn để đối chiếu.

## Đóng / mở cửa hàng

Quán bắt đầu ở trạng thái **ĐÓNG**, với **$2.500 tiền thử nghiệm**. Nhấn **O**, dùng biển OPEN/CLOSED bằng E, hoặc bấm nút trạng thái trên PC để đổi trạng thái. Khi quán mở, không thể di dời đồ vật. Hoàn tất hoặc hủy việc di dời trước khi mở quán.

## Máy tính và đặt hàng

Đi qua cửa ở cuối hành lang nhân viên sang văn phòng sau quán. Nhìn bộ máy tính từ asset **Computer devices**, nhấn **E** để truy cập. Chuột được mở khóa trong giao diện.

Danh mục thử nghiệm gồm thịt bò, xà lách, bánh mì, phô mai, cà chua, ketchup, tủ lạnh trống, bàn sơ chế và bếp nướng. Dùng nút **+ / -** để chọn số lượng, kiểm tra tổng tiền rồi bấm **ĐẶT HÀNG**. Tối đa 8 món/chuyến và 3 món mỗi loại. **Esc** hoặc nút THOÁT để rời PC.

Tiền chỉ bị trừ khi đơn hàng hợp lệ, đủ số dư và đủ chỗ nhận hàng. Đơn đang giao không thể được đặt lặp. Nếu thiếu tiền hoặc sân nhận hàng chưa được dọn, giỏ hàng vẫn được giữ lại.

Xe tải chạy tới bằng tuyến đường phía sau, vào vị trí và dỡ hàng. Nguyên liệu xuất hiện trên các đĩa ở bàn nhận hàng bên trái cửa sau; thiết bị xuất hiện ở các vị trí sân nhận hàng. **E** cầm nguyên liệu rồi mang vào kho/tủ phù hợp; **Q** trả món về ô vừa lấy. Thiết bị mới có thể được di dời vào quán bằng F. Cần dọn chỗ nhận hàng của chuyến trước để tiếp tục đặt thêm nếu đã hết chỗ.

## Di dời đồ vật theo lưới

1. Đóng cửa hàng. Đặt món đang cầm xuống và hoàn tất burger đang chế biến. Đóng cánh tủ và lấy món đang chạy trong thiết bị ra trước.
2. Trong góc nhìn thứ nhất, trỏ tâm chuột vào thiết bị/bàn/ghế trong phạm vi 3 m, **giữ F đủ 3 giây**. Nhả sớm sẽ không chọn đồ.
3. Nhìn xuống sàn để chọn vị trí trong phạm vi 7 m; vật xem trước bám lưới **0,5 m**. Có thể dùng WASD để đổi vị trí quan sát.
4. **R / T** xoay 90 độ theo hai chiều; **G** xoay 180 độ. Thiết bị luôn đứng thẳng trên sàn.
5. **Xanh:** có thể bấm **F** lần nữa để đặt. **Đỏ:** vị trí bị từ chối vì chồng đồ, vướng tường/người chơi, ra khỏi vùng cho phép hoặc chặn hành lang.
6. **Esc** hủy. Vật thật vẫn ở chỗ cũ cho đến khi xác nhận thành công.

Tủ lạnh và kệ di chuyển cùng đồ bên trong. Các bàn burger di chuyển cùng trạm và nguyên liệu thuộc bàn, giữ liên kết nướng/lắp burger. Các bộ phận xây dựng, quầy order cố định, cửa, tường và máy tính văn phòng không thuộc danh sách đồ dời được.

Các dải màu vàng khi di dời là lối đi dự phòng: cửa chính, khu order, hành lang nhân viên, kho, văn phòng và cửa nhận hàng. Không thể đặt thiết bị vào các dải này. Hiện chưa có NPC; đây là các tuyến không được phép bị người chơi chặn, để dành cho khách và nhân viên sau này.

## Phạm vi prototype

### Phòng kho kế bên văn phòng

Scene giai đoạn 3 đã có phòng kho trống khoảng **7,5 × 7,5 m**, nối với văn phòng bằng cửa **E**. Phòng dùng module Fast Food Kit, có sàn, tường, trần, mái, đèn và biển KHO. Có thể dời thiết bị vào kho khi quán đóng; lối qua cửa được giữ trống. Trong Hierarchy: `Neighborhood Expansion > STORAGE / Empty stockroom`.

Kiểm tra cửa, di chuyển người chơi và vùng bố trí: `PrototypePreview/StorageRoom_Checks.txt`. Tổng hợp mô hình giọng nói: [VOICE_MODELS_RESEARCH.md](VOICE_MODELS_RESEARCH.md).

Tiền, giỏ hàng, đơn hàng, hàng mua và bố trí có hiệu lực trong phiên Play hiện tại; chưa có lưu game giữa các lần Play. Chưa có doanh thu tự động, khách hàng hoặc hệ thống đặt hàng của khách. Xe tải dùng chuyển động theo tuyến mẫu, chưa có mô phỏng lái xe giao thông. Nguyên liệu mua vào kho mới chưa tự trừ vào nguồn nguyên liệu vô hạn của công thức burger cũ.

## File chính

- Scene: `Assets/_Game/Scenes/Restaurant_Stage3.unity`.
- Danh mục, prefab hàng và vật liệu: `Assets/_Game/Stage3/`.
- Logic: `Assets/_Game/Scripts/Management/`.
- Kiểm thử trong Play: menu **Fast Food Prototype > Run Stage 3 Checks**.
- Báo cáo: `PrototypePreview/Stage3_Checks.txt`.
- Đã chạy trọn vòng mua–thanh toán–xe tới–nhận hàng–đặt thiết bị; kiểm tra đặt đỏ/xanh, ngoài ranh giới, chặn hành lang, quán mở và giỏ thiếu tiền.
- Hồi quy bốn burger: `PrototypePreview/Stage3Burger_Checks.txt`.
- Hồi quy kho/sơ chế và lối đi: `PrototypePreview/Neighborhood_Checks.txt`.
- Kiểm tra không đặt xuyên người chơi: `PrototypePreview/Stage3_ClearanceChecks.txt`.
- Hướng dẫn kho và sơ chế: [NEIGHBORHOOD_README.md](NEIGHBORHOOD_README.md).
