# Khu phố Quận 1

Scene: `Assets/_Game/Scenes/Restaurant_District1.unity` (bản sao của `Restaurant_Stage4`, nên Stage4 giữ nguyên).
Công cụ dựng: menu **Fast Food Prototype > Build District 1 (Quận 1)**. Chạy lại được; mỗi lần chạy sẽ xoá bản cũ và dựng lại.

## Bố cục (hướng bắc ở trên)

Scene này có **lưới đường riêng** (component `TownLayout` trên nhóm `DISTRICT 1 / Quận 1`). Hàng giữa sâu 70 m và **không có đường cắt ngang**, nên Bitexco, Nhà thờ, công viên và Dinh liền thành một khu lớn. Toàn bộ cảnh Stage4 quanh bản đồ (block nhà kiểu Mỹ, hàng cây biên, nhà cao tầng nền) đã bị xóa; đường được dựng lại theo lưới mới. Quán, lối xe giao hàng, xe tải, cảnh sát, ô tô và người đi bộ vẫn chạy như cũ; scene Stage4 vẫn dùng lưới mặc định.

| Hàng | Tây | Giữa | Đông |
|---|---|---|---|
| Bắc | **Chợ Bến Thành** (tự dựng bằng khối trong Blender: `D:\DuAnUnity\DoVat\dung_cho_ben_thanh.py`, file `cho_ben_thanh_tu_dung.blend`), quay về phía công viên, sân lát gạch trước chợ | **Cửa hàng của bạn** | Hàng rong → **Casino** → **sân tennis** |
| Giữa (một khu liền) | **Bitexco** (bắc) và **Nhà thờ Đức Bà** (nam), quay về công viên | **Công viên lớn ~58 × 70 m** | **Dinh Độc Lập** quay về công viên, hàng rào có cổng |
| Nam | Dãy cửa hàng quần áo - đồ ăn | Dãy cửa hàng quần áo - đồ ăn | **Chung cư** 10 tầng |

**Công viên:** đường dạo lát gạch rộng 6 m chia công viên thành **nửa bắc và nửa nam**, đại lộ dọc rộng 3,5 m cắt ngang. Ở chính giữa là **quảng trường 22 × 22 m với đài phun nước 2 tầng**, 8 bồn hoa và ghế bao quanh. Mỗi nửa có các bãi cỏ trồng cây theo hàng, bồn hoa, ghế dọc đường dạo và đại lộ, đèn công viên dọc đường dạo.

**Lề đường:** dải lề xám của các tấm đường được phủ gạch terrazzo vàng (model Meshy tô màu trong Blender, chụp từ trên xuống thành texture `Assets/_Game/District1/Textures/gach-le-duong.png`, mỗi viên 0,5 m). Muốn đổi màu gạch: sửa và chạy lại `D:\DuAnUnity\DoVat	o_mau_gach_le_duong.py`, rồi dựng lại scene.

**Đèn đường:** dọc hai bên mọi con đường và dọc đường dạo trong công viên (luân phiên các mẫu trong gói Low-Poly Street Lights). Từ 18:00 đến 6:00 theo đồng hồ của quán, đèn bật sáng và bóng đèn phát sáng vàng (`Management/StreetLightNight.cs`).

**Ghế ngồi:** dự án chưa có model ghế công viên, nên ghế đang dựng tạm (mặt và tựa gỗ, chân đá). Bỏ một model ghế vào `Assets/_Game/District1/Models/bench/` rồi dựng lại, builder sẽ tự thay.

**Xe máy chạy quanh phố:** 10 xe có người lái (một số chở thêm người), chạy theo các vòng quanh khu (chỉ những vòng có đủ đường), đi làn bên phải (`Management/TownMotorbikes.cs`). Các vòng chạy theo chiều kim đồng hồ, nên trên đường vành ngoài xe máy đi làn trong, tránh làn của ô tô.

**Bầu trời:** skybox nắng xanh, 26 đám mây low-poly trôi chậm, tối dần khi trời tối (`Management/CloudDrift.cs`). Scene này bắt đầu ngày lúc 9:00.

## Model Sketchfab

Mỗi model nằm trong thư mục riêng `Assets/_Game/District1/Models/<key>/` (.glb/.gltf/.fbx/.obj/.prefab). Thiếu model nào thì builder dùng khối tạm có tên `(tạm - chờ model <key>)`. Thêm model vào rồi chạy lại menu.

Cách tải tự động: xem đầu file `Tools/District1/download_sketchfab_models.py` (cần API token Sketchfab của bạn và package glTFast). Cũng có thể tải tay từ trang Sketchfab (chọn glTF hoặc FBX) rồi giải nén vào đúng thư mục `<key>`.

| key | Model | Kích thước đặt |
|---|---|---|
| bitexco | Bitexco Financial Tower | cao 55 m |
| nha-tho | Notre-Dame Cathedral Basilica of Saigon | dài 22 m (chung khu với Bitexco) |
| dinh-doc-lap | Dinh Doc Lap Independence Palace | dài 32 m (ẩn phông trời, bồn hoa vòng xoay, đĩa nền) |
| water-tank | Water Tank | cao 1,4 m (chỉ 4 cái dùng model, vì model ~220k mặt) |
| electric-pole | Vietnam Electric Pole (thực ra là tủ điện RMU) | cao 2,2 m, mỗi khu phố 1 tủ; cột điện dựng tạm bằng khối |
| street-light | Various Low-Poly Street Lights | cao 6 m, lần lượt dùng các mẫu đèn trong gói; quanh công viên, quảng trường và dọc mặt phố phía quán |
| house-2 … house-5 | Low Poly (2 Floors) Vietnamese (Urban) House [Game Ready] | giữ kích thước gốc (rộng ~4,5 m, cao 7,6–11 m) |
| plastic-chairs | Dirty Plastic Chairs & Tables | cao 0,95 m |
| drink-cart | Street soft drink Vietnam | 1,8 m |
| banh-mi-cart | BanhMi Cart | 1,8 m |
| meat-stall | Vietnamese Meat Market stall | 3 m |
| vietnamese-bed | Vietnamese bed | 1,9 m |
| chalkboard-sign | Chalkboard_sign_V1 | cao 1,1 m (lấy 1 bảng trong gói 4) |
| bench | Bench Wooden 01 | dài 1,3 m; ghế công viên (thay ghế dựng tạm) |
| vario | Vario PSX Style | dài 1,9 m; thay xe máy dựng bằng khối, cả xe đậu lẫn 10 xe có người lái, bánh xe quay |
| vinfast-vf3 | Vinfast VF3 (bản 9k mặt) | dài 3,1 m; 1 chiếc ở hàng rong, 3 chiếc đỗ sau chung cư, và xe lưu thông trên đường vành ngoài |
| paper-cup, phone | Paper Cup, Low Poly Mobile Phone | đặt trên xe nước |

Không dùng:
- **my old motocycle Supra Fit**: giấy phép Editorial, tác giả không cho tải. Xe máy được dựng tạm bằng khối.
- **Electrical Outlet Pack**: ổ điện trong nhà.
- **Tennis Padel Galis Split**: 5,3 triệu mặt, file GLB 147 MB (vượt giới hạn 100 MB của GitHub). Sân tennis được dựng tạm bằng khối.

Model quay sai hướng thì sửa giá trị `yaw` của model đó trong `Slots`, ở đầu `District1Builder.cs`.

## Ghi công (CC BY 4.0)

Các model dưới đây dùng giấy phép Creative Commons Attribution, nên phải ghi tên tác giả khi phát hành:

- "Dirty Plastic Chairs & Tables (For Unity)" của CheeseARG3d
- "STREET SOFT DRINK VIETNAM - xe bán nước Việt Nam" của minchou19
- "Dinh Doc Lap Independence Palace" của danghoanghuy69
- "Water Tank" của Mai.Huy
- "Vietnamese Meat Market stall", "BanhMi Cart", "Vietnamese bed", "Vietnam Electric Pole" của ngdkh
- "Tree low poly lowpoly" của 00amza (cây công viên)
- "Cypress Tree" của smaugthedeceiver (cây bách cạnh quán)
- "Fountain" của yorre.detavernier (đài phun nước giữa công viên)
- "Bench Wooden 01" của randombug
- "Vario PSX Style - Han66st" của Han66st
- "Vinfast VF3" của thanthanhtranvan7
- "Bitexco Financial Tower", "Chung cư Bàu Cát 2 (Bau Cat 2 Apartment)" của Tyler_Dave
- "Vietnamese house" của nguyenhoanglam20100609
- "Low Poly Vietnamese Urban House [Game Ready]" (3 mẫu), "Low Poly 2 Floors Vietnamese House [Game Ready]" của rimichama
- "Notre-Dame Cathedral Basilica of Saigon" của goart
- "Low Poly Mobile Phone" của k_nelms
- "Paper Cup (Unperfect)" của RoboHoloclone12
- "Various Low-Poly Street Lights" của kmb_jr
- "Chalkboard_sign_V1" của clon6767

Nguồn: sketchfab.com. Giấy phép: creativecommons.org/licenses/by/4.0/
