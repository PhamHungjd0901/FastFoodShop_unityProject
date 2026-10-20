# Bếp Nhỏ — Mốc 2 / Retro Diner

**Cửa hàng mới nhất đã chuyển sang Fast Food Restaurant Kit và 3D Food Asset Pack:** mở `Assets/_Game/Scenes/Restaurant_FastFoodKit.unity`. Hướng dẫn ở `FAST_FOOD_KIT_README.md`. Tài liệu dưới đây mô tả bản Retro Diner được giữ lại.

Scene chơi: **Assets/_Game/Scenes/Restaurant_Milestone2.unity**. Mở scene, nhấn **Play** và nhấp vào cửa sổ **Game** để điều khiển. Scene này được đặt đầu tiên trong Build Settings.

## Quy trình burger

1. **Tủ đông:** nhìn vào tủ ở đầu bếp, nhấn **E** lấy một miếng thịt sống. Món đang cầm hiển thị trước camera và ở dưới màn hình.
2. **Bếp nướng:** E để đặt thịt. Nướng **mặt 1 trong 4 giây**; khi có thông báo, nhấn E **tự lật thịt**. Mặt 2 nướng tiếp **4 giây**. Bếp không tự lật và chưa cho lấy thịt khi chưa chín đủ hai mặt.
3. **Khay cạnh bếp:** khi cả hai mặt chín, E ở bếp để gắp thịt ra khay, rồi nhìn khay và E để cầm khay thịt.
4. **Bàn lắp burger:** mang khay tới thớt, E đặt khay lên bàn.
5. **Lắp món:** lần lượt E ở khay **BÁNH** để đặt đế bánh, khay **RAU**, miếng **THỊT trong khay trên bàn**, rồi chai **SỐT**. Nguyên liệu xuất hiện từng lớp trên thớt.
6. **Hoàn thành:** E ở thớt để đậy nắp bánh. E lần nữa để cầm khay burger hoàn chỉnh.
7. **Quầy order:** quay sang quầy phục vụ, nhìn một mâm trống và E để đặt burger lên đúng mâm đó. Bắt đầu được burger tiếp theo ngay sau khi đặt món.

Quầy có **3 mâm**. Nút đỏ **DỌN MÂM** dùng để dọn các món thử nghiệm, kể cả khi đang cầm burger. Dọn mâm không xóa tổng số burger đã hoàn thành. Bản này chưa có nhân vật khách hàng hoặc hệ thống nhận tiền.

## Điều khiển

| Phím | Tác dụng |
|---|---|
| WASD / chuột | Di chuyển / nhìn quanh |
| E | Dùng thiết bị hoặc nguyên liệu đang nhìn, trong phạm vi 3 m |
| Tab | Xem tổng quan quán; Tab lần nữa để trở về FPS |
| Esc / nhấp trái | Thả chuột / bắt chuột trở lại |

Thanh hướng dẫn dưới bên trái luôn chỉ bước tiếp theo. Góc dưới bên phải hiển thị mặt thịt đang nướng hoặc số mâm order đã dùng.

## Asset và dữ liệu

- Quán được sao chép từ **Assets/RetroDiner/Scenes/Demo.unity**; dùng building, nội thất, quầy, tủ đông, đĩa và burger của Retro Diner. Các prefab và scene demo gốc được giữ nguyên.
- Bổ sung MeshCollider trên các mesh tĩnh của bản scene chơi để nhân vật không đi xuyên quán/nội thất. Camera tổng quan ẩn phần mái để thấy bên trong.
- Bộ asset chưa có bếp nướng, nên thêm một thiết bị nướng đơn giản trên bàn bếp có sẵn. Chai sốt và nhãn thao tác là các chi tiết bổ sung cho gameplay.
- Công thức nằm ở **Assets/_Game/ScriptableObjects/HouseBurger.asset**. Có thể đổi `Seconds Per Side` trong Inspector; mặc định 4 giây/mặt.
- **Assets/_Game/Prefabs/HouseBurger.prefab** là burger thành phẩm đúng công thức, ghép từ mesh bánh, rau và thịt của Retro Diner cùng lớp sốt. Món trên thớt, khi cầm và khi đặt trên mâm dùng cùng các nguyên liệu.
- Logic chính: **BurgerWorkflow.cs**, **BurgerStation.cs**, **BurgerRecipe.cs** trong `Assets/_Game/Scripts/`.
- Nguyên liệu được cấp không giới hạn để thử công thức. Mỗi lần chỉ chuẩn bị một burger; không có bỏ món, cháy thịt hoặc lưu tiến độ trong mốc này.
- Mốc 1 vẫn mở được ở **Assets/_Game/Scenes/Restaurant.unity**.

## Kiểm thử

Trong Play mode của scene mốc 2, chọn **Fast Food Prototype → Run Milestone 2 Checks**. Bộ kiểm tra dùng phím E qua raycast thực, kiểm tra thời gian hai mặt, lật thủ công, khay di chuyển, đúng thứ tự nguyên liệu, hoàn thành và đặt bốn burger, quầy đầy và dọn mâm. Trong lúc kiểm tra sẽ điều khiển camera/nhân vật; các thiết bị input ảo được gỡ sau khi kết thúc.

Kết quả: **PrototypePreview/Milestone2_Checks.txt**. Ảnh minh họa được ghi trong cùng thư mục.

Mục **Run Burger Visual Check** chạy một burger và kiểm tra tham chiếu mesh thịt/rau; kết quả ở **PrototypePreview/Milestone2_VisualChecks.txt**.
