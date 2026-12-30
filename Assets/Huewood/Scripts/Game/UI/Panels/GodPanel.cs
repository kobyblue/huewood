using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Bảng God để thử game nhanh. Chỉ có trong Unity Editor và bản Development Build, người chơi thật không mở được.
    // Thêm nút mới: thêm một dòng Row(...) rồi các Button(...) trong Draw.
    public class GodPanel : GamePanel
    {
        const float PanelWidth = 470f, LabelWidth = 92f, RowHeight = 30f;

        GuiKit gui;
        Rect panel, cell;
        static bool second;   // đang xem trang chương 2

        public static bool Available { get { return Debug.isDebugBuild; } }

        // Để lời nhắn không che các nút
        public override bool HoldsMessages { get { return true; } }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.God) Cancel(game); }

        // Bắt đầu một dòng gồm count nút bằng nhau
        void Row(string label, int count)
        {
            float y = cell.y + RowHeight;
            GUI.Label(new Rect(panel.x + 16f, y + 3f, LabelWidth, 22f), label, gui.Bold);
            float all = PanelWidth - LabelWidth - 32f;
            cell = new Rect(panel.x + 16f + LabelWidth, y, all / count, RowHeight);
        }

        // on = đang bật
        bool Button(string label, bool on = false)
        {
            var r = new Rect(cell.x + 2f, cell.y + 2f, cell.width - 4f, 26f);
            cell.x += cell.width;
            if (on) gui.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), GuiKit.Orange);
            return gui.Button(r, label);
        }

        public override void Draw(GameController game, GuiKit kit, ArtLibrary art)
        {
            var s = game.Session;
            gui = kit;
            panel = new Rect(12f, 8f, PanelWidth, 460f);
            gui.Box(panel);
            int minutes = (int)s.Clock.Minutes;
            GUI.Label(new Rect(panel.x + 16f, panel.y + 8f, 340f, 24f), "God: ngày " + s.Clock.Day + ", " + (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00")
                + ", " + s.Inventory.Money.ToString("N0") + " xu, sức " + s.Energy.Current, gui.Bold);
            if (gui.Button(new Rect(panel.x + PanelWidth - 106f, panel.y + 8f, 90f, 26f), "Đóng (F1)")) { Cancel(game); return; }
            if (gui.Button(new Rect(panel.x + PanelWidth - 180f, panel.yMax - 32f, 164f, 26f), second ? "Trang 1: chung" : "Trang 2: chương 2")) { second = !second; return; }
            cell.y = panel.y + 8f;
            if (second) { DrawVillage(game, s); return; }

            Row("Giờ", 6);
            foreach (int hour in new[] { 6, 12, 18, 22 }) if (Button(hour + "h")) s.Clock.SetHour(hour);
            if (Button("-1h")) s.Clock.SetHour(s.Clock.Hour - 1f);
            if (Button("+1h")) s.Clock.SetHour(s.Clock.Hour + 1f);

            Row("Tốc độ giờ", 4);
            foreach (int speed in new[] { 0, 1, 5, 20 }) if (Button(speed == 0 ? "Dừng" : "x" + speed, s.Clock.Speed == speed)) s.Clock.Speed = speed;

            Row("Sang ngày", 3);
            foreach (int days in new[] { 1, 3, 7 }) if (Button("+" + days + " ngày")) s.God.SkipDays(days);

            Row("Thời tiết", 2);
            if (Button("Nắng", s.Weather.Current == WeatherKind.Clear)) s.Weather.Set(WeatherKind.Clear);
            if (Button("Mưa", s.Weather.Current == WeatherKind.Rain)) s.Weather.Set(WeatherKind.Rain);

            Row("Độ khó", s.Db.Difficulties.Count);
            foreach (var d in s.Db.Difficulties) if (Button(d.name, s.Difficulty.Current == d)) s.SetDifficulty(d.id);

            Row("Tiền", 3);
            if (Button("+100")) s.Inventory.AddMoney(100);
            if (Button("+1000")) s.Inventory.AddMoney(1000);
            if (Button("Về 0")) s.Inventory.AddMoney(-s.Inventory.Money);

            Row("Năng lượng", 3);
            if (Button("Hồi đầy")) s.Energy.Refill();
            if (Button("Còn 10")) s.God.SetEnergy(10);
            if (Button("Không tốn", s.Energy.Free)) s.Energy.Free = !s.Energy.Free;

            Row("Thêm đồ", 4);
            if (Button("10 hạt")) s.God.Give(ItemCategory.Seed, 10);
            if (Button("20 vật liệu")) s.God.Give(ItemCategory.Material, 20);
            if (Button("10 củ quả")) s.God.Give(ItemCategory.Produce, 10);
            if (Button("5 đồ dựng")) s.God.Give(ItemCategory.Building, 5);

            Row("Ruộng", 2);
            if (Button("Tưới hết")) s.God.WaterAll();
            if (Button("Chín hết")) s.God.RipenAll();

            Row("Màu rừng", 4);
            foreach (int percent in new[] { 0, 50, 90, 100 }) if (Button(percent + "%")) s.God.SetColor(percent / 100f);

            Row("Thú phá", 1);
            if (Button("Đêm nay thú tới ruộng")) s.God.RaidTonight();

            Row("Đi lại", 3);
            foreach (int boost in new[] { 1, 2, 4 }) if (Button("x" + boost, s.Player.SpeedBoost == boost)) s.Player.SpeedBoost = boost;

            Row("Nhiệm vụ", 1);
            var quest = s.Quests.Active.OrderBy(q => q.side).ThenBy(q => q.order).FirstOrDefault();
            if (quest == null) GUI.Label(new Rect(cell.x + 4f, cell.y + 5f, cell.width, 20f), "Không có việc nào. Đóng bảng để xem cảnh tiếp theo, hoặc sang ngày.", gui.Small);
            else if (Button("Làm xong: " + quest.name)) s.God.Finish(quest);

            GUI.Label(new Rect(panel.x + 16f, panel.yMax - 28f, 260f, 20f),
                "Đang chạy " + Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.smoothDeltaTime)) + " fps, khóa ở " + GameSettings.MaxFps, gui.Small);
        }

        void DrawVillage(GameController game, GameSession s)
        {
            Row("Đi tới", 1);
            if (Button(s.Story.Has(StoryFlags.ChapterTwoStart) ? "Đang ở chương 2" : "Tới Chương 2 (xong hết chương 1)") && game.HasStarted) s.God.SkipChapterOne();

            Row("Mùa", Seasons.Count);
            for (int i = 0; i < Seasons.Count; i++) if (Button(Seasons.Name((Season)i), s.Clock.Season == (Season)i) && s.Clock.Season != (Season)i) s.God.JumpTo((Season)i);

            Row("Giờ", 2);
            if (Button("18h45, sắp tối")) s.Clock.SetHour(18.75f);
            if (Button("19h, sảnh mở")) s.Clock.SetHour(19f);

            Row("Dân làng", 2);
            if (Button("Ai cũng lên 1 cấp")) s.God.LevelUp();
            if (Button("Tủ +20 phần ăn")) s.God.FeedVillage();

            Row("Thêm đồ", 3);
            if (Button("5 món ăn")) s.God.Give(ItemCategory.Food, 5);
            if (Button("3 quà")) s.God.Give(ItemCategory.Gift, 3);
            if (Button("Mọc đồ nhặt")) s.God.GrowForage();

            Row("Vé may mắn", 3);
            if (Button("+1 vé")) s.God.AddTickets(1);
            if (Button("+20 vé")) s.God.AddTickets(20);
            if (Button("+10 mảnh")) s.God.AddShards(10);

            Row("Mèo", 1);
            if (Button("Đơn hằng tuần mới")) s.God.NewOrders();

            Row("Nhiệm vụ", 1);
            var quest = s.Quests.Active.OrderBy(q => q.side).ThenBy(q => q.order).FirstOrDefault();
            if (quest == null) GUI.Label(new Rect(cell.x + 4f, cell.y + 5f, cell.width, 20f), "Không có việc nào. Đóng bảng để xem cảnh, hoặc sang ngày.", gui.Small);
            else if (Button("Làm xong: " + quest.name)) s.God.Finish(quest);

            Row("Sang ngày", 3);
            foreach (int days in new[] { 1, 3, 7 }) if (Button("+" + days + " ngày")) s.God.SkipDays(days);
        }
    }
}
