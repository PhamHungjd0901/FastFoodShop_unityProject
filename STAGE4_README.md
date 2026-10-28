# Mốc 4 Một ngày kinh doanh

Mở `Assets/_Game/Scenes/Restaurant_Stage4.unity`, nhấn Play. Đây là scene chính đầu danh sách Build Settings; giữ lại scene giai đoạn 3 và kho đã tạo để đối chiếu.

## Chơi thử một lượt

1. Quán bắt đầu đóng, ngày 1 lúc 06:00, $2.500 và một ít nguyên liệu có sẵn trong tủ/kệ.
2. Vào phòng máy tính sau quán, nhìn PC và nhấn E. Đặt thịt, rau, bánh hoặc thiết bị. Giá và giới hạn giỏ giữ như mốc 3.
3. Chờ xe tới sân sau. E lấy nguyên liệu, mang vào tủ/kệ/bàn trong quán rồi E đặt xuống. Hàng còn nằm trên bàn nhận ngoài sân chưa được tính là kho dùng nấu.
4. O mở quán. Khách tạm từ asset Survivalist đi qua hai cửa trước tới một trong ba vị trí gọi món. Mỗi khách mua một burger, có số mâm và thời gian chờ trên đầu.
5. Làm burger theo quy trình cũ: lấy thịt, nướng mặt 1, E lật, nướng mặt 2, chuyển ra khay, mang tới bàn lắp, thêm bánh/rau/thịt/sốt, đậy nắp.
6. Đặt burger lên đúng mâm của khách. Khách nhận món, tự trả $42 rồi đi ra cửa. Đặt lên mâm không có khách chưa làm phát sinh doanh thu.
7. O đóng quán, phục vụ nốt hoặc chờ khách rời đi. Vào văn phòng, nhìn sofa và nhấn Shift + F để nằm nghỉ. Game chuyển tới 06:00 ngày hôm sau, tính chi phí và lưu.
8. Mở PC xem báo cáo ngày vừa kết thúc. Lần Play tiếp theo tự tải bản lưu của mốc 4.

## Điều khiển

| Phím | Chức năng |
|---|---|
| WASD và chuột | Di chuyển và nhìn |
| E | Dùng trạm, lấy/đặt đồ, mở cửa, dùng PC |
| Q | Trả nguyên liệu đang cầm về ô đã lấy |
| O | Đóng/mở quán |
| Giữ F 2 giây | Chọn thiết bị để dời khi quán đóng |
| F lần nữa | Đặt thiết bị ở vị trí xanh |
| R / T / G | Xoay thiết bị khi đang bố trí |
| Esc | Hủy di dời hoặc thoát PC |
| X | Bật/tắt chế độ tháo dỡ khi quán đóng và đã hết khách |
| Giữ F 2 giây trong chế độ tháo dỡ | Tháo mảng tường hoặc đồ được đánh dấu |
| Z trong chế độ tháo dỡ | Hoàn tác lần tháo gần nhất trong phiên hiện tại |
| Shift + F khi nhìn sofa | Ngủ, kết ngày và lưu game |
| Giữ V rồi thả | Ghi âm và nhận diện tiếng Việt bằng Vosk offline |
| Page Up / Page Down | Tăng / giảm độ nhạy micro, từ 0,25x đến 4x |
| Tab | Góc nhìn tổng quan |

## Kho và thu chi

- Kho ban đầu: 8 phần thịt, 8 bộ bánh, 12 phần rau và 16 phần sốt. Các đồ ăn khác vẫn cầm/cất/sơ chế như trước.
- Mỗi gói mua có 8 phần, riêng rau 12 và sốt 16. Mỗi bước thêm nguyên liệu trừ một phần thực có trong kho; hết nguyên liệu thì dừng và báo.
- Thịt, bánh, rau và sốt phải được cất vào ô bên trong; đồ đang cầm hoặc đang nằm ngoài khu nhận hàng chưa tính vào kho nấu.
- Giá bán thử nghiệm: $42/burger. Doanh thu chỉ cộng một lần khi khách đang chờ lấy món đúng mâm.
- Chi phí cố định: $40/ngày vào 06:00. Nếu thiếu tiền, phần chưa trả được ghi riêng, không làm số dư thành số âm.
- Lãi/lỗ ngày = doanh thu - giá trị nguyên liệu đã sử dụng trong ngày - chi phí cố định. Tiền nhập hàng và mua thiết bị được hiển thị riêng để phân biệt dòng tiền với lãi/lỗ. Nguyên liệu đã lấy cho món dở dang vẫn tính là đã sử dụng trong ngày đó.
- Khách chờ tối đa 150 giây rồi bỏ đi. Quán mở thì khoảng 24 giây có một lượt khách, tối đa ba khách cùng tuyến order. Khách mới tới trong khoảng 06:00 tới trước 22:00.

## Thời gian và lưu game

- Tốc độ mặc định: 1 giây thực = 2 phút trong game. Một chu kỳ 06:00 tới 06:00 hôm sau khoảng 12 phút thực.
- Ánh sáng mặt trời và môi trường thay đổi theo giờ. Ban đêm vẫn có thể sửa sang quán.
- Ngủ yêu cầu quán đóng, không còn khách, tay trống và không đang bố trí. Có đoạn nằm trên sofa rồi màn nghỉ ngắn; nhân vật thức dậy ở điểm trống phía trước sofa.
- Nếu không ngủ, tới 06:00 hôm sau game vẫn kết ngày, đóng quán và tự lưu. Nếu đang di dời thì hủy bản xem trước trước khi lưu.
- Lưu tiền, ngày/giờ, chi phí, báo cáo, nguyên liệu và số phần, ô cất đồ, món đang cầm/đang sơ chế, burger đang nấu, các mâm đã đặt món, giỏ hàng, chuyến xe đã thanh toán đang giao, thiết bị đã mua, vị trí/xoay đồ, cửa/tủ mở đóng và các mảng đã tháo.
- Khách là lượt phục vụ tạm. Tại mốc kết ngày, khách còn lại được cho rời quán trước khi lưu; ngày mới sẽ có lượt khách mới.
- Vị trí mặc định: `%USERPROFILE%/AppData/LocalLow/DefaultCompany/DuAnUnity/RestaurantStage4/slot1.json`, có bản `.bak`. Không cần lưu lại scene Unity sau mỗi lần chơi.
- Nếu thoát trước khi ngủ hoặc trước mốc 06:00, lần vào sau tiếp tục từ bản lưu gần nhất. Muốn bắt đầu lại, di chuyển/đổi tên thư mục `RestaurantStage4` khi game đã dừng; không trộn bản lưu thử ở `Temp/Stage4Checks` với tiến độ thật.

## Tháo dỡ tường và đồ đã lắp

Scene có 16 mảng tường bên quán/kho được đánh dấu; đây là thao tác tháo cả module của asset, tắt phần hình và collider tương ứng. Chưa có hiệu ứng nứt/vỡ hoặc mảnh vụn.

Chỉ các module được đánh dấu mới có thể tháo. Giữ lại khung cửa, mái, PC, sofa ngủ và các trạm burger thiết yếu. Tủ/kệ phải lấy hết đồ bên trong; thiết bị đang chứa món không được tháo. Không hoàn tiền khi tháo. Z chỉ hoàn tác trong phiên đang chơi; trạng thái đã tháo vẫn được ghi trong bản lưu.

Vùng bố trí và các dải lối đi vẫn được bảo vệ. Khi mở quán, đường tới ba điểm order được kiểm tra lại theo bố trí và các phần tường còn hiện diện.

## Vosk tiếng Việt và nhân viên NPC Casual

- Model chính thức `vosk-model-small-vn-0.4` trong `Assets/StreamingAssets/Vosk/`.
- Thư viện native Vosk 0.3.38 cùng các DLL phụ thuộc được cấu hình cho Windows x64. Không cần API key hay gửi âm thanh lên dịch vụ.
- Giữ V, nói câu ngắn rồi thả V. Tối đa 8 giây/lượt. Giao diện hiển thị trạng thái và văn bản đã nghe.
- Bộ nhận diện được giới hạn theo các câu lệnh của game, có mục từ lạ `[unk]`. Tên “Lan” là tùy chọn. Nói ngắn, rõ; câu ngoài bộ lệnh có thể chưa hiểu. Đây là nhận diện giọng nói và xử lý ý định bằng quy tắc, chưa phải hội thoại LLM hay tổng hợp giọng trả lời.
- Nhân viên Lan dùng prefab `npc_csl_00_character_01f_01` trong NPC Casual. Nhân viên đi bằng NavMeshAgent và trả lời bằng chữ trên đầu / HUD. Model và động tác thao tác vẫn là bản tạm.

| Câu nói | Nhân viên thực hiện |
|---|---|
| “Lan nướng thịt” | Tới bếp, lấy một phần thịt trong kho, nướng mặt 1, lật, nướng mặt 2, để thịt chín ở khay cạnh bếp |
| “Làm bánh” / “Làm bánh burger” | Làm tiếp món đang ở bếp hoặc bắt đầu món mới; thêm bánh, rau, thịt, sốt; để burger hoàn chỉnh trên bàn |
| “Giao bánh” / “Giao burger” / “Giao món” | Lấy burger hoàn chỉnh trên bàn, đi ra phía sau quầy và đặt lên mâm, ưu tiên khách đang chờ |
| “Lấy thịt bò” / “Lấy rau” / “Lấy bánh” / “Lấy sốt” | Đi tới ô có hàng, mở tủ nếu cần, cầm gói nguyên liệu thật rồi mang tới một ô bàn bếp trống |
| “Dừng lại” | Tạm dừng nhân viên; thịt trên bếp vẫn tiếp tục chín nhưng nhân viên đợi lệnh để lật |
| “Tiếp tục” | Làm nốt việc đã dừng |
| “Đơn hàng” / “Chào” | Xem yêu cầu của khách đang chờ |

- Lời nói không tự đóng/mở quán hay cửa. O vẫn là phím đóng/mở. Cửa chỉ được NPC mở khi đi tới gần để qua, hoặc người chơi tương tác E.
- Một nhân viên nhận một việc mỗi lần. Không lấy món đang nằm trong tay người chơi. Khi Lan đang dùng quy trình burger, người chơi không được cùng thao tác vào món đó; hai người vẫn có tay cầm đồ riêng.
- Công thức dùng kho thật, nướng đúng thời gian hiện có, không tạo món miễn phí. Hết nguyên liệu, mâm đầy hoặc đường bị chặn thì nhân viên báo và dừng. Chờ nhân viên làm xong trước khi di dời/tháo thiết bị.
- Khi kết ngày, công việc được dừng an toàn, gói hàng trả về ô lấy, món đang cầm đặt về trạm, rồi mới lưu. Tải một bản lưu giữa lúc nhân viên đang mang gói hàng sẽ trả gói đó về ô nguồn và chờ giao việc mới.
- Cần thử tiếp bằng micro và giọng địa phương của người chơi. Mẫu kiểm tra tiếng nói tổng hợp chỉ nằm trong `D:/CongNgheMoi/tmp/`, không đóng gói vào game.
- Nguồn: https://alphacephei.com/vosk/models và https://www.nuget.org/packages/Vosk/0.3.38

## Kêu cứu và xe cảnh sát

- Giữ V, gọi “cứu với” hoặc “công an ơi cứu với”, rồi thả V. Cần vừa nhận ra câu cầu cứu, vừa có âm thanh mức **CAO** đủ **1,2 giây** trong đoạn ghi tối thiểu **1,5 giây**. Nói nhỏ, mức vừa, một tiếng bật lớn hoặc nhiều tiếng ngắn cách nhau lâu đều không gọi được xe.
- Ba mức dựa trên biên độ RMS chuẩn hóa của micro, không phải dòng điện ampe: **Thường < 0,04**, **Vừa từ 0,04 đến dưới 0,12**, **Cao ≥ 0,12**, sau khi nhân độ nhạy. Đo theo cửa sổ 50 ms; cho phép khoảng ngắt tối đa 150 ms giữa các âm tiết, không tính khoảng ngắt đó vào số giây cao.
- HUD có thanh âm lượng và thanh thời gian cao. Page Up / Page Down chỉnh độ nhạy theo micro; mức cao nên đạt được khi gọi lớn, trong khi nói bình thường vẫn ở thường/vừa. Các ngưỡng và thời gian có thể chỉnh tại component `VietnameseVoice`.
- Khi đủ điều kiện: xe **Interceptor** từ `Police Car & Helicopter` chạy theo đường trước quán, có tài xế **SWAT**, đèn và còi thử nghiệm. Tới nơi, tài xế chuyển thành nhân vật đi bộ, vào quán hỏi chuyện rồi quay lại xe và rời đi.
- Asset cảnh sát là `Low Poly Character Series 1_SWAT` đã có trong dự án (tên người dùng gọi là “swag”). Chưa có giao chiến, bắt giang hồ hoặc xử lý hồ sơ cốt truyện.
- Không gọi nhiều xe từ các câu lặp trong lúc cảnh sát đang xử lý. Sau lượt tuần tra có 25 giây chờ trước khi gọi lại. Tải game / sang ngày đặt lại lượt phản ứng tạm này.

## Xác minh

`PrototypePreview/Stage4_Checks.txt` ghi các kiểm tra Play: khách đi tới quầy và rời quán, mua/nhận/cất hàng, trừ đủ nguyên liệu, trả tiền một lần, đặt thiết bị trong kho, tháo và hoàn tác tường, ngủ/lưu, tự lưu 06:00, tải lại trong phiên và qua phiên Play mới, không nhân đôi hàng, tiếp tục chuyến xe và burger đang nấu, Vosk giải mã âm thanh Việt, giữ F đúng hai giây và phím Shift + F.

Khách vẫn dùng model Survivalist; nhân viên dùng NPC Casual; cảnh sát dùng SWAT. Dữ liệu đường đi dùng hộp bao va chạm và các cửa đã khai báo của map hiện tại; nếu đổi lớn kết cấu lối vào cần cập nhật phần này. Chưa thêm hoạt ảnh đi/ăn hoặc cốt truyện giang hồ. Kiểm tra mới ghi tại `PrototypePreview/StaffVoice_Checks.txt`; script kiểm tra ở `D:/CongNgheMoi/tmp/StaffVoiceChecks.cs`. Các phép thử dùng đường lưu riêng trong `Temp/StaffVoiceChecks`, không thay tiến độ thật.

## File chính

- `Assets/_Game/Scripts/Management/ShopDay.cs`: thời gian và báo cáo ngày.
- `FoodInventory.cs`: số phần và giá vốn nguyên liệu.
- `CustomerDirector.cs`, `CustomerActor.cs`: khách hàng và order.
- `SceneSave.cs`, `PersistIdentity.cs`: lưu/tải trạng thái.
- `SleepSofa.cs`: thao tác ngủ.
- `DemolitionTool.cs`, `DemolitionPart.cs`: tháo dỡ.
- `VietnameseVoice.cs`: thu âm và nhận diện offline.
- `VoiceLoudness.cs`: ba mức âm lượng, độ dài tiếng gọi và điều kiện cầu cứu.
- `EmployeeWorker.cs`, `NpcMotor.cs`: công việc nhân viên, vận chuyển hàng và đi qua cửa.
- `PoliceResponse.cs`: xe, tài xế, cảnh sát đi bộ và lượt tuần tra.
- `Assets/_Game/Scripts/Editor/StaffVoiceSceneBuilder.cs`: bổ sung nhân viên, cảnh sát và HUD vào scene mốc 4.
- `Stage4UI.cs`: giao diện ngày, kho, báo cáo và giọng nói.
- `Assets/_Game/Scripts/Editor/Stage4SceneBuilder.cs`: dựng các thành phần scene mốc 4.
