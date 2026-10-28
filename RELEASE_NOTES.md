# Ghi chú phiên bản prototype — 29/10/2026

## Tính năng đã bổ sung

### Mốc 3 — Nhập hàng và bố trí cửa hàng

- Dùng PC trong văn phòng để chọn nguyên liệu hoặc thiết bị, thanh toán và tạo chuyến giao hàng.
- Xe tải chạy theo tuyến giao nhận; hàng tới trong thùng carton, người chơi chuyển thùng vào kho rồi mở lấy sản phẩm.
- Thêm kho trống cạnh văn phòng, kết nối bằng cửa; hàng có thể được đưa vào ô kho hoặc tủ/kệ phù hợp.
- Khi cửa hàng đóng, giữ F để chọn thiết bị đang có, di chuyển theo ô lưới, xoay và chỉ đặt ở vị trí hợp lệ; phát hiện va chạm và giữ lối đi.
- Không có túi vật liệu hoặc chức năng tự xây tường/sàn.

### Mốc 4 — Một ngày kinh doanh

- Chu kỳ ngày/đêm, mở/đóng cửa hàng, khách prototype nhận món và rời quán.
- Quy trình burger dùng nguyên liệu có trong kho; bổ sung khoai chiên, nước uống, phiếu order và phục vụ combo.
- Theo dõi tiền, doanh thu, giá vốn, chi phí ngày và lãi/lỗ.
- Ngủ tại sofa để kết ngày/lưu, hoặc tự kết ngày và lưu lúc 06:00; có tải lại trạng thái kinh doanh.
- Tháo các mảng tường/đồ đã đánh dấu khi cửa hàng đóng, cùng hoàn tác trong phiên.
- Tích hợp Vosk tiếng Việt chạy offline cho một số lệnh; thêm điều kiện mức âm lượng/thời lượng khi nhận câu cầu cứu và phản hồi xe cảnh sát prototype.

### Mốc 5 — Nhân viên và phân công

- Dùng NPC Casual làm nhân viên thử nghiệm; nhân viên đi tới trạm và nhận công việc theo vai trò.
- Hội thoại bằng F khi đứng gần nhân viên; bảng phân công mở bằng Shift + V.
- Các vai trò bếp, order, dọn dẹp và kho; hỗ trợ phân công nhân viên, tạm dừng/tiếp tục và xem nhu cầu nhân lực.
- Luồng order tạo phiếu trên khay; nhân viên bếp lấy phiếu, chuẩn bị món và chuyển tới quầy phục vụ.
- Hỗ trợ một số lệnh giọng nói để giao việc; phản hồi NPC hiện bằng chữ và luật lệnh định sẵn.

## Asset và tài liệu

- Bổ sung asset NPC Casual, Survivalist, SWAT, xe cảnh sát và các gói asset nhà hàng/thành phố/đồ ăn đã import trong project.
- Thêm README cho mốc 3–5, nghiên cứu mô hình giọng nói tiếng Việt, ảnh và ghi chú kiểm tra prototype trong `PrototypePreview/`.
- Scene chính: `Assets/_Game/Scenes/Restaurant_Stage4.unity` (bao gồm luồng nhân viên mốc 5); scene mốc 3 giữ lại để đối chiếu.

## Giới hạn prototype hiện tại

- Chưa có hội thoại LLM, tổng hợp giọng nói, cốt truyện hoàn chỉnh hoặc hệ thống kết thúc game.
- Khách và hành vi NPC vẫn ở mức thử nghiệm; một số thao tác/hoạt ảnh dùng bản tạm.
- Chưa có mô phỏng giao thông hoặc giao hàng vật lý nâng cao; xe chạy theo tuyến dựng sẵn.
- Giá, nhịp khách và một số quy tắc kinh tế là giá trị thử nghiệm.
