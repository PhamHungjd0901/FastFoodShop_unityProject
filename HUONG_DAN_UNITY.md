# Hướng dẫn Unity từ A–Z cho project Fast Food Shop

Phiên bản Unity: **6000.0.83f1** (Unity 6), đồ họa **URP**. Mở bằng Unity Hub → *Add project from disk* → chọn thư mục project.

---

## 1. Làm quen giao diện Unity

| Cửa sổ | Dùng để làm gì | Mẹo |
|---|---|---|
| **Scene** | Nhìn và sửa thế giới 3D | Chuột phải giữ + WASD để bay; Alt + chuột trái để xoay quanh vật; cuộn chuột để zoom |
| **Game** | Xem như người chơi | Chỉ có tác dụng đầy đủ khi bấm Play |
| **Hierarchy** | Danh sách mọi vật trong scene đang mở | Kéo thả để đặt vật này làm con của vật kia |
| **Inspector** | Thuộc tính của vật đang chọn | Bấm dấu ⋮ → Debug để xem biến ẩn |
| **Project** | Toàn bộ file trong thư mục `Assets` | Chuột phải → Show in Explorer để mở thư mục thật |
| **Console** | Thông báo và lỗi | Chữ đỏ = lỗi, phải sửa trước khi Play |

**Phím tắt cần nhớ:** `W` di chuyển, `E` xoay, `R` phóng to/thu nhỏ, `F` (trong Scene) nhìn vào vật đang chọn, `Ctrl+S` lưu scene, `Ctrl+Z` hoàn tác, `Ctrl+D` nhân đôi vật, `Ctrl+P` bấm Play.

**Quy tắc sống còn:** mọi thay đổi bạn làm **khi đang Play sẽ mất** khi thoát Play. Muốn sửa gì thì thoát Play trước.

---

## 2. Cấu trúc thư mục project

```
FastFoodShop_unityProject/
├─ Assets/            ← mọi thứ bạn làm việc nằm ở đây
├─ Packages/          ← danh sách gói cài thêm (manifest.json)
├─ ProjectSettings/   ← cài đặt Unity của project
├─ PrototypePreview/  ← ảnh chụp và báo cáo kiểm tra
├─ ArtSource/         ← file gốc làm bằng Blender (không phải Unity đọc)
├─ *.md               ← tài liệu từng mốc (PROTOTYPE, STAGE3...)
├─ Library/ Temp/ Logs/ UserSettings/   ← Unity tự sinh, KHÔNG sửa, KHÔNG commit
```

### Thư mục `Assets/`

| Thư mục | Nội dung | Có nên sửa? |
|---|---|---|
| `_Game/` | **Code và scene của nhóm** | Có, đây là chỗ làm việc chính |
| `Pandazole_Ultimate_Pack/` | Nhà, đường, cây, đồ bếp | Không sửa gốc, chỉ copy ra dùng |
| `Brick Project Studio/` | Bộ quán ăn nhanh | Như trên |
| `RetroDiner/`, `Styloo/`, `JustPlay/`... | Gói asset mua/tải | Như trên |
| `npc_casual_set_00/`, `Survivalist/`, `Low Poly Character...SWAT/` | Nhân vật | Như trên |
| `Police Car & Helicopter/`, `Single_detailed_truck/` | Xe | Như trên |
| `Plugins/`, `StreamingAssets/` | Thư viện nhận diện giọng nói Vosk | Không đụng |
| `TextMesh Pro/` | Font chữ UI | Không đụng |

### Bên trong `Assets/_Game/`

| Thư mục | Nội dung |
|---|---|
| `Scenes/` | Các màn chơi. **Bản chính hiện tại: `Restaurant_Stage4.unity`** |
| `Scripts/Cooking, Interaction, Management, Player, UI, Core` | Code chạy trong game |
| `Scripts/Editor/` | Code chỉ chạy trong Unity Editor: các công cụ dựng scene và kiểm tra (menu **Fast Food Prototype**) |
| `Town/` | Vật liệu của khu phố mới |
| `Neighborhood/`, `Stage3/`, `Stage34/`, `Stage4/`, `Stage5/`, `FastFoodKit/` | Vật liệu và prefab sinh ra theo từng mốc |
| `Prefabs/`, `Materials/`, `Models/`, `UI/`, `Audio/`, `ScriptableObjects/` | Tài nguyên dùng chung |

### File `.meta`

Mỗi file/thư mục trong `Assets` có một file `.meta` đi kèm, lưu mã định danh (GUID). Nếu mất `.meta`, mọi chỗ tham chiếu tới file đó sẽ đứt.
- **Luôn đổi tên, di chuyển, xoá file bằng cửa sổ Project trong Unity**, không dùng Windows Explorer.
- **Luôn commit file `.meta` cùng file gốc.**

---

## 3. Thao tác với file trong Unity

| Việc cần làm | Cách làm |
|---|---|
| Mở scene | Double-click file `.unity` trong Project. Nếu hỏi lưu scene cũ, chọn Save |
| Tạo thư mục / material / script | Chuột phải trong Project → Create |
| Đưa model vào | Kéo file `.fbx` vào thư mục trong Project, đợi import xong, rồi kéo vào Scene hoặc Hierarchy |
| Tạo prefab (vật dùng lại nhiều lần) | Kéo vật từ Hierarchy xuống thư mục trong Project |
| Sửa prefab | Double-click prefab, sửa, bấm mũi tên quay lại |
| Đổi màu vật | Tạo Material (chuột phải → Create → Material), chọn màu ở mục Base Map, kéo Material lên vật |
| Gắn script vào vật | Chọn vật → Add Component trong Inspector → gõ tên script |
| Xem tham chiếu đứt | Ô trống ghi *Missing* trong Inspector, kéo đúng file vào lại |

**Lưu ý với asset của hãng thứ ba:** không sửa trực tiếp trong thư mục của họ. Muốn đổi, copy sang `_Game/` rồi sửa bản copy, nhờ vậy cập nhật gói không ghi đè.

---

## 4. Chạy và kiểm tra game

1. Mở `Assets/_Game/Scenes/Restaurant_Stage4.unity`.
2. Bấm nút **Play** (tam giác ở giữa phía trên) rồi nhấp chuột vào cửa sổ Game để bắt chuột.
3. Điều khiển: `WASD` đi, chuột nhìn, `E` tương tác, `Tab` xem toàn cảnh, `Esc` thả chuột. Chi tiết từng mốc xem các file `STAGE3_README.md`, `STAGE34_README.md`, `STAGE5_README.md`.
4. Thoát Play bằng cách bấm lại nút Play.

**Công cụ nhóm đã làm sẵn (menu `Fast Food Prototype` trên thanh menu):**
- *Build Town Street Grid*: dựng lại lưới khu phố. Chỉ chạy khi mở `Restaurant_Stage4`, thoát Play, chạy lại thoải mái vì nó tự xoá bản cũ.
- *Run … Checks*: các bài kiểm tra tự động, phải đang Play. Kết quả ghi vào `PrototypePreview/`.

---

## 5. Dùng Blender làm model cho Unity

Blender (máy bạn có bản 5.2) dùng để làm những vật Pandazole còn thiếu: trạm xe buýt, đèn đường, băng ghế, biển hiệu quán, xe con... Quy trình: **làm trong Blender → xuất FBX → Unity tự import**.

### 5.1. Đặt file ở đâu

| Loại file | Thư mục | Ghi chú |
|---|---|---|
| File làm việc `.blend` | `ArtSource/Neighborhood/` | Nằm ngoài `Assets`, Unity không đọc. Đã có tiền lệ `ArtSource/Employees/` |
| File xuất `.fbx` | `Assets/_Game/Models/Neighborhood/` | Thư mục `Models` hiện đang trống, dùng luôn chỗ này |
| Texture (nếu có) | `Assets/_Game/Models/Neighborhood/Textures/` | Ưu tiên dùng lại `PandaMat.png` của Pandazole |
| Prefab sau khi import | `Assets/_Game/Prefabs/` | Kéo model từ Project vào Hierarchy rồi kéo xuống Prefabs |

### 5.2. Thiết lập Blender trước khi làm

1. **Scene Properties → Units:** Unit System = Metric, Unit Scale = 1.0 (1 đơn vị = 1 mét).
2. Kích thước tham khảo: người cao khoảng 1,75 m, vỉa hè cao 0,1 m, đường rộng 10 m, đèn đường cao khoảng 4 m.
3. **Hướng mặt trước của vật nhìn về trục -Y** trong Blender.
4. **Gốc (pivot) ở tâm đáy** của vật, để khi đặt trong Unity vật đứng đúng trên mặt đất.
5. Trước khi xuất: chọn vật, nhấn `Ctrl + A` → **All Transforms** (để scale về 1 và xoay về 0).
6. Đặt tên rõ ràng: `SM_StreetLamp_01`, `SM_BusStop_01`, `SM_Bench_01`.
7. Giữ số tam giác thấp: đồ nhỏ dưới 2.000, xe dưới 5.000, nhà dưới 10.000.

### 5.3. Màu sắc: dùng chung bảng màu Pandazole

Các vật của Pandazole đều dùng một texture bảng màu `PandaMat.png`. Để vật mới hợp phong cách:
1. Trong Blender, mở UV Editor.
2. Nạp ảnh `Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Textures/PandaMat.png`.
3. Chọn các mặt, di chuyển UV vào đúng ô màu muốn dùng.

Nếu không muốn làm UV thì tạo Material màu đơn trong Blender; khi vào Unity sẽ gán lại Material URP.

### 5.4. Xuất FBX

**File → Export → FBX (.fbx)**, thiết lập:

| Mục | Giá trị |
|---|---|
| Limit to | Selected Objects |
| Scale | 1.00, Apply Scalings = **FBX Units Scale** |
| Forward / Up | **-Z Forward / Y Up** |
| Apply Unit | Bật |
| Apply Transform | Bật |
| Path Mode | Copy + bật biểu tượng nhúng nếu có texture |

Lưu vào `Assets/_Game/Models/Neighborhood/`. Unity tự phát hiện file mới khi bạn quay lại cửa sổ.

### 5.5. Làm gì trong Unity sau khi có FBX

1. Chọn file `.fbx` trong Project → Inspector → tab **Model**: kiểm tra Scale Factor = 1; bật **Generate Colliders** nếu vật cần va chạm.
2. Tab **Materials**: bấm Extract Materials nếu muốn sửa; gán Material URP/Lit (project dùng URP, shader Standard sẽ bị hồng).
3. Kéo model vào Hierarchy, đặt vào nhóm **ngoài** `TOWN / Street grid` (xem lưu ý bên dưới), kiểm tra tỉ lệ so với nhân vật.
4. Kéo xuống `Assets/_Game/Prefabs/` để thành prefab.
5. Sửa lại model trong Blender thì xuất đè cùng tên file; Unity tự cập nhật mọi chỗ đã dùng.

**Lưu ý:** nhóm `TOWN / Street grid` do builder sinh ra. Chạy lại *Build Town Street Grid* sẽ xoá và dựng lại nhóm này, mọi vật bạn tự đặt vào trong đó sẽ mất. Hãy đặt vật tự làm ở nhóm riêng, ví dụ `TOWN / Props tự làm`.

### 5.6. Ví dụ: làm đèn đường

1. Mở Blender, xoá khối mặc định, thêm **Cylinder** (đường kính 0,15, cao 4 m), pivot ở đáy (đặt vị trí đáy tại gốc toạ độ).
2. Thêm cột ngang ở đỉnh (Cylinder nằm ngang, dài 1 m), và hộp đèn (Cube nhỏ) ở đầu cột.
3. Gộp lại (`Ctrl + J`), `Ctrl + A` → All Transforms.
4. UV vào ô màu xám và ô màu vàng nhạt của `PandaMat.png`.
5. Xuất `SM_StreetLamp_01.fbx` vào `Assets/_Game/Models/Neighborhood/`.
6. Trong Unity: đặt dọc vỉa hè, cách nhau 12 mét, thêm Point Light nhỏ làm con của đèn (bước bật/tắt theo ngày đêm sẽ làm ở bước chuyển động).

**Đã làm xong:** đèn đường có sẵn trong project, đặt bằng menu *Fast Food Prototype → Build Town Street Lamps*. Chi tiết xem mục *Đèn đường* trong `TOWN_README.md`. Lưu ý: vì đèn dùng lại `PandaMat.png` đã có trong project nên khi xuất FBX chọn Path Mode = **Strip Path** (không nhúng texture), tránh tạo bản sao texture; vật liệu URP gán ở prefab.

### 5.7. Nhân vật người chơi góc nhìn thứ 3 (Adventure_Character)

Người chơi trong `Restaurant_Stage4.unity` là nhân vật `Assets/Adventure_Character/Prefabs/Man_03.prefab`, camera đặt sau vai phải.

| Phím | Hành động |
| --- | --- |
| W A S D | Đi bộ (1,6 m/s), nhân vật tự quay theo hướng đi |
| Giữ Shift | Chạy (4 m/s) — dùng clip `HumanM@Run01_Forward` của gói Kevin Iglesias *Human Basic Motions FREE* |
| Space | Nhảy / vượt chướng ngại phía trước (xem bảng dưới) |
| Chuột | Xoay hướng nhìn; tâm màn hình là tia tương tác như trước |
| E vào cửa | Nhân vật quay về phía cửa, hai tay đẩy ra, cửa bật mở về phía xa người đẩy (nhắm trượt vẫn mở được cửa gần trong 1,8 m) |
| Click chuột trái | Đấm tay phải theo hướng ngắm; đứng yên thì đấm cả người, đang đi thì chỉ tay đấm, chân vẫn bước. Cú đấm đẩy vật có Rigidbody và gửi `OnPunched` cho vật bị trúng |

Khi bấm Space, `PlayerActions` dò vật cản trong 1,3 m trước mặt (theo hướng đang đi, hoặc hướng nhân vật đang nhìn):

| Vật cản (tính từ chân) | Động tác |
| --- | --- |
| Không có, hoặc thấp hơn 0,3 m | Nhảy thường (clip Jump/Fall/Land của Kevin Iglesias), cao khoảng 0,6 m |
| 0,3 – 1,2 m (tới eo), dày ≤ 1 m, bên kia có chỗ đứng | **Vault**: tay trái chống lên mặt vật, hai chân đưa ngang qua rồi tiếp đất bên kia |
| Cao hơn eo tới 2,6 m, dày ≤ 0,8 m (tường), bên kia có chỗ đứng | **Trèo qua**: với hai tay bám mép, đạp tường, kéo người lên đỉnh rồi nhảy xuống bên kia |
| Cao hơn eo tới 2,6 m, dày hơn (bục, mái thấp) và trên đỉnh đủ chỗ | **Trèo lên** và đứng lại trên vật |
| Cao hơn 2,6 m, hoặc bị chắn | Nhảy thường |

Các ngưỡng nằm trong Inspector của `PlayerActions` (mục *Nhảy / vượt chướng ngại*). Animation vượt chướng ngại dựng cho vật mẫu (rào 0,9 m, tường 2,0 m). Trong game, quãng tiến và độ cao được co giãn theo vật thật, và IK ghim tay đúng mép vật.

- **Animation làm bằng Blender:** script `ArtSource/Player/create_player_animations.py` mở `Man_Mesh.FBX` và dựng các action bằng IK tay/chân tự viết. Idle, Walk, PushDoor, Punch đứng tại chỗ; Vault, ClimbUp, ClimbDown có di chuyển thật của hông, Unity dùng làm root motion. Script lưu `ArtSource/Player/Player_Anims.blend` (có hai khối `REF_*` là vật cản mẫu để xem) và xuất `Assets/_Game/Models/Player/Player_Anims.fbx` (chỉ armature). Muốn chỉnh động tác: sửa các hàm `idle_specs / walk_specs / push_specs / punch_specs / vault_specs / climb_up_specs / climb_down_specs` (vị trí tay, chân, độ cúi người…) rồi chạy lại. Có thể chạy trong Blender đang mở (Scripting → mở file → Run Script) hoặc chạy nền:

  ```bash
  "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python ArtSource/Player/create_player_animations.py
  ```

  Hoặc mở `Player_Anims.blend`, chọn action trong Action Editor, chỉnh keyframe rồi xuất lại FBX (Armature, Add Leaf Bones tắt, Bake Animation → All Actions).
- **Trong Unity:** menu *Fast Food Prototype → Build Third Person Player* sẽ: đổi vật liệu của gói nhân vật sang URP/Lit, đặt FBX animation là Humanoid, tạo `Assets/_Game/Animations/Player/PlayerThirdPerson.controller` (blend tree Idle/Walk/Run theo `Speed`; JumpStart → Fall → Land theo `Grounded`; Vault, ClimbUp → ClimbDown theo `ClimbOver`; trigger `Push`, `Punch`, `PunchMoving`, `Jump`, `Vault`, `ClimbUp`; lớp `ArmsActions` dùng mask chỉ tay + đầu; IK pass ở layer gốc). Menu cũng đặt Vault/Climb import với root motion (Y theo bàn chân), lưu đường cong tiến độ `RootT.z` của từng clip vào `PlayerActions`, rồi gắn nhân vật, `PlayerAnimatorRelay` và `PlayerActions` vào `Player` của scene đang mở. Camera `ThirdPersonCamera` có sẵn thì được giữ nguyên. Chạy lại menu sau mỗi lần xuất lại FBX.
- Script liên quan: `Scripts/Player/FPSController.cs` (bật `thirdPerson`, nhảy, chạm đất), `ThirdPersonCamera.cs` (camera tránh xuyên tường), `PlayerActions.cs` (đấm, đẩy cửa, nhảy và vượt chướng ngại), `PlayerAnimatorRelay.cs` (chuyển root motion và IK từ Animator sang `PlayerActions`), `Interaction/InteractiveDoor.cs` (`OpenAwayFrom`).

### 5.8. Xuất hàng loạt bằng script

Khi có nhiều vật, có thể chạy Blender không giao diện để xuất tất cả `.blend` trong `ArtSource/Neighborhood/` ra FBX:

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b file.blend --python ArtSource/export_fbx.py
```

Mình có thể viết sẵn script `export_fbx.py` theo đúng thiết lập ở mục 5.4 (cùng kiểu với `ArtSource/Employees/create_staff_animation.py`), khi bạn cần thì nhờ.

## 6. Git: làm việc nhóm không phá nhau

- **Nhánh hiện tại:** `khu-pho-ban-do`. **Không commit và không push thẳng vào `main`.** Muốn đưa lên GitHub thì push nhánh riêng rồi tạo Pull Request.
- Trước khi commit: chỉ thêm file của việc bạn làm. Unity hay tự sửa vài file trong `ProjectSettings/` và font `LiberationSans SDF - Fallback.asset`; thường không cần commit chúng.
- Luôn thoát Play và **Ctrl + S** lưu scene trước khi commit, nếu không scene chưa lưu.
- Hai người **không nên cùng sửa một file scene** một lúc, vì file `.unity` rất khó gộp. Chia việc theo scene hoặc theo prefab.
- Không commit `Library/`, `Temp/`, `Logs/`, `UserSettings/` (đã nằm trong `.gitignore`).

---

## 7. Lỗi thường gặp

| Triệu chứng | Cách xử lý |
|---|---|
| Console có chữ đỏ, bấm Play không chạy | Đọc dòng đầu của lỗi, nhấp đôi để nhảy tới file và dòng lỗi |
| Vật bị hồng/magenta | Material dùng shader không tương thích URP. Dùng Material URP/Lit, hoặc dùng hàm chuyển trong builder của nhóm |
| *Missing script* / *Missing prefab* | File bị xoá hoặc đổi chỗ ngoài Unity. Kéo lại đúng file hoặc khôi phục bằng Git |
| Người chơi đi xuyên vật | Vật thiếu Collider. Thêm Mesh Collider hoặc Box Collider |
| Người chơi kẹt/không bước lên được | Vật cao hơn 0,25 m (giới hạn bậc của nhân vật) |
| Sửa gì rồi Play xong mất sạch | Bạn sửa lúc đang Play. Thoát Play rồi làm lại |
| NPC/khách không đi được | Chưa có NavMesh hoặc bị vật chắn. Với khách, hệ thống tự dựng lại NavMesh khi vào Play |
| Mở scene báo *Scene has been modified* | Bấm Save nếu muốn giữ, Don't Save nếu không |

---

## 8. Lộ trình làm tiếp (gợi ý)

1. Làm trong Blender các vật còn thiếu: đèn đường, trạm xe buýt, băng ghế, biển hiệu quán, 2–3 xe con đơn giản.
2. Xuất FBX vào `Assets/_Game/Models/Neighborhood/`, lưu prefab vào `Assets/_Game/Prefabs/`.
3. Đặt chúng vào nhóm riêng ngoài `TOWN / Street grid`.
4. Làm tiếp **chuyển động**: xe chạy theo đường, người đi bộ trên vỉa hè, khách đi từ phố vào quán.
