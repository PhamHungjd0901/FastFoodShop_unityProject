# Khu phố: đường, người đi bộ và xe cộ

Scene chính vẫn là `Assets/_Game/Scenes/Restaurant_Stage4.unity`. Hai công cụ dựng nằm trong menu **Fast Food Prototype** (mở scene Stage4, thoát Play trước khi chạy; chạy lại được, công cụ tự xoá bản cũ):

| Menu | Việc làm |
|---|---|
| **Build Town Street Grid** | Lưới đường 3×3 quanh quán, 8 khu nhà, tường biên vô hình, hàng cây và nhà làm nền chân trời |
| **Build Town Life** | Gắn người đi bộ và xe lưu thông vào scene (nhóm `TOWN / Life`) |
| **Build Town Street Lamps** | Đặt đèn đường dọc vỉa hè (nhóm `TOWN / Props tự làm / Street lamps`) |

## Xe con

- Làm trong Blender bằng script `ArtSource/Neighborhood/create_cars.py` (file làm việc `SM_Cars.blend`). Chạy lại script là dựng và xuất đè cả 5 model: `SM_Car_Sedan_01`, `SM_Car_Hatchback_01`, `SM_Car_Pickup_01`, `SM_Car_Taxi_01` (dải caro, hộp đèn TAXI trên nóc), `SM_Car_Police_01` (thân đen, cửa trắng chữ POLICE, đèn đỏ xanh trên nóc). Mỗi xe khoảng 1.000–1.600 tam giác.
  ```bash
  "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python ArtSource/Neighborhood/create_cars.py
  ```
- Mỗi model có gốc ở tâm đáy, đầu xe hướng +Z trong Unity, thân `*_Body` và 4 bánh `*_Wheel_FL/FR/RL/RR` (gốc bánh nằm ở trục để quay được). Màu sơn là slot vật liệu riêng `Car_Paint`.
- Menu **Fast Food Prototype → Build Town Cars** tạo 11 prefab trong `Assets/_Game/Prefabs/Cars/` (vật liệu URP ở `Assets/_Game/Town/Materials/Cars/`): sedan đỏ/trắng/xanh dương, hatchback xanh lá/cam/bạc, bán tải xanh đậm/be/đỏ đô, taxi vàng, cảnh sát. Muốn thêm màu: thêm một dòng vào `Variants` trong `TownCarBuilder.cs`. Prefab có Box Collider nên kéo vào scene làm xe đỗ được.
- **Build Town Life** tự gọi Build Town Cars rồi dùng các prefab này làm xe lưu thông. Xe cảnh sát phản ứng cuộc gọi và xe tải giao hàng vẫn dùng model cũ.

## Đèn đường

- Model làm trong Blender: file gốc `ArtSource/Neighborhood/SM_StreetLamp_01.blend`, xuất ra `Assets/_Game/Models/Neighborhood/SM_StreetLamp_01.fbx` (cao 4,1 m, tay đèn 1 m, 232 tam giác, UV vào ô xám và ô vàng nhạt của `PandaMat.png`).
- Prefab `Assets/_Game/Prefabs/SM_StreetLamp_01.prefab`: vật liệu URP `Town Lamp Body` (bảng màu Pandazole) và `Town Lamp Glow` (kính phát sáng), Capsule Collider ở cột, một Point Light ấm nhỏ (tầm 9 m, không đổ bóng) dưới chụp đèn.
- Builder đặt đèn cách mép đường 4,6 m (mép ngoài vỉa hè, người đi bộ đi ở 4 m), cách nhau 12 m, so le hai bên đường; đường biên chỉ đặt ở phía trong. Tay đèn luôn vươn ra lòng đường. Bỏ qua chỗ cách ngã tư dưới 7 m, chỗ vướng nhà/mái hiên, cửa quán và lối xe (xe cảnh sát vào bãi đỗ, sân nhận hàng sau quán).
- Builder chỉ xoá và dựng lại nhóm `Street lamps`; vật tự đặt khác trong `TOWN / Props tự làm` giữ nguyên. Sửa model thì xuất đè FBX từ Blender rồi chạy lại menu.

## Chuyển động

- **Xe tải giao hàng:** vào từ góc tây bắc, đi đường tây rồi đường sau tới sân nhận hàng; dỡ hàng xong quay đầu ra đường sau về phía đông bắc. Thời gian các pha giữ như trước (`driveSeconds`, `turnSeconds`, `unloadSeconds`).
- **Xe cảnh sát:** vào từ góc tây nam, rẽ vào đường trước quán rồi đỗ; khi xong rời về góc đông nam.
- **Xe lưu thông:** 11 xe chạy ngược chiều kim đồng hồ trên vòng đường ngoài, đi làn bên phải, giữ khoảng cách với xe phía trước, bánh xe quay theo tốc độ. Mỗi biến thể màu một chiếc: sedan, hatchback, bán tải (3 màu mỗi loại), taxi và xe cảnh sát tuần tra (xem mục *Xe con*).
- **Người đi đường:** 10 người đi dạo trên vỉa hè, qua đường ở các ngã tư, dùng nhân vật khách và animation đi bộ của gói Survivalist.
- **Khách vào quán:** mỗi lần tới giờ có khách, một người xuất phát từ cách quán 25–60 m, đi bộ theo vỉa hè tới cửa rồi trở thành khách thật (`CustomerActor`) ở đúng cửa quán. Khi tắt `CustomerDirector.town`, khách lại xuất hiện ngay ở cửa như cũ.

## Code

- `Management/TownGrid.cs`: toạ độ tim đường dùng chung cho builder và runtime.
- `Management/RoadPath.cs`: đường đi nhiều đoạn bo góc, có làn xe.
- `Management/TownPedestrians.cs`, `TownTraffic.cs`: người và xe.
- `Management/PoliceResponse.cs`, `TruckDelivery.cs`: tuyến xe cảnh sát và xe tải.
- `Editor/TownStreetBuilder.cs`, `TownLifeBuilder.cs`, `TownLampBuilder.cs`, `TownCarBuilder.cs`: các công cụ dựng.

## Giới hạn hiện tại

- Người đi bộ đi theo mạng lưới điểm trên vỉa hè (không dùng NavMesh); NavMesh khách quanh quán giữ nguyên.
- Người không né xe cảnh sát/xe tải trên đường trước và đường sau; xe lưu thông chỉ chạy ở vòng đường ngoài nên không giao nhau với người đi bộ.
- Người đi bộ dùng một kiểu nhân vật.
- Xe lưu thông chưa né người chơi hay dừng khi bị chắn (chỉ giữ khoảng cách với xe phía trước); chưa lái được xe.
- Đèn đường luôn sáng; bật/tắt theo ngày đêm để dành cho bước chuyển động.
- Chưa có trạm xe buýt hay biển hiệu riêng: những món này nên làm trong Blender (xem `HUONG_DAN_UNITY.md`).
