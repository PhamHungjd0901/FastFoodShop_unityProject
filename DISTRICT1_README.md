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

## Citizen và Punk trong phố

Sân tennis trong District 1 hiện chỉ giữ phần sân và cảnh quan để trang trí. Chức năng vào sân tập, animation, nhân vật tập, hiệu ứng và hướng dẫn điều khiển tennis đã được gỡ; công cụ dựng District 1 cũng không tự thêm lại gameplay tennis.

```
Assets/_Game/District1/Characters/
  CitizenNPCPack/      Source/ (glTF gốc)   Prefabs/ (Citizen_01 … Citizen_14)
  CyberpunkCharacter/  Source/ (glTF gốc)   Prefabs/ (CyberpunkCharacter)
```

Trong scene, các model nằm ở nhóm gốc `NPC Sketchfab / District 1` (ngoài nhóm District 1). Các glTF và prefab gốc không có xương; bản có rig Humanoid nằm trong `Assets/_Game/District1/Characters/Animated/`. Khi Play, 14 Citizen đặt trước quán được nhập vào nhóm người đi phố và khách tiềm năng; Cyberpunk tách riêng thành Punk của sự kiện bảo kê, không xuất hiện lẫn trong khách thường. Root motion tắt để tuyến đường điều khiển vị trí. Nhân vật mới có xương tay/chân/thân; chưa có rig ngón tay riêng.

Khách được chọn ngẫu nhiên từ chính các NPC đang đi gần quán, không đổi model khi bước qua cửa. Bộ động tác khách cũ đã được chuyển thành dữ liệu Humanoid trong `Assets/_Game/CityLife/Resources/CitizenCustomerMotions.asset`, nên Citizen có thể order, ngồi chờ, ăn/uống và rời đi. Bộ clip gốc vẫn được giữ cho rig cũ.

Menu **Fast Food Prototype → City NPCs** giữ các công cụ tạo rig và xem animation. Menu **City Life → Install Customers and Punk Story** tạo lại dữ liệu Humanoid và các liên kết trong `CityLifeConfig.asset`. **City Life → Run City Life Checks** thử trọn luồng khách, bảo kê và cảnh sát trên save riêng; báo cáo/ảnh ở `D:/CongNgheMoi/output/CityLife/`.

Mỗi prefab có CapsuleCollider. Texture của nhân vật cyberpunk đã được thu nhỏ từ 4096 xuống 1024 px ngay trên file (khoảng 196 MB còn 12 MB); bản 4K nằm trong file zip tải từ Sketchfab.

## Lượng khách, đánh giá và vệ sinh

Khách chọn ngẫu nhiên một trong sáu đơn burger/khoai/nước đang có. Chỉ khi nhận đủ món mới thanh toán đúng giá, một lần cho mỗi đơn. Khi thanh toán hoặc bỏ đi vì chờ lâu, khách tạo một đánh giá dựa trên thời gian chờ và vệ sinh trong lượt ghé quán. Điểm hài lòng tích lũy kết hợp với vệ sinh hiện tại để điều chỉnh nhịp khách tới khoảng 0,35–1,8 lần, có dao động ngẫu nhiên; không tăng khách vượt số mâm đang trống.

Bấm **Quán & khách** dưới ô ngày/tiền để xem mức hài lòng, vệ sinh, lượng khách và tiến độ vụ bảo kê. Alt hiện / ẩn con trỏ để bấm nút. Không thêm thanh đo âm lượng.

Ô tô lưu thông và xe máy có thân va chạm, phanh theo tuyến đường và bấm còi khi dừng trước người đi bộ hoặc người chơi chắn làn. Khi làn trống, xe chạy tiếp. NPC đi bộ có thể tránh xe đứng trước mặt. Xe cảnh sát nhận biết người chơi theo tuyến đường, kể cả ở khúc cua. Khách và nhân viên tới gần cửa trên đường đi sẽ mở cửa, đứng chờ cánh cửa mở đủ rồi mới qua. Cửa không đóng khi có người đứng giữa lối. Menu **Fast Food Prototype → Checks → Traffic and Doors** kiểm tra bằng save riêng, báo cáo ở `Temp/TrafficDoorChecks.txt`.

## Punk và hai hướng giải quyết

Từ chối lần đầu tạo mức cảnh cáo; tiếp tục từ chối nâng lên mức nghiêm trọng. Ngay từ mức cảnh cáo (khi chưa trình báo), Punk đẩy thùng lớn có sẵn ngoài quán ra chặn lối vào; người chơi đến sát bên thùng, giữ Shift + W + chuột trái để đẩy ra. Vị trí thùng được lưu cùng tiến trình. Punk vẫn đánh, đá phá bàn và ghế; không phá cửa. Cửa hỏng hoặc bị bỏ trong bản lưu cũ được khôi phục miễn phí, máy tính không còn bán cửa thay thế. Bàn, ghế hỏng có ngoại hình lệch, sẫm màu và không dùng được. Khi nhìn đồ hỏng, X bỏ đồ và Y sửa: bàn $300, ghế $200. Hai phím vẫn theo thiết lập phím của người chơi. Đồ hỏng và đồ đã bỏ được lưu cùng SceneSave.

Ở mức nghiêm trọng, Punk luân phiên phá đồ và đi tới khách để cảnh cáo: “Muốn yên thân thì ra khỏi quán ngay!”. Lời nói hiện trên đầu Punk trước khi khách bỏ đi. Khách đang ngồi sẽ đứng dậy, trả ghế và ra cổng. Đơn chưa thanh toán bị hủy, tính một đơn bỏ lỡ và một đánh giá 0%; không tính lặp khi cùng khách bị yêu cầu rời quán lần nữa.

Trong Unity Editor hoặc Development Build, nút **TEST: Tới ngày 2** ở bên phải chuyển tới 10:00 ngày 2, tự mở quán và cho Punk đi vào. Nhấn Alt để hiện chuột rồi bấm nút; nhấn Alt lần nữa để khóa chuột và xoay camera. Phím hiện / ẩn chuột đổi được trong Cài đặt; Esc mở menu tạm dừng. Nút đổi thành **TEST: Lại ngày 2** để thử lại, kể cả khi đã trả bảo kê hoặc bắt Punk. Lượt thử dùng file lưu riêng trong thư mục cache; dừng Play / mở lại game để quay về save chính. Nút và mã thử không được biên dịch vào bản phát hành thường (tắt Development Build).

Punk ghé ngày chơi **2, 4, 6**, rồi **9, 11, 13**… khi quán mở trong giờ 06:00–22:00. Tới gần và nhấn **E** để mở khung chat AI. Lần đầu hắn gọi chủ quán ra nói chuyện và đòi $200/ngày. AI trả câu nói cùng `decision` (chấp nhận, thương lượng, từ chối, xúc phạm) và `mood` (bình tĩnh, gay gắt, đe dọa). Game kiểm tra hai trường này trước khi thay đổi thỏa thuận; lỗi kết nối không tự trừ tiền hoặc tăng mức gây rối.

- **Đồng ý bảo kê:** thu phí đã thỏa thuận một lần mỗi ngày, gồm cả ngày hắn không ghé. Các lượt sau đòi **20% lãi hôm trước + $20 mỗi khách**, giới hạn **$1.000–$10.000**. Khi chấp nhận mức mới, chỉ thu thêm phần còn thiếu trong hôm nay. Thiếu tiền thì không trừ một phần và không ký thỏa thuận.
- **Chống lại:** từ chối lịch sự tạo cảnh cáo; tiếp tục từ chối hoặc xúc phạm làm tình hình nghiêm trọng, có thêm hai đồng bọn đuổi khách và phá đồ. Dùng **Quán & khách → Trình báo → Gọi cảnh sát tới quán** hoặc nút **Gọi cảnh sát**; gạch chặn cổng không cản gọi điện. Đứng gần Punk khi cảnh sát tới, đủ gần và nhìn rõ lời uy hiếp hoặc hành vi phá quán để xử lý; **không cần lập kế hoạch**. Từ ngày 3 có xe tuần tra khu phố, có thể gặp sĩ quan khi xe dừng để trình báo.

Sau khi bắt quả tang, Punk được hộ tống ra ngoài, không quay lại trong các lượt sau và không thu phí nữa. Lịch sử hội thoại, phí yêu cầu, trình báo, kết quả bắt giữ, đánh giá quán và lịch thanh toán đều nằm trong save hiện tại. Bản lưu cũ chưa có dữ liệu này dùng trạng thái mới mặc định, giữ các tiến trình còn lại.

## Bảng nguyên liệu và nhân viên chờ hàng

Nhấn **C** để xem đủ chín loại nguyên liệu cùng số phần trong quán. Bảng tách **bếp (sẵn dùng / tổng)**, **kho sau**, **thùng tại điểm giao chưa cất**, **đồ ngoài kệ / đang cầm / trong túi**, và **tổng cộng**. Hàng bếp đang được giữ vẫn có trong tổng nhưng chưa dùng được. Thùng chưa mở tính số phần bên trong, không tính thành một phần. Đồ đã dùng để nấu không còn được tính là nguyên liệu sống.

Các dòng hết hàng hoặc sắp hết có màu cảnh báo; nguyên liệu nhân viên đang chờ được tô nền. Bảng hướng dẫn mua thêm trên PC nếu đã hết, hoặc tiếp từ kho sau / điểm giao / túi vào tủ, kệ bếp nếu vẫn còn hàng. Danh sách bên dưới ghi rõ, ví dụ **Lan: Chờ rau xà lách**, **Nam: Chờ ly + nước nền**; khi chỉ thiếu ly thì chỉ ghi ly. Nhãn trên đầu nhân viên cũng ghi tên nguyên liệu thay cho “Chờ nguyên liệu”. Sau khi bổ sung đúng hàng vào tủ, kệ bếp, nhân viên tự làm tiếp; nếu lượt chờ đã hết hạn, họ trả phiếu rồi tự nhận lại, giữ món đang làm và không trừ nguyên liệu lần hai.

Bảng tạm dừng game, đóng bằng **C**, **Esc** hoặc nút **X**. Có thể đổi phím C trong cài đặt **Enter**; bảng dùng đúng phím đã lưu. Enter vẫn mở / đóng cài đặt như trước.

Kiểm thử tại **Fast Food Prototype → Staff → Run Ingredient Stock Checks**, dùng save riêng; kết quả và ảnh bảng ở `D:/CongNgheMoi/output/IngredientStatus/`.

## Giao hàng tận nơi và bản đồ (phím M)

Khi quán mở, khoảng 20 giây sau sẽ có đơn giao tận nơi đầu tiên; các đơn sau cách nhau 45–100 giây. Mỗi lúc chỉ có một đơn. Đơn giao tới một trong tám điểm trên vỉa hè: Chợ Bến Thành, Casino - sân tennis, Bitexco, Dinh Độc Lập, Nhà thờ Đức Bà, cổng nam công viên, Chung cư, dãy cửa hàng. Lấy túi ở **bàn GIAO HÀNG** bên phải cửa quán (**E**), chạy tới cột sáng cam ở điểm giao rồi bấm **E** để giao. Tiền nhận gồm giá món, phí ship $10 và $10 tiền boa nếu giao trong 3 phút; khoản này được tính vào doanh thu và số đơn bán (`Management/HomeDelivery.cs`). Đơn đang giao không được lưu vào save.

**Chỉ đường:** minimap ở góc dưới bên trái, mũi tên trên màn hình kèm số mét còn lại, và vạch vàng trên mặt đường. Khu phố không có NavMesh (NavMesh chỉ dựng trong quán cho khách), nên đường đi đi theo lưới đường của `TownLayout`, có thể cắt qua công viên (`Management/TownRoute.cs`). **M** mở / đóng bản đồ toàn khu nhìn từ trên xuống, có người chơi (mũi tên theo hướng nhìn), quán, điểm cần tới và đường đi; **Esc** cũng đóng bản đồ (`UI/CityMapUI.cs`). Có thể đổi phím M trong cài đặt **Enter**. Đổi vị trí điểm giao trong mảng `places` ở đầu `HomeDelivery.cs`.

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
- "Citizen NPC Pack 1 Character Lowpoly Mobile" của 00amza
- "CyberPunk Character" của AlekseiPresnaykov

Nguồn: sketchfab.com. Giấy phép: creativecommons.org/licenses/by/4.0/

## Menu chính, thắng và thua

Khi vào Quận 1, chọn **Chơi mới** hoặc **Tiếp tục**. Bấm **Esc** hoặc **MENU [Esc]** để tạm dừng, lưu, chỉnh điều khiển hoặc về menu chính. Chơi mới có bản lưu sẽ hỏi trước khi xóa. Khi về menu chính, có thể lưu hoặc bỏ thay đổi từ lần lưu gần nhất.

Chọn **Chơi mới** để xem intro 60 giây về **Hân** và khoản nợ **$100.000**. Intro có cảnh quán, nấu ăn, phục vụ và Punk; dùng phụ đề tiếng Việt, nhạc nền và hiệu ứng âm thanh được tạo trong game, chưa có lồng tiếng. Bấm **Bỏ qua [Esc]** để vào chơi. **Giới thiệu · Câu chuyện của Hân** ở menu chính cho xem lại; xem lại hoặc bỏ qua không thay đổi tiền và vị trí nhân vật. Các actor, camera và dụng cụ trong intro là bản sao tạm, được dọn khi kết thúc.

Chiến dịch Quận 1 có 5 ngày liên tiếp. Từ 18:00, đóng quán, chờ khách rời đi và ngủ để chốt ca. Game trừ các khoản phí và lương, kiểm tra mục tiêu rồi lưu quỹ, hàng tồn, nhân viên và đồ đạc ở đầu ngày tiếp theo. Đồng hồ dừng lúc 23:59 nếu chưa ngủ. Mục **Chọn màn chơi** cho xem mục tiêu từng ngày và mở lại các ngày đã có bản lưu.

- **Ngày 1:** lãi ròng ít nhất **$500**. **Ngày 2–4:** quỹ sau chi phí lần lượt đạt **$10.000**, **$30.000** và **$50.000**. Từ 22:00, ngủ khi thiếu mốc sẽ kết thúc lượt chơi và cho phép chọn lại ngày đã lưu.
- **Ngày 5:** doanh thu riêng ngày đó đạt **$60.000** và quỹ sau chi phí còn ít nhất **$100.000**. Sau khi ngủ, game dùng quỹ để trả khoản nợ còn lại một lần và hoàn thành chiến dịch.
- **Phá sản** khi thiếu phí vận hành **3** cuối ngày liên tiếp. **Mất uy tín** khi hài lòng dưới **20%** trong **2** cuối ngày liên tiếp. Chuỗi được đặt lại khi quán phục hồi. Sau khi thắng có thể **Chơi tiếp (không giới hạn)**.

Chỉnh số nợ, target ngày đầu, mức tăng target và vốn giữ lại tại **Assets/_Game/Story/Resources/HanStorySettings.asset** trong Inspector, ngoài Play Mode để lưu cấu hình cho các ván sau. Logic ở `Scripts/Management/Shop/GameOutcome.cs`; intro và menu ở `Scripts/UI/Menu`. Chạy **Fast Food Prototype → Checks → Han Intro and Story Targets** để kiểm thử bằng save riêng.

Game tự lưu cuối ngày và cho lưu giữa ngày ở menu tạm dừng. File `RestaurantStage4/slot1.json` lưu cả kết quả, số ngày vi phạm liên tiếp và chế độ không giới hạn. Bản lưu cũ thiếu phần kết quả bắt đầu với hai bộ đếm bằng 0. Ván đã kết thúc sẽ khóa **Tiếp tục**. Sau khi thua, có thể tải lại nếu bản `.bak` thuộc Quận 1 và được lưu trước khi thua.

## Nhân viên, cảnh sát, giá bán và cửa hàng trên máy tính

- **Tuyển và lương:** tuyển một nhân viên mất **$150**, mỗi người được trả **$15/ngày** khi ngủ kết ca cùng chi phí cố định (thiếu tiền thì thành nợ). Bảng phân công có nút **Sa thải** (bấm 2 lần để xác nhận, quán luôn giữ ít nhất 1 người). Số nhân viên và lương được lưu cùng bản lưu.
- **Cảnh sát:** sĩ quan và tài xế dùng rig SWAT với hoạt ảnh đứng / đi bộ; khi bắt Punk thì sĩ quan quay về phía Punk và chơi động tác khống chế (`CityLifeConfig.arrestClip`).
- **Bảng giá món** (nút **BẢNG GIÁ MÓN** trên máy tính): chỉnh giá burger / khoai / nước (mặc định $42 / $18 / $12, từ $1 đến $150). Chỉ áp dụng khi quán **đóng** và không còn khách. Bán đắt thì ít khách hơn, bán rẻ thì đông hơn. Giá mới dùng cho tính tiền, giao tận nơi, phiếu order và được lưu.
- **Cửa hàng nhiều tab** trên máy tính quán (`ComputerStore.cs`, danh mục `Resources/StoreCatalog.asset`), mỗi món có tên, giá và nút **MUA**. Bấm mua là trừ tiền quán ngay, thiếu tiền thì nút bị khoá:
  - **Nguyên liệu:** giỏ hàng xe tải như cũ (giờ chỉ còn nguyên liệu).
  - **Vật liệu xây:** gạch, gỗ, bê tông, đá, kính vào túi xây dựng.
  - **Thiết bị quán:** dĩa ($15), khay ($20), dao ($35), ghế đẩu ($40), ghế ($55), bàn ($110), cùng thiết bị bếp $250–600. Hàng giao ngay ra 3 ô nhận hàng ở sân sau; khi hết ô thì không mua được. Đóng quán rồi **giữ F** để mang vào và đặt trong quán.
  - **Xe:** xe đạp giao hàng ($800) và xe đạp thể thao ($1.200, nhanh hơn ~30%), đậu ngay trước cửa quán, lại gần bấm E để lên xe.
  - **Đồ nhân vật:** giày chạy bộ ($90, nhanh hơn 15%), ba lô lớn ($120, thêm 4 ô túi đồ).
  - Đồ trang bị, xe và đồ nhân vật đã mua đều được lưu và tải lại. Mô hình bàn ghế / dĩa / khay dùng shader Standard nên được đổi sang URP Lit lúc dựng, không sửa asset gốc.
