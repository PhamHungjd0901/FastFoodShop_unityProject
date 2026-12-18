# Tổng hợp file dự án và phần điều khiển Android

Ngày rà soát: 18-12-2026  
Dự án: `FastFoodShop_unityProject`

## Quy mô và cấu trúc

Repo có khoảng 7.800 file, tính cả asset và file `.meta`; trong đó có khoảng 216 file C#, 34 scene, 966 prefab và 8 file âm thanh trong thư mục audio của game. Các gói model, texture và animation bên thứ ba chiếm phần lớn.

- `Assets/`: mã game, scene, prefab, model, texture, âm thanh, animation và các asset khác.
- `Packages/manifest.json`, `Packages/packages-lock.json`: package Unity của dự án.
- `ProjectSettings/`: cấu hình Unity, input, đồ họa, scene build và nền tảng Android.
- `Backend/FastFoodAI/`: backend hội thoại AI.
- `Docs/`, các file `*_README.md` và `HUONG_DAN_*.md`: hướng dẫn và tài liệu dự án.
- `Library/`, `Temp/`, `Logs/`, `.utmp/`: dữ liệu tạm hoặc sinh ra trong quá trình làm việc/build; không phải mã nguồn gameplay chính.

## File điều khiển Android

Luồng input chính: **cảm ứng → `MobileControls.cs` → `GameBindings.cs` → script gameplay**.

| File | Chức năng |
|---|---|
| [`Assets/_Game/Scripts/Player/MobileControls.cs`](../Assets/_Game/Scripts/Player/MobileControls.cs) | Tạo giao diện cảm ứng khi chạy Android: joystick di chuyển, vuốt nhìn, nút tương tác, dùng đồ, nhặt, chạy, ngủ và các thao tác khác. |
| [`Assets/_Game/Scripts/Core/GameBindings.cs`](../Assets/_Game/Scripts/Core/GameBindings.cs) | Nối nút cảm ứng với các hành động gameplay mà các hệ thống hiện có sử dụng. |
| [`Assets/_Game/Scripts/Player/FPSController.cs`](../Assets/_Game/Scripts/Player/FPSController.cs) | Đọc điều khiển di chuyển và xoay camera; lấy hướng nhìn từ thao tác vuốt khi có `MobileControls`. |
| [`Assets/_Game/Scripts/Interaction/PlayerInteraction.cs`](../Assets/_Game/Scripts/Interaction/PlayerInteraction.cs) | Dò vật thể trước mặt và thực hiện tương tác; nút cảm ứng “Tương tác E” gọi qua `GameBindings`. |
| [`Assets/InputSystem_Actions.inputactions`](../Assets/InputSystem_Actions.inputactions) | Cấu hình Input System; có binding cho thiết bị cảm ứng. |
| [`Assets/_Game/Scenes/Restaurant_District1.unity`](../Assets/_Game/Scenes/Restaurant_District1.unity) | Scene chính; có `EventSystem` và module UI Input System để nhận sự kiện chạm trên giao diện. |
| [`Assets/_Game/Scripts/Editor/BuildAndroidApk.cs`](../Assets/_Game/Scripts/Editor/BuildAndroidApk.cs) | Công cụ Editor để build APK District 1, ARM64, landscape và OpenGLES3. Đường dẫn output hiện ghi cố định là `D:/CongNgheMoi/output/Android/FastFood-District1.apk`. |
| [`Assets/Plugins/Android/AndroidManifest.xml`](../Assets/Plugins/Android/AndroidManifest.xml) | Manifest Android; bản được rà soát có quyền `INTERNET` cho kết nối mạng. |
| [`ProjectSettings/ProjectSettings.asset`](../ProjectSettings/ProjectSettings.asset) | Cấu hình Android như tên app, package ID, hướng màn hình, SDK và backend build. |
| [`ProjectSettings/EditorBuildSettings.asset`](../ProjectSettings/EditorBuildSettings.asset) | Danh sách scene được build; `Restaurant_District1.unity` đang là scene được bật. |
| [`Packages/manifest.json`](../Packages/manifest.json) | Khai báo package Unity, trong đó có Input System và UI. |

Các file cấu hình đồ họa liên quan hiệu năng Android gồm `Assets/Settings/Mobile_RPAsset.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/GraphicsSettings.asset` và `ProjectSettings/QualitySettings.asset`.

## Các nhóm gameplay

### Nấu ăn và bếp

`BurgerWorkflow.cs`, `BurgerRecipe.cs`, `CookingStation.cs`, `BurgerStation.cs`, `KitchenStation.cs`, `KitchenFridge.cs`, `KitchenAppliance.cs`, `CookingLane.cs`, `OrderTicket.cs`, `ServingTray.cs`, `OrderTrayService.cs`, `CleaningSpot.cs`.

### Kho, mua hàng và giao hàng

`FoodInventory.cs`, `StockArea.cs`, `StockSlot.cs`, `StorageStation.cs`, `DeliveryPackage.cs`, `TruckDelivery.cs`, `CargoDelivery.cs`, `HomeDelivery.cs`, `PurchasingComputer.cs`, `ShopCatalog.cs`, `StoreCatalog.cs`.

### Khách và nhân viên

`CustomerDirector.cs`, `CustomerActor.cs`, `CustomerSeat.cs`, `CustomerAnimationDriver.cs`, `StaffMember.cs`, `EmployeeWorker.cs`, `NpcMotor.cs`, `RestaurantTasks.cs`, `StaffTaskUI.cs`.

### Xây dựng và bố trí quán

`BuildSystem.cs`, `BuildMenuUI.cs`, `BuildCatalog.cs`, `GridPlacement.cs`, `MovableEquipment.cs`, `DemolitionTool.cs`, `ExpandableKitchen.cs`.

### Thành phố, xe và NPC ngoài phố

`TownTraffic.cs`, `TownPedestrians.cs`, `TownMotorbikes.cs`, `TownRoute.cs`, `TownVehicleBody.cs`, `CityLifeController.cs`, `PolicePatrol.cs`, `PunkCrew.cs`.

### Giao diện, bản đồ và AI

- UI: `GameMenuUI.cs`, `PrototypeHUD.cs`, `MinimalGameHUD.cs`, `ControlsMenu.cs`, `ContextInteractionHint.cs`, `CityMapUI.cs`, `CityDialogueUI.cs`, `IngredientStockUI.cs`.
- Hội thoại AI: `NpcChatUI.cs`, `NpcTalkable.cs`, `StaffAiActions.cs`, `StaffCloudAI.cs`; backend nằm trong `Backend/FastFoodAI/`.
- Lưu game và tiến trình: `SceneSave.cs`, `PersistIdentity.cs`, `ShopDay.cs`, `GameOutcome.cs`.

## Scene game chính

- `Restaurant_District1.unity`
- `Restaurant_Stage3.unity`
- `Restaurant_Stage4.unity`
- `Restaurant_Neighborhood.unity`
- `Restaurant_FastFoodKit.unity`
- `Restaurant_Milestone2.unity`
- `Restaurant.unity`

Trong `ProjectSettings/EditorBuildSettings.asset`, `Restaurant_District1.unity` đang được bật để build; các scene còn lại trong danh sách đang tắt.

## Âm thanh trong game

Trong `Assets/_Game/Audio/` có: `music.ogg`, `footstep.ogg`, `doorbell.ogg`, `open-and-close-door.ogg`, `chopping.ogg`, `frying.ogg`, `pouring.ogg`, `car-horn.ogg`.

## Các chỗ cần kiểm tra thêm cho thao tác cảm ứng

Điều khiển cơ bản đã có, nhưng một số chức năng còn dựa trực tiếp vào chuột hoặc trạng thái khóa con trỏ:

- `BuildSystem.cs` chọn hình bằng phím 1–9 hoặc lăn chuột; danh sách nút cảm ứng hiện chưa có nút chọn hình.
- `BuildSystem.cs`, `GridPlacement.cs`, `DemolitionTool.cs` và `ShopManagement.cs` có điều kiện kiểm tra `Cursor.lockState`.
- `CityMapUI.cs`, `CityDialogueUI.cs` và `PunkDayTwoPreview.cs` có đoạn đọc `Mouse.current` trực tiếp; cần kiểm tra thao tác tương ứng trên điện thoại.
- `VietnameseVoice.cs` dùng micro; manifest được rà soát chỉ thấy `INTERNET` và `VIBRATE`, nên cần xác nhận quyền micro Android nếu muốn dùng tính năng này.

Đây là rà soát tĩnh từ file, chưa chạy thử trên điện thoại Android.

## Thay đổi chưa commit tại thời điểm rà soát

Repo có thay đổi chưa commit trong `Assets/Plugins/Android/AndroidManifest.xml`, `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`, `Assets/_Game/District1/Materials/Lưới rào.mat`, `Assets/_Game/Scenes/Restaurant_District1.unity`, `Assets/_Game/Scripts/AI/NpcChatUI.cs`, `Assets/_Game/Scripts/AI/StaffCloudAI.cs`, `ProjectSettings/Packages/com.unity.pipeline/EditorPipelineConfig.json`, `ProjectSettings/ProjectSettings.asset` và file mới `Assets/Resources.meta`.

`Restaurant_District1.unity` có thay đổi serialized lớn. Ghi chú này chỉ tổng hợp cấu trúc file; không sửa hoặc commit các thay đổi đó.
