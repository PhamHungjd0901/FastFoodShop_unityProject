# Animation nấu ăn, phục vụ và dùng bữa

Mở trong Unity: **Fast Food Prototype → Cooking → Open Cooking Preview**, rồi nhấn **Play**.

- **Show Cooking Preview Folder**: chọn thư mục này trong Project.
- **Rebuild Cooking Preview**: dựng lại scene và bộ dụng cụ thử.
- Scene: `Generated/Cooking_Preview.unity`.
- Prefab bản thử, gồm nhân vật, bàn, ghế, dụng cụ và camera: `Generated/IUH_Cooking_TestRig.prefab`.
- Các clip đang thử được gom trong `Animations/`; nguồn gốc vẫn giữ ở `Assets/EEJANAI_Team/CookingAnimations`.

| Phím | Lựa chọn | Clip trong thư mục Animations |
| --- | --- | --- |
| 1 | Bày món phục vụ | Plate_Serving.anim |
| 2 | Tự lấy / bày món | Plate_Self.anim |
| 3 | Ăn bằng bát và thìa | Eat_Bowl.anim |
| 4 | Ăn liên tục | Eat_Bowl_Loop.anim |
| 5 | Uống nước | Drink.anim |
| Danh sách | Nướng và lật thịt | Grill_Meat.anim |
| Danh sách | Nấu bằng chảo | Cook_Pan.anim |
| Danh sách | Xào bằng chảo wok | Cook_Wok.anim |
| Danh sách | Thái rau | Cut_Vegetables.anim |
| Danh sách | Thái rau liên tục | Cut_Vegetables_Loop.anim |
| Danh sách | Rửa rau | Wash_Vegetables.anim |
| Danh sách | Rửa rau liên tục | Wash_Vegetables_Loop.anim |
| Danh sách | Rót nước | Pour_Water.anim |
| Danh sách | Nêm sốt / muối | Season_Sauce.anim |
| Danh sách | Rắc tiêu | Season_Pepper.anim |
| Danh sách | Khuấy đồ uống | Stir_Drink.anim |
| Danh sách | Khuấy liên tục | Stir_Drink_Loop.anim |
| Danh sách | Xay trái cây | Blend_Fruit.anim |

**Space** tạm dừng / tiếp tục, **R** phát lại. Có thanh tua thời gian, chỉnh tốc độ, bật/tắt lặp và các góc Trước / Bên hông / Cận tay. Giữ chuột phải để xoay góc xem; lăn chuột trong vùng xem để zoom.

Bản thử dùng nhân vật nữ IUH mặc áo thể dục. Bát theo tay trái, thìa và cốc theo tay phải; tư thế bàn tay được căn theo rig Vexa. Hai động tác ăn bằng bát/thìa múc tại tâm tô, nhấc qua miệng tô rồi đưa thìa tới môi, sau đó trở lại cùng điểm múc. Tô được hạ 10 cm, cùi chỏ giữ thấp và cán thìa nằm giữa ngón cái/ngón trỏ. Ly được đặt ngoài bề mặt bàn tay; các ngón ôm quanh thành ly, vành ly có điểm tiếp xúc môi. Khi nướng, bàn tay được căn theo cẳng tay và đầu dụng cụ vẫn hướng về thịt. Chân được giữ trên nền, ghế theo điểm ngồi của động tác ăn. Các lựa chọn bày món có bàn và đĩa để kiểm tra tầm với.

## District 1

Trong bản thử, nướng/lật thịt dùng đường xẻng trượt vào dưới thịt rồi nhấc lên 8 cm; cổ tay theo cẳng tay, mu bàn tay hướng lên và các ngón ôm xuống cán xẻng, chỉ nghiêng nhẹ xẻng. Hướng cầm này cũng áp dụng cho nhân viên trong District 1. Nấu bằng chảo và xào wok giữ chảo phía trước người, tay trái bám cán và tay phải đảo trong lòng chảo. Bàn thử của ba động tác này được nâng 20 cm để vừa tầm khuỷu tay. Chuyển động chảo khép kín theo thời lượng clip để không giật khi lặp.

Scene chính: `Assets/_Game/Scenes/Restaurant_District1.unity`. Nam nhận order và in phiếu; Lan và Phong làm bếp. Nhân viên tự vào vị trí khi mở quán. Vai trò đã được người chơi phân công vẫn được giữ; nhân viên chưa có vai trò nhận vị trí mặc định khi mở quán.

Các điểm `KitchenWorkPoint` nằm dưới model bàn, bếp nhỏ, thớt và máy chiên thật. Điểm thao tác và điểm đứng cùng đi theo phép dời/xoay của thiết bị. Thái/rửa rau dùng bàn có thớt trong khu sơ chế; bếp nhỏ và bàn lắp dùng các điểm riêng. Di chuyển trong game khi quán đã đóng và nhân viên đã xong việc. Nếu thay hẳn model hoặc dựng lại liên kết trong Editor, dùng **Cooking → Bind Moved Kitchen Workstations**. Đường đi được cập nhật khi các điểm làm việc di chuyển.

Người chơi tới gần và hướng về vật tương tác sẽ thấy thanh hướng dẫn phía dưới màn hình. Chú thích và thao tác dùng cùng một mục tiêu, hiện đúng phím đã cài lại, tự ẩn khi đi xa hoặc mở menu. Xe đạp giữ thanh hướng dẫn riêng.

Người chơi tự làm burger ở dãy bếp chính sát tường có nhãn 01–04. Nhìn khay thịt sống và nhấn phím tương tác (mặc định E), đặt lên bếp, chờ từng mặt chín rồi nhấn E để lật/lấy thịt, mang khay tới bàn lắp và thêm bánh, rau, thịt, sốt. Các vùng tương tác của bếp và khay được căn theo vị trí món ăn. Nhân viên ưu tiên hai bếp phụ; khi người chơi bắt đầu một mẻ, trạm được giữ cho người chơi đến khi giao burger. Mẻ người chơi đang làm ở bếp chính cũng được giữ khi tải lại tiến trình.

Chuỗi burger: lấy nguyên liệu → đặt thịt lên bếp → nướng/lật thịt → lấy thịt chín → lắp bánh → rửa và thái rau → nêm sốt → bày burger → mang tới đúng mâm. Khoai dùng chuyển động nấu căn với giỏ chiên có sẵn. Nước dùng rót và khuấy. Phiếu được đặt xuống mặt làm việc để hai tay trống khi nấu. Thời gian nướng, nguyên liệu và thanh toán vẫn do gameplay thật quyết định.

Khách nhận đủ món, thanh toán, trở lại bàn dùng bữa rồi rời quán. Khách gọi burger/khoai cầm đúng món; khách chỉ gọi nước chỉ uống. Thân trên được ghép với tư thế ngồi có sẵn để giữ tiếp xúc ghế. Các động tác wok, xay trái cây và các biến thể có đủ trong scene thử; công thức burger/khoai/nước dùng những động tác phù hợp với món hiện có.

**Install District 1 Cooking Animations** cập nhật thư viện `Generated/CookingMotions.asset` cho Nam, Lan, Phong, prefab nhân viên và khách. Dừng Play trước khi dùng.

## Chạy thử tự động

**Run District 1 Cooking Playtest** mở District 1, chạy Play, mở quán bằng chức năng bình thường và quan sát khách thật gọi món. Lượt thử chạy nhanh 4 lần, giữ giờ tại 10:00 và dùng tệp lưu riêng `D:/CongNgheMoi/output/CookingPreview/BusinessScratch.json` để không ghi đè tiến trình người chơi. Kết thúc trả tốc độ về bình thường.

Báo cáo đơn hàng, các động tác đã chạy và ảnh cận cảnh nằm tại `D:/CongNgheMoi/output/CookingPreview/`. Dừng Play để thoát lượt thử. Play District 1 bình thường dùng thiết lập lưu game thông thường.
