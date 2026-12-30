# Huewood (Khu Rừng Vô Sắc)

Base code cho game nông trại 2D, Unity 2022.3 LTS, C#. Chơi được từ đoạn mở đầu 21 giờ tới hết Chương 2: trồng trọt theo mùa, chế tạo, nấu ăn, xây dựng, thú rừng, nhiệm vụ, làng 5 người và sảnh chung.

## Mở project

1. Unity Hub > **Add > Add project from disk**, chọn thư mục `Huewood`.
2. Project ghi bản 2022.3.62f1. Máy có bản mới hơn thì chọn bản đó và đồng ý nâng cấp.
3. Scene `Assets/Huewood/Scenes/Main` tự mở. Bấm **Play**.

Nếu scene chưa mở: menu **Huewood > Mở scene Main**. Nếu scene bị lỗi: **Huewood > Tạo lại scene Main**.

Lần đầu mở, Unity tạo thêm file `.meta` và `ProjectSettings`. Hãy commit chúng lên Git cùng với code.

## Phím

| Phím | Việc |
|---|---|
| WASD, mũi tên | Đi lại |
| 1 đến 9, lăn chuột | Chọn nông cụ, hạt giống, công trình |
| Chuột trái, phím cách | Dùng lên ô được khoanh |
| Cúp | Đập đá, hoặc phá ô đã cuốc về đất thường (ô đang có cây thì giữ nguyên) |
| Q | Chọn dạng cho nông cụ vạn năng (mức dễ), rồi bấm 1 đến 5 |
| E | Nói chuyện, xem, mở rương, ngủ |
| I hoặc Tab, C, J, V | Túi đồ, chế tạo, sổ nhiệm vụ, sổ làng (giao việc, đồ ăn) |
| F1 | Bảng God để thử game: giờ, ngày, thời tiết, tiền, đồ, nhiệm vụ... Chỉ có trong Unity Editor và Development Build |
| Esc | Tạm dừng, hoặc thôi dời công trình |

Phím chữ và phím cách đổi được trong **Cài đặt > Phím điều khiển**. Danh sách phím nằm ở `Game/KeyMap.cs`, code khác luôn hỏi `KeyMap.Get(...)` chứ không viết thẳng phím.

**Muốn xem nhanh Chương 2:** chơi mới, bấm F1, bấm **Trang 2: chương 2**, rồi bấm **Tới Chương 2**.

## Cấu trúc

```
Assets/Huewood/
  Art/                  hình thật bạn thêm vào
  Resources/Data/       dữ liệu game, mỗi món một file (ScriptableObject)
    Dialogue/           lời thoại, file .txt
  Scenes/Main.unity
  Scripts/
    Core/               luật chơi, không dùng Unity
      Content/          khuôn dữ liệu: vật phẩm, công thức, công trình, dân làng, thú, nhiệm vụ, độ khó...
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
2. Trong `Resources/Data/Crops`, tạo file bằng **Create > Huewood > Nông sản**, điền `seedItemId` và `produceItemId` là id của hai file trên, rồi đánh dấu các mùa trồng được. `regrowDays` lớn hơn 0 thì thu xong cây lại ra quả.
3. Chạy **Huewood > Kiểm tra dữ liệu**. Cây mới tự có trên thanh công cụ và trong cửa hàng.

**Thay hình tạm bằng hình thật:** chép hình vào `Assets/Huewood/Art`, rồi kéo vào ô `icon`, `stages` hoặc `variants` của file dữ liệu. Bản xám được tính tự động. Công trình, dân làng và thú thì kéo vào ô `sprite`. Trang phục thì đổi màu trong `Data/Costumes`. Riêng nhân vật chính, mèo, Cây Mẹ, cỏ, hoa, đất và đoạn mở đầu thì thay trong `Game/Art/ArtLibrary.cs` và `ProloguePanel.cs`.

**Thêm một bảng giao diện:** tạo lớp kế thừa `GamePanel` trong `Game/UI/Panels`, rồi gọi `Ui.Open(new BangCuaBan())`.

**Thêm một hệ thống:**
1. Khuôn dữ liệu (nếu có) vào `Core/Content`, thêm vào `GameDatabase` và `ContentCatalog`.
2. Dữ liệu cần lưu vào `Core/State/GameState.cs`.
3. Luật vào `Core/Systems`, tạo nó trong `GameSession`.
4. Viết test trong `Tests/EditMode`, rồi mới làm bảng giao diện.

**Đổi cấu trúc bản lưu:** thêm trường mới thì không cần làm gì. Đổi tên hoặc đổi ý nghĩa trường cũ thì tăng `GameState.CurrentVersion` và viết bước nâng cấp trong `SaveUpgrader`.

## Viết hội thoại

Lời thoại nằm trong `Resources/Data/Dialogue`, sửa bằng Notepad cũng được. Lưu file dạng UTF-8.

```
=== ten_canh                       tên cảnh, không trùng nhau
when: done_c1_3, !crops_eaten      tự diễn khi đủ điều kiện (! = chưa có)
Willow: Màu xanh kia là của bạn sao?
? Tôi mới trồng thử thôi.          lựa chọn
    Willow: Mới thử mà cây đã chịu lớn.
? Bạn là ai?
    Willow: Willow.
[saved_child] Mèo: Câu này chỉ hiện nếu đã cứu đứa trẻ.
> meet willow                      lệnh: set <mốc>, give <món> <số>, take <món> <số>, meet <dân làng>
```

- `talk: cat` thay cho cảnh tự diễn: chỉ diễn khi nói chuyện với mèo. Có thể kèm `when:`.
- `hint: yes`: câu nhắc nhỏ ở góc màn hình, không dừng game.
- Người nói tên `Dẫn truyện` và `Hệ thống` thì không hiện hình.
- Nói chuyện trong sảnh thì dùng `talk: hall`.
- Mốc của Chương 2: `chapter2_start`, `chapter2_done`, `season_<mùa>`, `<dân làng>_level<cấp>`, `<dân làng>_healed`, `served_<món>`.
- Các mốc có sẵn: `open_<nhiệm vụ>`, `done_<nhiệm vụ>`, `met_<dân làng>`, `<dân làng>_home`, `got_<món>`, `made_<công thức>`, `built_<công trình>`, `seen_<cảnh>`, và các mốc trong `StoryFlags`. Điều kiện `item:wood:5` = đang có 5 gỗ.

Viết sai thì game báo tên file và số dòng khi bấm Play, hoặc khi chạy **Huewood > Kiểm tra dữ liệu**.

**Thêm một nhiệm vụ, công thức, công trình, dân làng, con thú:** tạo file bằng menu **Create > Huewood** trong thư mục cùng loại, rồi xem một file có sẵn để điền theo.

## Chương 1 nằm ở đâu

Các mã theo file `Danh sach chuc nang.xlsx`.

| Chức năng | Luật | Giao diện |
|---|---|---|
| CT-01, CT-02, CT-04 Chế tạo, mở công thức, nâng cấp nông cụ | `CraftingSystem`, `ToolSystem` | `CraftPanel` |
| CT-03, CT-06, CT-07, CT-08 Rương, xây dựng, hàng rào, nhà | `BuildingSystem` | `ChestPanel`, `BuildingPanel` |
| Đá mọc lại, 3 ngày thêm 3 tảng | `RockSystem`, số ở `Regions/first_forest` | |
| TR-01 Hội thoại | `DialogueParser`, `DialogueRunner` | `DialogueBox`, `DialoguePanel` |
| TR-02 Nhiệm vụ | `QuestSystem` | `QuestPanel`, `Hud` |
| TR-03 đến TR-05 Mở đầu, cảnh theo cốt truyện | `Prologue`, `StoryDirector` | `ProloguePanel` |
| DL-01, DL-02, DL-10 Willow, Finn, kỹ năng | `VillagerSystem` | `VillagerPanel` |
| DV-01 đến DV-03 Thú rừng, phá ruộng, săn | `AnimalSystem` | `WorldView` |
| HT-05, HT-08 Túi đồ, màn hình chính, cài đặt | `InventorySystem` | `BagPanel`, `TitlePanel`, `SettingsPanel` |
| SH-07 Độ khó | `DifficultySystem` | `DifficultyPanel` |

Chưa có hàng rào sắt (CT-07), vì sắt tới Chương 3 mới có.

## Chương 2 nằm ở đâu

| Chức năng | Luật | Giao diện |
|---|---|---|
| TT-07, TT-08 10 nông sản, cây ra quả nhiều lần | `FarmingSystem`, số ở `Data/Crops` | |
| SH-05 4 mùa, mỗi mùa 28 ngày | `Season`, `ClockSystem` | `ArtLibrary`, `Hud` |
| SH-06 Nấu ăn | `CraftingSystem`, `MealSystem` | `CraftPanel` mở từ bếp |
| CH-04, CH-05 Hàng mới, đơn đặt hàng tuần | `ShopSystem`, `OrderSystem` | `ShopPanel` |
| CT-09, MG-01 Sảnh chung, cờ ca rô | `BuildingSystem`, `CaroGame` | `HallPanel`, `CaroPanel` |
| DL-03 đến DL-05 Oliver, Rosie, Hazel | `VillagerSystem`, `ForageSystem` | `VillagerPanel`, `TransmutePanel` |
| DL-11, DL-13 Giao việc, phần ăn | `WorkSystem`, `MealSystem` | `VillagePanel` |
| DL-12, DL-14 Cấp nghề, thân thiết, quà | `VillagerSystem` | `VillagerPanel`, `GiftPanel` |
| GC-01 đến GC-04 Vé may mắn, mảnh sao, trang phục, đồ trang trí | `GachaSystem`, `DecorSystem`, số ở `Data/Gacha`, `Data/Costumes` | `ShopPanel`, `VillagerPanel` |
| TR-06, TR-11 Cốt truyện, chuyện riêng | `StoryDirector`, `Dialogue/chuong2_*.txt` | `DialoguePanel` |
| HT-06 3 ô lưu | `SaveService` | `SlotPanel` |
| HT-07 Âm lượng, độ phân giải, đổi phím | `GameSettings`, `KeyMap` | `SettingsPanel`, `KeysPanel` |
| HT-09 Nhạc nền theo mùa | `Music` (tạo bằng code) | |

Bãi cá đã có trong bảng giao việc nhưng còn khóa tới Chương 3.

Ô lưu 1 dùng lại file `huewood_save.json` cũ, nên bản lưu từ Chương 1 chơi tiếp được sang Chương 2.

Giao diện đang vẽ bằng IMGUI và màu đang dùng hai lớp hình xám, màu chồng nhau. GDD định dùng Tilemap và shader. Có thể thay từng phần trong `Game/UI` và `Game/World` mà không động tới `Core`.

## Test và menu

- Test: **Window > General > Test Runner > EditMode > Run All**.
- Menu **Huewood**: mở scene, kiểm tra dữ liệu, mở thư mục bản lưu, xóa bản lưu.

## Xuất file .exe

**File > Build Settings** (Unity 6: **Build Profiles**), chọn Windows rồi bấm **Build**. Scene Main đã có sẵn trong danh sách.
