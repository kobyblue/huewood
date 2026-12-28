# Huewood (Khu Rừng Vô Sắc)

Base code cho game nông trại 2D, Unity 2022.3 LTS, C#. Chơi được trọn vòng của bản chơi thử: trồng trọt, khai thác, cửa hàng của mèo, ngày đêm, hồi sinh màu, lưu game.

## Mở project

1. Unity Hub > **Add > Add project from disk**, chọn thư mục `Huewood`.
2. Project ghi bản 2022.3.62f1. Máy có bản mới hơn thì chọn bản đó và đồng ý nâng cấp.
3. Scene `Assets/Huewood/Scenes/Main` tự mở. Bấm **Play**.

Nếu scene chưa mở: menu **Huewood > Mở scene Main**. Nếu scene bị lỗi: **Huewood > Tạo lại scene Main**.

Lần đầu mở, Unity tạo thêm file `.meta` và `ProjectSettings`. Hãy commit chúng lên Git cùng với code.

## Cấu trúc

```
Assets/Huewood/
  Art/                  hình thật bạn thêm vào
  Resources/Data/       dữ liệu game, mỗi món một file (ScriptableObject)
  Scenes/Main.unity
  Scripts/
    Core/               luật chơi, không dùng Unity
      Content/          khuôn dữ liệu: vật phẩm, nông sản, nông cụ, tài nguyên, vùng, các con số chung
      State/            dữ liệu được lưu
      Events/           kênh báo tin giữa các hệ thống
      Systems/          mỗi hệ thống một file
      GameSession.cs    tạo và nối các hệ thống
    Game/               phần Unity: điều khiển, hình, âm thanh, giao diện, lưu file
    Editor/             menu Huewood, tự chỉnh thông số hình
  Tests/EditMode/       test tự động
```

Ba quy tắc giữ code gọn khi game lớn lên:

- **Luật chơi nằm trong Core.** Phần Game chỉ gọi luật và vẽ kết quả.
- **Nội dung là dữ liệu.** Giá, số ngày lớn, tên gọi nằm trong `Resources/Data`, không viết trong code.
- **Hệ thống báo tin qua `EventBus`.** Ví dụ `ClockSystem` phát `DayStarted`, còn `FarmingSystem` nghe để cho cây lớn.

## Cách làm các việc thường gặp

**Chỉnh giá, năng lượng, độ dài ngày:** bấm vào file trong `Resources/Data` và sửa trong Inspector. Các con số chung nằm ở `balance`.

**Thêm một loại cây** (không cần viết code):
1. Trong `Resources/Data/Items`, tạo hai file bằng **Create > Huewood > Vật phẩm**: hạt giống (có `buyPrice`) và nông sản (có `sellPrice`).
2. Trong `Resources/Data/Crops`, tạo file bằng **Create > Huewood > Nông sản**, điền `seedItemId` và `produceItemId` là id của hai file trên.
3. Chạy **Huewood > Kiểm tra dữ liệu**. Cây mới tự có trên thanh công cụ và trong cửa hàng.

**Thay hình tạm bằng hình thật:** chép hình vào `Assets/Huewood/Art`, rồi kéo vào ô `icon`, `stages` hoặc `variants` của file dữ liệu. Bản xám được tính tự động. Riêng nhân vật, mèo, Cây Mẹ, cỏ, hoa và đất thì thay trong `Game/Art/ArtLibrary.cs`.

**Thêm một bảng giao diện:** tạo lớp kế thừa `GamePanel` trong `Game/UI/Panels`, rồi gọi `Ui.Open(new BangCuaBan())`.

**Thêm một hệ thống:**
1. Khuôn dữ liệu (nếu có) vào `Core/Content`, thêm vào `GameDatabase` và `ContentCatalog`.
2. Dữ liệu cần lưu vào `Core/State/GameState.cs`.
3. Luật vào `Core/Systems`, tạo nó trong `GameSession`.
4. Viết test trong `Tests/EditMode`, rồi mới làm bảng giao diện.

**Đổi cấu trúc bản lưu:** thêm trường mới thì không cần làm gì. Đổi tên hoặc đổi ý nghĩa trường cũ thì tăng `GameState.CurrentVersion` và viết bước nâng cấp trong `SaveUpgrader`.

## Chương 1 nối vào đâu

Các mã theo file `Danh sach chuc nang.xlsx`. Những phần này **chưa làm**.

| Chức năng | Chỗ nối |
|---|---|
| CT-01, CT-02 Chế tạo, tự mở công thức | Thêm `RecipeDef` và `CraftingSystem`; nghe `ItemAdded` để mở công thức |
| CT-03, CT-06, CT-07 Rương, xây dựng, hàng rào | Thêm loại vật đặt được vào `TileState` |
| CT-04 Nâng cấp nông cụ | Đã có `ToolDef.level` và `ResourceNodeDef.requiredLevel`; cần lưu cấp nông cụ của người chơi |
| SH-07 Độ khó | Mỗi mức một file `balance`, thêm hệ số năng lượng và giá bán |
| DV-01, DV-02 Thú rừng | `AnimalSystem` nghe `DayStarted` để hẹn ngày và để lại dấu chân |
| TR-01 đến TR-04 Hội thoại, nhiệm vụ, mở đầu | Dùng `StorySystem` để nhớ lựa chọn; thay `IntroPanel` |
| DL-01 Willow | Nghe `CropHarvested` lần đầu; Rain Song nghe `DayStarted` |
| HT-05 Màn hình túi đồ | Một `GamePanel` đọc `Inventory` |

Giao diện đang vẽ bằng IMGUI và màu đang dùng hai lớp hình xám, màu chồng nhau. GDD định dùng Tilemap và shader. Có thể thay từng phần trong `Game/UI` và `Game/World` mà không động tới `Core`.

## Test và menu

- Test: **Window > General > Test Runner > EditMode > Run All**.
- Menu **Huewood**: mở scene, kiểm tra dữ liệu, mở thư mục bản lưu, xóa bản lưu.

## Xuất file .exe

**File > Build Settings** (Unity 6: **Build Profiles**), chọn Windows rồi bấm **Build**. Scene Main đã có sẵn trong danh sách.
