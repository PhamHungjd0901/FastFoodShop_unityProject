# Bếp Nhỏ — prototype giai đoạn 1

**Bản asset mới nhất:** `Assets/_Game/Scenes/Restaurant_FastFoodKit.unity` dùng Fast Food Restaurant Kit và 3D Food Asset Pack. Xem `FAST_FOOD_KIT_README.md` để chơi và kiểm tra bản này.

**Mốc 2 đã được bổ sung:** mở `Assets/_Game/Scenes/Restaurant_Milestone2.unity` để chơi trong quán Retro Diner, nướng hai mặt, mang khay và lắp burger. Hướng dẫn chi tiết ở `MILESTONE2_README.md`. Các phần bên dưới mô tả riêng bản mốc 1 được giữ lại.

Mở scene `Assets/_Game/Scenes/Restaurant.unity` trong Unity **6000.0.83f1**, nhấn **Play**, rồi nhấp vào cửa sổ **Game** để bắt chuột.

## Điều khiển

| Phím | Thao tác |
|---|---|
| WASD | Đi lại trong quán |
| Chuột | Nhìn quanh |
| E | Tương tác thiết bị đang nhìn, tối đa 3 m |
| Tab | Đổi giữa FPS và camera tổng quan từ trên xuống |
| Esc | Thả chuột; nhấp trái trong Game để tiếp tục |

## Thử ngay

1. Nhân vật bắt đầu gần bếp nướng. Nhìn vào thân bếp để hiện hướng dẫn E.
2. Nhấn E: thịt xuất hiện trên vỉ, đèn chuyển cam, thanh tiến độ chạy trong **5 giây**.
3. Khi đèn xanh và burger xuất hiện, nhấn E để lấy. Có thể nướng lại nhiều mẻ.
4. Nhấn Tab để xem bố trí quán. Nhân vật FPS dừng di chuyển trong chế độ này. Nhấn Tab lần nữa để trở lại.
5. Đi đến kho và nhấn E để xem thông tin về nguyên liệu.

## Phạm vi bản này

- Quán 12 × 10 m bằng khối 3D: sàn gạch, tường và cửa, quầy, bếp nướng, máy chiên, kho, bàn ghế.
- CharacterController có trọng lực và va chạm với tường, quầy, thiết bị.
- Input System mới đang có sẵn trong dự án; không cần chuyển Active Input Handling sang Both.
- Hai camera, chỉ một AudioListener hoạt động ở mỗi chế độ.
- Giao diện tiếng Việt: hướng dẫn thao tác, mục tiêu, trạng thái bếp và thanh tiến độ.
- Burger là mô phỏng thử tương tác. Lấy burger chỉ tăng bộ đếm mẻ thử; chưa có túi đồ hoặc giao món.
- Máy chiên là mô hình cho bước tiếp theo; camera tổng quan chưa có đặt/xoay đồ vật trên grid.
- Chưa triển khai khách hàng, đơn hàng, kinh tế, tồn kho, NPC nhân viên, giọng nói hoặc lưu game. Đây là các giai đoạn sau trong hội thoại tham khảo.

## Cấu trúc chính

- `Assets/_Game/Scenes/Restaurant.unity`: scene chơi thử, được đưa lên đầu Build Settings.
- `Assets/_Game/Scripts/Player/FPSController.cs`: di chuyển, chuột, con trỏ.
- `Assets/_Game/Scripts/Core/CameraModeManager.cs`: hai chế độ camera.
- `Assets/_Game/Scripts/Interaction/`: raycast, bếp và kho.
- `Assets/_Game/Scripts/UI/PrototypeHUD.cs`: trạng thái trên màn hình.
- `Assets/_Game/Scripts/Editor/RestaurantPrototypeBuilder.cs`: dựng scene bằng API Editor; có chặn ghi đè scene đã tồn tại.
- `Assets/_Game/UI/Fonts/`: font tiếng Việt và atlas SDF tĩnh.
- `PrototypePreview/`: ảnh chụp và biên bản kiểm tra.

## Kiểm tra lại

Trong scene Restaurant, nhấn Play rồi chọn **Fast Food Prototype → Run Play Mode Checks**. Bộ kiểm tra dùng bàn phím/chuột ảo để xác minh di chuyển, camera, con trỏ, va chạm và toàn bộ chu trình burger. Kết quả được ghi vào `PrototypePreview/SmokeTest.txt`; thiết bị ảo được gỡ sau khi hoàn thành. Chạy nền được bật tạm trong lượt kiểm tra rồi khôi phục.

Scene SampleScene và các asset Survivalist được giữ lại. Sửa một dòng namespace trong `Assets/Survivalist/StarterAssets/Editor/StarterAssetsDeployMenu.cs` từ `Cinemachine` thành `Unity.Cinemachine` để tương thích Cinemachine 3 đã cài trong dự án.

Tham khảo: https://chatgpt.com/share/6ad3494d-60cc-83ec-ab10-b45ba0ae7fd3
