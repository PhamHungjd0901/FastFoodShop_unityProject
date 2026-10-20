# Kho thực phẩm, khu phố và khu nhận hàng

Bản mới nhất là `Assets/_Game/Scenes/Restaurant_Stage3.unity`, đã có PC đặt hàng, xe giao hàng và chế độ di dời theo lưới. Xem [STAGE3_README.md](STAGE3_README.md).

Mở `Assets/_Game/Scenes/Restaurant_Neighborhood.unity`, nhấn **Play**. Đây là scene mở rộng mới, đứng đầu danh sách build. Các scene trước được giữ nguyên.

## Điều khiển

- WASD: di chuyển; chuột: nhìn quanh.
- **E**: mở/đóng cửa, mở/đóng tủ, lấy/đặt đồ, dùng thiết bị.
- **Q**: trả món đang cầm về ô vừa lấy. Món vừa lấy từ thiết bị cần được đặt lên ô trống.
- **Tab**: tổng quan khu phố; **Esc**: thả chuột; nhấp chuột vào Game để tiếp tục.

## Kho và dụng cụ

Kho nằm ở góc sau bên trái quán, thay khu bàn ghế cũ tại đó. Có 51 món và dụng cụ riêng biệt từ **3D Food Asset Pack** và **Pandazole Kitchen Food**, được đặt trong ba tủ và trên các kệ có ô để đồ.

- Hai tủ mát: thịt, gà, trứng, sữa, bơ, phô mai, rau, quả, bánh kem, sushi và món ăn. Tủ thứ hai chứa cả burger mẫu và pizza.
- Một tủ đông: ba loại kem.
- Kệ khô: bánh mì, bánh quy, croissant, pancake, kẹo, chocolate, bột, đường, muối, mì và các món còn lại.
- Kệ dụng cụ: đĩa, bát, chảo, nồi, xẻng, dao, dao pizza, cây cán bột, phới và cốc.

Nhìn cánh tủ rồi nhấn E để mở. Nhìn vào từng món/đĩa trong ngăn và E để lấy; mang tới ô trống rồi E để đặt. Không lấy xuyên qua tủ đóng, không đặt đè lên món khác, không cất đồ sai loại ngăn. Bàn trung tâm nhận mọi món. Mỗi lần chỉ cầm được một món; tay bận thì không thể đồng thời lấy thêm thịt/khay của quy trình burger.

## Thiết bị hoạt động

Nhìn thiết bị khi đang cầm món phù hợp, nhấn E để đặt; chờ ba giây, nhấn E để lấy:

- Bếp nướng/hâm: thịt sống → thịt chín, gà → gà chín, trứng → trứng chín; có thể hâm burger, pizza và một số nguyên liệu ramen.
- Bếp chiên: khoai tây → khoai chiên; gà → gà chín.
- Thớt: cà chua, xà lách, cà rốt, chanh, dâu → mẫu cắt tương ứng từ asset.
- Chậu rửa: dụng cụ được đánh dấu sạch sau khi rửa.

Các hình sau sơ chế cũng lấy từ asset. Đây là tương tác prototype; chưa có công thức hoàn chỉnh riêng cho pizza, ramen, bánh hoặc sushi. Đồ ăn không tự mất đi khi đặt xuống, không sinh bản sao khi lấy lại. Chưa có lưu kho qua các phiên Play, hư hỏng thực phẩm hay kinh tế mua bán.

## Burger, văn phòng và giao hàng

Quy trình burger hai mặt của mốc 2 vẫn dùng khay nguyên liệu và bàn lắp riêng. Các món ở kho mới dùng cho tương tác và sơ chế; chưa trừ tồn kho vào công thức burger cũ.

Từ bếp, đi vòng qua đầu vách ngăn bên trái vào hành lang nhân viên. Cửa phía sau hành lang dẫn vào văn phòng trống. Cửa sau văn phòng đi ra sân nhận hàng; đường xe tải nối sân với đường vòng quanh quán. Phòng chưa có máy tính hay hệ thống đặt hàng online.

Khu phố dùng **Pandazole City Town Pack**, có đường nối quanh bốn phía, các căn nhà/cửa hàng, cây và biển báo. Xe kéo cùng rơ-moóc dùng **Single detailed truck**, đậu tại lối nhận hàng. Xe hiện là bố trí tĩnh, chưa có lái xe hoặc lịch giao hàng tự động. Các tòa nhà ngoài quán là cảnh quan, chưa có nội thất sử dụng được.

## File và kiểm tra

- Scene: `Assets/_Game/Scenes/Restaurant_Neighborhood.unity`.
- Logic: `Assets/_Game/Scripts/Interaction/StockItem.cs`, `KitchenCarry.cs`, `StockSlot.cs`, `KitchenFridge.cs`, `InteractiveDoor.cs`, `KitchenAppliance.cs`.
- Bản sao vật liệu URP và prefab hình món: `Assets/_Game/Neighborhood/`. Asset gốc được giữ nguyên.
- Công cụ tạo scene: `Fast Food Prototype > Create Neighborhood Expansion` (chỉ dùng khi chưa có scene; không ghi đè scene đã tồn tại).
- Kiểm tra mở rộng trong Play: `Fast Food Prototype > Run Neighborhood Checks`; báo cáo `PrototypePreview/Neighborhood_Checks.txt`.
- Kiểm tra quy trình burger: `Fast Food Prototype > Run Milestone 2 Checks`.
- Ảnh kiểm tra: `PrototypePreview/Neighborhood_Exterior.png`, `Neighborhood_Pantry.png`, `Neighborhood_Fridge.png`, `Neighborhood_Office.png`, `Neighborhood_Delivery.png`.
