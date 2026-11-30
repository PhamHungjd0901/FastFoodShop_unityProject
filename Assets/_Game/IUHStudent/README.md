# Nhân vật sinh viên IUH

## Xem và sử dụng

- Mở `Scenes/IUH_Student_Preview.unity`, nhấn Play và chọn animation bằng bảng bên trái.
- Kéo `Prefabs/IUH_Student_Female.prefab` vào scene để dùng nhân vật ở nơi khác.
- Prefab có sẵn Avatar Humanoid, Animator Controller và áo được gắn vào bộ xương.
- `IUHAnimationPreview.showControls` chỉ bật trong scene xem thử. Có thể gọi `Play(index)` để chọn chuyển động từ script.

## Đồng phục

Áo ngắn tay màu xám, cổ V viền đỏ, mảng vai đỏ và hai sọc trên mỗi vai, dựa trên ảnh tham chiếu được cung cấp. Thân áo ôm theo ngực/eo; vai và tay áo cùng một bề mặt liên tục, không có đệm vai rời. Chữ IUH trên ngực là dấu hiệu nhận diện đơn giản; chưa phải bản thêu logo chi tiết trong ảnh. Phần quần, giày, mũ và phụ kiện dùng lại từ Vexa.

Vật liệu chỉnh màu nằm trong `Materials/IUH_Fabric_Gray.mat` và `Materials/IUH_Shoulder_Red.mat`.

## Chuyển động

Controller có Idle chuyển đổi từ Vexa và 14 clip Humanoid từ `VanillaLoopStudio/FreeSampleAnimationSet`. Chuyển động theo phương ngang được tách khỏi tư thế để xem tại chỗ. Các động tác tương tác chỉ có chuyển động cơ thể; không tạo thêm thang, đèn pin, tủ hoặc công cụ.

Avatar được chuẩn hóa từ A-pose gốc sang T-pose trước khi dựng Humanoid để khuỷu tay không bị xoay vào thân khi nhận animation. Phần da từ vai tới cổ tay là mesh liên tục, dùng vị trí xương gốc trong `Design/VexaRigRest.json`; găng tay và bàn tay vẫn dùng từ mẫu gốc. Menu Validate kiểm tra thêm bốn thời điểm trong mỗi vòng Jog và Run.

## Tái tạo áo

`Design/generate_shirt.py` chạy bộ tạo áo liền trong `generate_fitted_shirt.py`, cần Python, NumPy và SciPy. Dữ liệu `ArmRestTPose.json` giữ phần tay đã sửa trong T-pose. Sau đó dùng menu Unity **Tools > IUH Student > Build Uniform and Animations**. Mesh áo dùng tên theo mã nội dung để tránh thay đổi bố cục bộ đệm của mesh đang được Unity sử dụng.

Các asset nguồn Vexa và Free Sample Animation Set vẫn là các phụ thuộc của prefab. Không cần gắn thêm dịch vụ tạo mô hình hoặc API key.
