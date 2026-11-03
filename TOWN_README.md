# Khu phố: đường, người đi bộ và xe cộ

Scene chính vẫn là `Assets/_Game/Scenes/Restaurant_Stage4.unity`. Hai công cụ dựng nằm trong menu **Fast Food Prototype** (mở scene Stage4, thoát Play trước khi chạy; chạy lại được, công cụ tự xoá bản cũ):

| Menu | Việc làm |
|---|---|
| **Build Town Street Grid** | Lưới đường 3×3 quanh quán, 8 khu nhà, tường biên vô hình, hàng cây và nhà làm nền chân trời |
| **Build Town Life** | Gắn người đi bộ và xe lưu thông vào scene (nhóm `TOWN / Life`) |

## Chuyển động

- **Xe tải giao hàng:** vào từ góc tây bắc, đi đường tây rồi đường sau tới sân nhận hàng; dỡ hàng xong quay đầu ra đường sau về phía đông bắc. Thời gian các pha giữ như trước (`driveSeconds`, `turnSeconds`, `unloadSeconds`).
- **Xe cảnh sát:** vào từ góc tây nam, rẽ vào đường trước quán rồi đỗ; khi xong rời về góc đông nam.
- **Xe lưu thông:** 4 xe chạy ngược chiều kim đồng hồ trên vòng đường ngoài, đi làn bên phải, giữ khoảng cách với xe phía trước. Dùng mẫu xe cảnh sát (bỏ tài xế, đèn, còi) và đầu kéo xe tải. Chỉ có 2 kiểu xe vì project chưa có xe dân dụng.
- **Người đi đường:** 10 người đi dạo trên vỉa hè, qua đường ở các ngã tư, dùng nhân vật khách và animation đi bộ của gói Survivalist.
- **Khách vào quán:** mỗi lần tới giờ có khách, một người xuất phát từ cách quán 25–60 m, đi bộ theo vỉa hè tới cửa rồi trở thành khách thật (`CustomerActor`) ở đúng cửa quán. Khi tắt `CustomerDirector.town`, khách lại xuất hiện ngay ở cửa như cũ.

## Code

- `Management/TownGrid.cs`: toạ độ tim đường dùng chung cho builder và runtime.
- `Management/RoadPath.cs`: đường đi nhiều đoạn bo góc, có làn xe.
- `Management/TownPedestrians.cs`, `TownTraffic.cs`: người và xe.
- `Management/PoliceResponse.cs`, `TruckDelivery.cs`: tuyến xe cảnh sát và xe tải.
- `Editor/TownStreetBuilder.cs`, `TownLifeBuilder.cs`: hai công cụ dựng.

## Giới hạn hiện tại

- Người đi bộ đi theo mạng lưới điểm trên vỉa hè (không dùng NavMesh); NavMesh khách quanh quán giữ nguyên.
- Người không né xe cảnh sát/xe tải trên đường trước và đường sau; xe lưu thông chỉ chạy ở vòng đường ngoài nên không giao nhau với người đi bộ.
- Người đi bộ dùng một kiểu nhân vật; xe lưu thông chỉ có 2 mẫu.
- Chưa có đèn đường, trạm xe buýt hay biển hiệu riêng: những món này nên làm trong Blender (xem `HUONG_DAN_UNITY.md`).
