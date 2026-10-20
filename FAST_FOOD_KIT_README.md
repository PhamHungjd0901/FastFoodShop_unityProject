# Bếp Nhỏ — Fast Food Restaurant Kit + 3D Food Asset Pack

Bản giai đoạn 3: **Assets/_Game/Scenes/Restaurant_Stage3.unity**. Xem [STAGE3_README.md](STAGE3_README.md) để dùng PC, mua hàng và sắp xếp thiết bị.

Bản mở rộng mới nhất: **Assets/_Game/Scenes/Restaurant_Neighborhood.unity**, có kho, tủ lạnh, tương tác đồ dùng, văn phòng và khu phố. Xem [NEIGHBORHOOD_README.md](NEIGHBORHOOD_README.md).

Scene riêng của mốc thay asset: **Assets/_Game/Scenes/Restaurant_FastFoodKit.unity**. Mở scene, nhấn **Play**, rồi nhấp vào **Game**.

## Asset đang dùng

- Cửa hàng, nội thất, bàn, quầy, khay phục vụ và bảng đặt bàn: **Brick Project Studio / Fast Food Restaurant Kit**.
- Đế bánh, nắp bánh, miếng thịt, rau, sốt, đĩa, thịt sống trưng bày, burger, khoai chiên, chanh, dâu và cà chua: **Styloo / 3D Food Asset Pack**.
- Burger của công thức được ghép từ các prefab `burgerbreaddown`, `salad`, `burgermeat`, `ketchuponbread`, `burgerbreadtop`. Các lớp trên bàn và burger khi cầm/đặt ra quầy dùng cùng các model này.
- Các vật liệu Standard của cửa hàng có bản sao URP ở `Assets/_Game/FastFoodKit/Materials/`, giữ texture, màu, normal, độ bóng và thuộc tính trong suốt từ bản gốc. Các asset nguồn được giữ nguyên.
- Fast Food Restaurant Kit không cung cấp model bếp nướng riêng. Trạm nướng hiện gắn logic hai mặt trên quầy và mặt khay có sẵn của kit; không dùng lại bếp Cube của bản cũ.

## Chơi thử

Bạn bắt đầu trong khu bếp sau quầy order. Nhìn vào đồ vật để thấy hướng dẫn **E**. Có thể di chuyển dọc lối bếp để làm lần lượt:

1. **Khay thịt sống** → E lấy thịt.
2. **Trạm nướng** → E đặt thịt, chờ **4 giây**, E lật, chờ **4 giây** cho mặt còn lại.
3. E ở trạm nướng để gắp ra khay → E ở **khay thịt chín** để cầm khay.
4. E ở **bàn lắp burger** để đặt khay.
5. E ở **BÁNH** → **RAU** → **THỊT trong khay** → **SỐT**.
6. E ở bàn lắp để đậy bánh; E lần nữa để cầm burger.
7. Quay về phía quầy order, nhìn mâm trống và E đặt món. Bảng đặt bàn nhỏ ở quầy dùng để **DỌN MÂM** thử nghiệm.

**WASD** đi lại; **chuột** nhìn quanh; **Tab** xem tổng quan quán; **Esc** thả chuột, nhấp trái để tiếp tục. Chưa có khách hàng; trái cây và đồ ăn trưng bày là props, chưa thêm công thức hoặc cơ chế bán món mới.

## File chính

- Scene: `Assets/_Game/Scenes/Restaurant_FastFoodKit.unity`
- Công thức: `Assets/_Game/FastFoodKit/Data/FoodPackBurgerRecipe.asset`
- Burger thành phẩm: `Assets/_Game/FastFoodKit/Prefabs/FoodPackHouseBurger.prefab`
- Builder: `Assets/_Game/Scripts/Editor/FastFoodKitSceneBuilder.cs`
- Vị trí tương tác và lối bếp: component `BurgerSceneLayout` trong scene.
- Kiểm tra: Play mode → **Fast Food Prototype → Run Burger Visual Check** hoặc **Run Milestone 2 Checks**. Kết quả ở `PrototypePreview/FastFoodKit_VisualChecks.txt` và `FastFoodKit_Checks.txt`.

Các scene mốc 1 và Retro Diner cũ vẫn được giữ để đối chiếu. Chơi bản mới bằng scene **Restaurant_FastFoodKit**.
