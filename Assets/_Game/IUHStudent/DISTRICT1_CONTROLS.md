# Nhân vật chính IUH trong District 1

Mở `Assets/_Game/Scenes/Restaurant_District1.unity` rồi Play.

Nhấn **Enter** để mở bảng điều khiển. Bấm vào ô phím hiện tại, nhấn phím bàn phím mới (có thể giữ Ctrl / Shift / Alt để tạo tổ hợp), rồi bấm **Lưu**. Enter hoặc nút X đóng bảng. Đóng khi chưa lưu sẽ bỏ các thay đổi chưa lưu. Nút Khôi phục mặc định chuẩn bị bộ phím gốc; bấm Lưu để áp dụng. Các phím đã lưu được giữ cho lần chơi sau trên cùng máy. Bảng mở sẽ tạm dừng game và thả con trỏ.

| Điều khiển | Hành động |
|---|---|
| W A S D | Di chuyển |
| Shift + W A S D | Chạy nhanh |
| Ctrl + W A S D | Bò theo hướng chọn; thả phím hướng để dừng |
| Ctrl + Shift + W | Lộn về trước; nhấn lại tổ hợp để lộn lần tiếp theo |
| Di chuột | Xoay camera và hướng nhìn |
| Cuộn chuột | Điều chỉnh khoảng cách camera |
| Chuột trái / E | Tương tác với đồ vật đang ngắm trong tầm với |
| Chuột trái khi đã cầm cuốc | Cuốc; đá tương tác vỡ sau ba lần trúng |
| Ngắm cuốc / đèn pin + Q | Cầm vật lên khi tay trống |
| Chuột trái khi cầm đèn pin | Bật / tắt đèn |
| Chuột phải khi cầm cuốc / đèn pin | Đặt vật xuống |
| Sát thùng + Shift + W + chuột trái | Đẩy thùng; thả tổ hợp để dừng |
| Tới khe hẹp + Alt + W/A/S/D | Lách theo hướng dọc khe; thả phím để dừng |
| Đối diện, đến sát thang + W | Leo thang; thả W để dừng, S để xuống |
| Tab | Chế độ xây dựng sẵn có |
| Esc | Thả con trỏ; nhấp trái để điều khiển lại |

Cuốc và đèn pin đặt trên bệ ngoài phía trước quán, cạnh thang: cuốc (-6.5, 0.95, -1.5), đèn pin (-5.5, 0.95, -1.5). Thùng đẩy ở (-4, 0.65, -1.5), khe hẹp ở (-13, 0.1, -2).
Thang và bục đứng nằm ngoài phía trước quán, tại (-7, 0.1, 0). Đá tương tác cạnh thang.

Các động tác nhặt đồ và mở tủ được gọi khi dùng tương tác bếp tương ứng. Động tác lên cầu thang được chọn khi nhân vật bước lên bậc. Không có bảng chọn để phát động tác độc lập. Động tác đẩy, lách khe và cầm đèn được nối với các vật tương tác trong cảnh. Chỉ vật có thành phần IUHPushable mới đẩy được; khe có IUHNarrowPassage mới cho lách qua. Clip nép tường còn giữ trong controller và chưa có hành vi riêng.

Scene giữ nguyên Player và các hệ thống cửa hàng, thêm IUH_MainCharacter bên dưới Player và camera IUH_ThirdPersonCamera. Scene xem mẫu IUH_Student_Preview được giữ riêng.

Bản sao scene trước khi tích hợp: D:/CongNgheMoi/output/IUHStudent/Backups/Restaurant_District1_before_IUH_player.unity.
