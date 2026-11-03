# Kinh doanh và giao hàng — cập nhật 27/10/2026

Scene chính: `Assets/_Game/Scenes/Restaurant_Stage4.unity`. Túi B cũ đã gỡ. Chế độ xây nhà mới (Shift + Tab, tự chọn vật liệu, mở mặt bằng) xem tại `STAGE4_README.md` mục **Xây nhà và mở rộng mặt bằng**. TAB vẫn là camera xem tổng quan; giữ F 2 giây vẫn dùng để dời thiết bị có sẵn khi quán đóng.

## Hàng giao trong thùng

- E tại PC trong văn phòng. Dùng `<` / `>` dưới màn hình để chuyển trang danh mục nguyên liệu và thiết bị.
- Mỗi chuyến tối đa 8 món, tối đa 3 mỗi loại. Chỉ thanh toán khi đủ tiền, xe rảnh và sân đủ ô nhận hàng.
- Xe dỡ hàng trong thùng từ asset Cardboard Boxes. E lấy thùng, mang vào **ô kho phía sau** rồi E đặt. Đặt trên bàn ngoài kho không mở được thùng.
- Nguyên liệu mở thùng hiện thành món đã đặt với đúng số phần; tiếp ra tủ / kệ bếp mới dùng nấu. Có thể phân nhân viên vai trò Kho bằng Shift + V.
- Thiết bị mở thùng hiện thành thiết bị thật tại ô thiết bị trong phòng kho; giữ F 2 giây để dời. Nếu các ô này đang đầy, thùng giữ nguyên cho tới khi dọn chỗ và đặt lại.

## Món bán

| Món | Công thức và thao tác | Giá thử |
|---|---|---|
| Burger | Thịt nướng hai mặt → khay → bánh, rau, thịt, sốt → đậy bánh | $42 |
| Khoai chiên | E tại bếp chiên, chờ 6 giây, E lấy; dùng 1 phần khoai | $18 |
| Nước uống | E tại máy nước, chờ 3 giây, E lấy; dùng 1 ly và 1 phần nước nền | $12 |

Khách gọi món lẻ hoặc combo, phiếu in ghi đủ món và tổng giá. Nhân viên bếp đọc phiếu, chế biến rồi giao đúng mâm. Khách nhận **đủ tất cả món** mới thanh toán một lần. Burger + khoai + nước = $72.

Người chơi E tại đúng mâm để đặt món đang cầm. Q trả khoai / nước về một trạm cùng loại còn trống. Thiếu nguyên liệu hoặc nguyên liệu đang bị giữ thì trạm chưa chế biến được. Bếp nướng, máy chiên và máy nước mua thêm có thể được nhân viên sử dụng.

## Qua ngày và lưu

Shift + F tại sofa để ngủ tới 06:00, kết ca và lưu. Nếu không ngủ, tới 06:00 hôm sau vẫn tự kết ca và lưu. PC có báo cáo số đơn, doanh thu, giá vốn thực dùng, chi phí, lãi/lỗ và tiền mua hàng / thiết bị.

Lưu thùng, hàng đã mở, số phần, thiết bị và vị trí / góc xoay, món đang chế biến / đang cầm, chuyến xe đã trả tiền, tiền / ngày / báo cáo và phân công nhân viên. Khách / phiếu là lượt phục vụ tạm, được kết thúc khi sang ngày.

Tiến độ thật: `%USERPROFILE%/AppData/LocalLow/DefaultCompany/DuAnUnity/RestaurantStage4/slot1.json`, có bản `.bak`. Kiểm thử riêng trong `Temp/Stage34Checks/`, không ghi đè tiến độ thật.

Thùng dùng Aegis77 Cardboard Boxes; quán, máy nước, ly, hộp khoai dùng Fast Food Restaurant Kit; nguyên liệu và bếp chiên dùng Pandazole Kitchen Food. Các chức năng NPC Casual, Shift + V, hội thoại F và Vosk giữ lại.
