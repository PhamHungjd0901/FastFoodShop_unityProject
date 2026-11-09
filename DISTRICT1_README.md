# Khu phố Quận 1

Scene: `Assets/_Game/Scenes/Restaurant_District1.unity` (bản sao của `Restaurant_Stage4`, nên Stage4 giữ nguyên).
Công cụ dựng: menu **Fast Food Prototype > Build District 1 (Quận 1)**. Chạy lại được; mỗi lần chạy sẽ xoá bản cũ và dựng lại.

## Bố cục (theo bản phác thảo thứ hai, hướng bắc ở trên)

Quán phải giữ ô giữa lưới (xe tải, khách, NavMesh đều gắn vào đó), nên bản phác thảo được xếp quanh quán:

| Khu (lưới 3×3) | Nội dung |
|---|---|
| A2, tây quán | Bitexco |
| B2, giữa | **Quán** (không thay đổi) |
| C2, đông quán | Từ đường trước quán lên phía bắc: hàng rong (xe bánh mì, xe nước, sạp thịt, phản gỗ, bảng menu, bàn ghế nhựa dưới dù), **Casino** (2 tầng, sảnh vàng, biển "CASINO"), **sân tennis** tự dựng (vạch, lưới, hàng rào, biển "SÂN TENNIS") |
| A1, tây nam | Nhà thờ Đức Bà quay mặt về công viên, có bồn cỏ và tượng |
| B1, trước quán | Công viên cây xanh: lối đi, đài phun nước, ghế đá, đèn đường, xe nước |
| C1, đông nam | Dinh Độc Lập quay mặt về công viên |
| A3, B3, C3 (trống trên bản vẽ) | Bãi cỏ, hàng cây, ghế đá, đèn đường |
| Bên kia đường phía nam | Dãy nhà phố - cửa hàng (nửa tây: nhà low-poly và nhà ống, biển hiệu tiếng Việt, cột điện, xe máy đậu) và chung cư Bàu Cát 2 (nửa đông). Dãy này nằm sau tường vô hình của bản đồ: nhìn thấy từ đường nhưng không đi vào được |
| Ngoài biên | Cụm nhà phố ở gần, chung cư Bàu Cát 2 phía sau |

**Xe máy chạy quanh phố:** 10 xe có người lái (một số chở thêm người), chạy theo 5 vòng quanh các khu, đi làn bên phải, bánh xe quay theo tốc độ (`Management/TownMotorbikes.cs`). Các vòng chạy theo chiều kim đồng hồ, nên trên đường vành ngoài xe máy đi làn trong, tránh làn của ô tô.

**Bầu trời:** skybox nắng xanh, 26 đám mây low-poly trôi chậm (`Management/CloudDrift.cs`). Scene này bắt đầu ngày lúc 9:00 thay vì 6:00, để vừa vào game đã có nắng.

Đường, xe tải, xe cảnh sát, xe lưu thông và người đi bộ vẫn chạy như cũ. Các block nhà kiểu Mỹ và dãy nhà chân trời của Pandazole chỉ bị **tắt** (`TOWN / Street grid/Blocks`, `Map edge/Skyline`), không bị xoá.

## Model Sketchfab

Mỗi model nằm trong thư mục riêng `Assets/_Game/District1/Models/<key>/` (.glb/.gltf/.fbx/.obj/.prefab). Thiếu model nào thì builder dùng khối tạm có tên `(tạm - chờ model <key>)`. Thêm model vào rồi chạy lại menu.

Cách tải tự động: xem đầu file `Tools/District1/download_sketchfab_models.py` (cần API token Sketchfab của bạn và package glTFast). Cũng có thể tải tay từ trang Sketchfab (chọn glTF hoặc FBX) rồi giải nén vào đúng thư mục `<key>`.

| key | Model | Kích thước đặt |
|---|---|---|
| bitexco | Bitexco Financial Tower | cao 55 m |
| nha-tho | Notre-Dame Cathedral Basilica of Saigon | dài 17 m (vừa block vuông 20 m) |
| dinh-doc-lap | Dinh Doc Lap Independence Palace | dài 19 m (ẩn phông trời, bồn hoa vòng xoay, đĩa nền) |
| water-tank | Water Tank | cao 1,4 m (chỉ 4 cái dùng model, vì model ~220k mặt) |
| electric-pole | Vietnam Electric Pole (thực ra là tủ điện RMU) | cao 2,2 m, mỗi khu phố 1 tủ; cột điện dựng tạm bằng khối |
| street-light | Various Low-Poly Street Lights | cao 6 m, lần lượt dùng các mẫu đèn trong gói; quanh công viên, quảng trường và dọc mặt phố phía quán |
| house-2 … house-5 | Low Poly (2 Floors) Vietnamese (Urban) House [Game Ready] | giữ kích thước gốc (rộng ~4,5 m, cao 7,6–11 m) |
| house-1 | Vietnamese house (cả một cụm nhà phố) | cao 10 m, chỉ làm nền ngoài biên |
| apartment | Chung cư Bàu Cát 2 | cao 32 m, nền ngoài biên |
| plastic-chairs | Dirty Plastic Chairs & Tables | cao 0,95 m |
| drink-cart | Street soft drink Vietnam | 1,8 m |
| banh-mi-cart | BanhMi Cart | 1,8 m |
| meat-stall | Vietnamese Meat Market stall | 3 m |
| vietnamese-bed | Vietnamese bed | 1,9 m |
| chalkboard-sign | Chalkboard_sign_V1 | cao 1,1 m (lấy 1 bảng trong gói 4) |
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
- "Bitexco Financial Tower", "Chung cư Bàu Cát 2 (Bau Cat 2 Apartment)" của Tyler_Dave
- "Vietnamese house" của nguyenhoanglam20100609
- "Low Poly Vietnamese Urban House [Game Ready]" (3 mẫu), "Low Poly 2 Floors Vietnamese House [Game Ready]" của rimichama
- "Notre-Dame Cathedral Basilica of Saigon" của goart
- "Low Poly Mobile Phone" của k_nelms
- "Paper Cup (Unperfect)" của RoboHoloclone12
- "Various Low-Poly Street Lights" của kmb_jr
- "Chalkboard_sign_V1" của clon6767

Nguồn: sketchfab.com. Giấy phép: creativecommons.org/licenses/by/4.0/
