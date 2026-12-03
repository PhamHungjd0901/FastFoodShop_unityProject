# Nhân vật IUH đạp xe

Mở Generated/Cycling_Preview.unity rồi nhấn Play. Có bốn mục xem thử: Dừng / Chờ · chống một chân, Bắt đầu đạp, Đạp xe và Ngã sang phải. Dừng và đứng chờ dùng chung trạng thái Seated_Stop, dựa trên tư thế ngồi của clip đạp xe; đoạn bắt đầu tự chuyển sang đạp liên tục.

Prefab ghép nhân vật áo thể dục và xe: Generated/IUH_Cyclist.prefab. Các clip gốc đã được cấu hình Humanoid để dùng trên nhân vật IUH. CyclingContact giữ tay ở ghi đông và đồng bộ chân với bàn đạp khi đạp liên tục.

Bản này gồm prefab và cảnh xem thử animation tại chỗ. Xe đã được đặt trong Restaurant_District1, ở lề đường bên phải cửa quán, với tên IUH_Cyclist_District1. Bản trong District 1 có BicycleRide để lên/xuống và lái xe, có va chạm và tắt bảng nút xem thử. Nhân vật ngồi trên xe chỉ hiện khi người chơi sử dụng xe. Animation ngã chỉ tác động tới nhân vật trong bản xem thử, chưa có vật lý xe ngã.

Đến gần xe (tối đa 2,4 m) và nhấn F để lên xe; nhấn F lần nữa để xuống tại vị trí trống cạnh xe. Cần đặt đồ đang cầm xuống trước. W đạp tới, A/D rẽ, S phanh, Shift + W đạp nhanh. Di chuột xoay góc nhìn, lăn chuột chỉnh xa/gần; Esc thả chuột và dừng xe, nhấp trái để tiếp tục. Enter mở bảng phím, có mục Lên / xuống xe đạp để đổi F. Khi xuống xe, camera và toàn bộ điều khiển đi bộ được trả lại. Bánh xe gốc quay theo quãng đường, bàn đạp dừng khi xe đứng yên. Vị trí xe được lưu cùng bản lưu game; tải bản lưu sẽ cho người chơi đứng cạnh xe thay vì mắc trong xe.

Bản sửa tiếp xúc và bàn đạp: điểm nắm gắn theo ghi đông thật; tư thế cổ tay và ngón tay được căn theo rig Vexa. Bàn đạp quay theo chiều tiến và giữ nguyên góc khi dừng hoặc đứng chờ; bắt đầu lại sẽ tiếp tục từ góc đã dừng.

Bàn đạp và tay quay dùng hình học, vật liệu gốc từ polySurface796 của Cycle.fbx, tách thành bốn phần trong Original bicycle drivetrain để quay riêng và giữ mặt bàn đạp nằm ngang. Bộ bàn đạp hình hộp tạo thêm đã được bỏ. Khối gốc chưa tách được giữ tắt trong prefab để tham chiếu; file FBX nguồn không bị chỉnh sửa.

Cổ tay được căn theo xương bàn tay thực của Vexa sau khi giải vị trí cánh tay. Điểm nắm nằm trong lòng bàn tay đã khép ngón; khuỷu tay được tính theo tầm với để bàn tay ôm ghi đông mà không bẻ gập cổ tay. Animation ngã được thả ràng buộc tay và yên.

Hông được giữ tại Saddle contact trên yên, cả khi đạp lẫn dừng. Yên được hạ để vừa chiều dài chân nhân vật. Khi dừng, bàn đạp giữ nguyên góc; chân ở phía bàn đạp cao hơn sẽ rời bàn đạp và chống đất, chân còn lại giữ trên bàn đạp thấp hơn. Khi đạp tiếp, chân chống đất trở về bàn đạp. Việc căn tay không còn hạ hông khỏi yên. Các clip dừng/đứng gốc vẫn giữ trong thư mục nguồn nhưng không còn là hai lựa chọn riêng trong bản xem thử.
