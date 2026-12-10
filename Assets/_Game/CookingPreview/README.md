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

District 1 có tủ thịt, tủ rau và tủ vỏ bánh/khoai. Mỗi ô chứa tối đa 64 phần cùng loại và cùng mức sơ chế, và mỗi lần lấy từ tủ cho ra một phần. Mở tủ thịt, nhấn E lấy thịt rồi mang tới vỉ nướng cạnh máy chiên. Nhấn E để đặt thịt, chờ từng mặt chín rồi lật. Sau khi chuyển thịt ra khay, tới bàn inox trống cạnh khu sơ chế để nhấn E nhấc cả khay và mang tới bàn lắp. Khay trên bàn biến mất khi đang được cầm, rồi hiện tại bàn lắp sau khi đặt xuống. Tiếp tục thêm bánh, rau, thịt và sốt. Người chơi và hai luồng nấu của nhân viên dùng các điểm thao tác riêng trên cùng vỉ nướng. Mẻ đang làm được giữ khi tải lại.

Burger bắt buộc dùng rau đã **rửa rồi thái**. Lấy rau từ tủ/kệ, mang tới bồn rửa và nhấn E, đợi rửa xong rồi lấy ra. Mang rau sạch tới thớt trống, nhấn E để thái, đợi xong và lấy ra; đặt rau đã sơ chế trở lại ô tủ/kệ bếp trước khi thêm lên bánh. Rau sống và rau chỉ mới rửa đều chưa dùng được. Có thể sơ chế trước nhiều phần để cả người chơi và nhân viên dùng chung.

Mỗi thao tác burger chỉ chuyển bước và trừ nguyên liệu khi animation hoàn tất. Bấm E liên tục không bỏ qua bước hoặc tạo thêm món. Esc hủy thao tác đang làm; nguyên liệu chưa dùng vẫn được giữ lại. Rửa/thái bị dừng phải tiếp tục tại đúng trạm, không tự hoàn tất khi bỏ đi. Lưu giữa thao tác ghi bước đã hoàn thành gần nhất; tải lại cần làm tiếp thao tác dở. Nhân viên cũng phải rửa, thái rồi mới thêm rau, và nhả chỗ/nguyên liệu khi bị hủy việc.

Chạy **Fast Food Prototype → Checks → Strict Burger Recipe** để kiểm tra toàn bộ chuỗi bằng người chơi thật trong Play Mode, chặn bỏ bước, hủy thao tác, sơ chế rau, lưu/tải và NPC làm tiếp món dở. Báo cáo nằm ở `output/StrictBurger/Checks.txt`; bài kiểm tra dùng file lưu riêng.

Để chiên khoai, lấy một phần khoai sống từ tủ vỏ bánh/khoai, mang tới giỏ chiên cạnh vỉ nướng rồi nhấn E để bỏ khoai vào. Đợi chín rồi nhấn E để lấy phần khoai chiên. Nhân viên cũng đi lấy khoai thật trước khi tới máy chiên. Nước dùng động tác rót và khuấy.

Khách nhận đủ món, thanh toán, trở lại bàn dùng bữa rồi rời quán. Khách gọi burger/khoai cầm đúng món; khách chỉ gọi nước chỉ uống. Thân trên được ghép với tư thế ngồi có sẵn để giữ tiếp xúc ghế. Các động tác wok, xay trái cây và các biến thể có đủ trong scene thử; công thức burger/khoai/nước dùng những động tác phù hợp với món hiện có.

**Install District 1 Cooking Animations** cập nhật thư viện `Generated/CookingMotions.asset` cho Nam, Lan, Phong, prefab nhân viên và khách. Dừng Play trước khi dùng.

## Chạy thử tự động

**Run District 1 Cooking Playtest** mở District 1, chạy Play, mở quán bằng chức năng bình thường và quan sát khách thật gọi món. Lượt thử chạy nhanh 4 lần, giữ giờ tại 10:00 và dùng tệp lưu riêng `D:/CongNgheMoi/output/CookingPreview/BusinessScratch.json` để không ghi đè tiến trình người chơi. Kết thúc trả tốc độ về bình thường.

Báo cáo đơn hàng, các động tác đã chạy và ảnh cận cảnh nằm tại `D:/CongNgheMoi/output/CookingPreview/`. Dừng Play để thoát lượt thử. Play District 1 bình thường dùng thiết lập lưu game thông thường.

## Phục hồi công việc NPC khi gián đoạn

NPC giữ chỗ thớt trước khi đi tới, dùng chung cơ chế giữ chỗ với người chơi. Khi thớt có nguyên liệu của người chơi hoặc đã có người giữ chỗ, NPC chờ tối đa 20 giây rồi trả phiếu để thử lại; món dở vẫn giữ tại bếp. Thiếu nguyên liệu thì chờ tiếp hàng tối đa 45 giây; có hàng trong lúc chờ sẽ tiếp tục đúng bước. Các thời gian này cấu hình ở `EmployeeWorker.stationWaitSeconds` và `resourceWaitSeconds`.

Đổi vai trò hoặc hủy đơn sẽ nhả phiếu, trạm, dụng cụ và điểm giữ chỗ. Burger đang làm được giữ cho người tiếp nhận; khoai/nước đang mang được trả về trạm với giá vốn cũ. Nguyên liệu đã dùng không bị lấy lại lần thứ hai. Hàng đang được nhân viên kho giữ chỗ không bị bếp lấy mất.

NPC thử tính lại đường khi không tiến lên. Đường hợp lệ dài được tính thêm thời gian theo chiều dài tuyến; nếu đứng kẹt hoặc chờ cửa quá lâu sẽ báo lý do và trả việc để thử lại. Khi dọn vật cản, nhân viên có thể nhận lại phiếu và tiếp tục.

Mở District 1, dừng Play và chạy **Fast Food Prototype → Staff → Run NPC Recovery Checks** để thử thiếu hàng rồi tiếp hàng, thớt bị chiếm, đổi đầu bếp giữa mẻ, hủy đơn khi đang mang nước, đường bị chắn rồi được mở và phục vụ khách thật. Lượt thử dùng `output/NpcRecovery/Fixture.json` riêng; báo cáo nằm tại `output/NpcRecovery/Checks.txt` trong workspace. Dữ liệu thử có bổ sung bánh burger nếu scene gốc chưa có; không bổ sung vào tiến trình thật. Không cần đổi cấu hình build để chạy các kiểm tra này.

## Hướng dẫn và phản hồi gọn trong District 1

Nhãn nhân viên chỉ hiện tên và một trạng thái ngắn trên hai dòng, trong phạm vi 6 m và khi nhìn thấy nhân viên. Đi xa, có vật chắn hoặc đang mở menu thì nhãn ẩn. Thông tin công việc đầy đủ vẫn ở bảng phân công và hội thoại.

Thanh tương tác cho biết thiếu nguyên liệu, tay đang bận, trạm/ô kho đã được giữ chỗ, thời gian đang chế biến hoặc phím lấy thành phẩm. Chỉ thao tác thực hiện được mới có phím tương tác ở đầu. Phản hồi của người chơi tự tắt sau 3,5 giây; lời báo việc của NPC không ghi đè phản hồi này. Nếu phản hồi giống nội dung thanh tương tác thì chỉ vẽ một hàng. HUD nền giữ ngày/tiền, không bật lại bảng chữ lớn hay thanh đo âm lượng.

Hướng dẫn và phản hồi dùng phím đã lưu, gồm tương tác, trả đồ, nói chuyện và bảng nhân viên. Ô vừa lấy nguyên liệu không bị nhận nhầm là ô nhân viên đang giữ; có thể đặt lại bằng phím tương tác hoặc trả bằng phím trả đồ.

**Fast Food Prototype → Run HUD Feedback Checks** kiểm tra trên dữ liệu riêng, tạm đổi E thành G và Q thành R để xác nhận cả chữ và thao tác, rồi khôi phục cài đặt cũ khi hoàn tất hoặc dừng Play. Báo cáo và ảnh nằm ở `output/HudFeedback/` trong workspace.

## Sửa tương tác, túi đồ và thao tác trong District 1

Giữ **Enter** mở/đóng settings. Có nút **CÀI ĐẶT [Enter]** ở góc trên trái; Esc thả con trỏ để bấm nút. Gợi ý tương tác tự dò vật ở gần ngay từ khi vào game, kể cả khi con trỏ chưa khóa; không cần mở settings trước. Thiết bị/cửa dùng **E** mặc định, không mở cửa bằng nút chuột. Chuột trái/phải vẫn dành cho công cụ và xây dựng theo ngữ cảnh.

**I** mở túi 8 ô, **B** cất đồ đang cầm, chọn món trong túi để lấy ra. Túi chứa nguyên liệu, đèn/cuốc, burger hoàn chỉnh, khoai và nước; món dở cần đặt lại trạm. Số lượng nguyên liệu và giá vốn món được giữ khi cất/lấy và lưu/tải game. Đồ trong túi không được tính là nguyên liệu đã tiếp vào tủ/kệ bếp. Các phím I/B/U đổi được trong settings.

**U** uống ly nước đang cầm. Có animation đưa miệng ly lên miệng, không hiện hai ly cùng lúc; uống xong tiêu thụ đúng một ly và trả điều khiển. Esc hủy thì giữ lại ly. Khi cầm khay thịt hoặc burger/khoai, hai tay đỡ khay; kích thước khay được chỉnh theo nhân vật. Đèn pin và dụng cụ bếp được đặt theo điểm nắm ở lòng bàn tay.

Animation người chơi nối với nướng/lật thịt, thái, rửa, chiên, pha nước và bày món bằng thư viện clip hiện có. Esc dừng thao tác, kết thúc trả điều khiển. Lau bàn, quét, lau sàn và lau kính có chuyển động tay/dụng cụ cho người chơi và nhân viên; thời gian dọn là 5 giây. Các động tác dọn được điều khiển bằng IK, không phải một gói clip mới.

Xe đạp đánh lái bánh trước và tay lái; **S** phanh rồi lùi chậm bằng hai chân để thoát khi sát tường. Lùi không đạp ngược bàn đạp. Xe máy NPC cũng đánh lái bánh trước khi tới góc cua. Camera bò giữ độ cao ổn định khi dừng di chuyển.

NPC di chuyển chậm hơn 20%, ngân sách chờ kẹt đường tối thiểu 60 giây; các đoạn thao tác công việc tăng 1,6 lần và tối thiểu 2,4 giây. Với hai điểm ở trong quán, tuyến đi không được vòng ra ngoài phạm vi quán: nếu lối bị chắn thì báo lý do và thử lại. Bản lưu cũ thiếu dữ liệu phân công dùng vai trò mở ca của scene; vai trò người chơi đã lưu vẫn được giữ.

**Fast Food Prototype → Run Gameplay Repair Checks** chạy 53 kiểm tra chức năng trên save riêng; ảnh và báo cáo ở `D:/CongNgheMoi/output/GameplayRepairs/`. Bộ **Staff → Run NPC Recovery Checks** đạt 45 kiểm tra, gồm phục vụ ít nhất 3 đơn khách thật. Không đổi cấu hình build.

## Cửa bếp và đường tới máy nước

NavMesh từng dùng hộp bao toàn bộ mesh tường có cửa, làm mất lỗ cửa bếp tại khoảng `(-7.5, 16)` trên mặt sàn. Tuyến từ bàn bếp tới máy nước vì vậy dài 82–84 m và đi vòng ra ngoài. `DoorwayNavigation` nhận diện khoảng mở thật trên MeshCollider bằng phép dò riêng trên tường, rồi giữ hai bên tường và phần trên cửa khi tạo vùng đi được. Cửa được định vị theo tư thế đóng, nên mở cánh cửa hoặc tạo lại NavMesh không làm lối đi đổi chỗ. Vật cản thật đặt ở cửa vẫn chặn được đường.

Các tuyến từ ba bàn bếp tới máy nước và quay lại hiện dài khoảng 16–18 m, qua đúng cửa bếp. Nhân viên tự mở cửa đang đóng, chờ mở hết rồi đi qua; luồng rót nước và mang ly về mâm order đã được chạy thử hai chiều.

Menu **Fast Food Prototype → Staff → Run Kitchen Door Navigation Checks** kiểm tra tuyến của cả ba bàn, tạo lại NavMesh khi cửa mở, đặt/gỡ vật cản và thực hiện một đơn nước bằng nhân viên thật. Báo cáo trước/sau và ảnh nhân viên qua cửa nằm trong `D:/CongNgheMoi/output/KitchenDoorNavigation/`; lượt kiểm tra dùng save riêng.
