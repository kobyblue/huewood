using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Nói chuyện với một dân làng: câu trong ngày, cấp nghề, kỹ năng, quà, trang phục
    public class VillagerPanel : GamePanel
    {
        readonly VillagerDef who;
        readonly bool insideHall;
        readonly string reply;     // câu đáp vừa rồi, ví dụ sau khi nhận quà

        public VillagerPanel(VillagerDef who, bool insideHall = false, string reply = null)
        {
            this.who = who;
            this.insideHall = insideHall;
            this.reply = reply;
        }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) Cancel(game); }

        // Đang ngồi trong sảnh thì quay lại với mọi người
        public override void Cancel(GameController game)
        {
            if (insideHall && game.Session.Villagers.HallIsOpen) game.Ui.Open(new HallPanel());
            else game.Ui.Close();
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            bool home = s.Villagers.HasHome(who.id), village = s.Story.Has(StoryFlags.ChapterTwoStart);
            var r = gui.Window(560f, !home ? 220f : village ? 416f : 336f, who.name);
            GUI.Label(new Rect(r.x + 296f, r.y + 22f, 240f, 20f), who.title, gui.Count);
            gui.Fill(new Rect(r.x + 24f, r.y + 56f, 96f, 104f), GuiKit.PaperDark);
            gui.Portrait(new Rect(r.x + 30f, r.y + 60f, 84f, 96f), art.Villager(who.id, s.Villagers.Wearing(who.id))[0, 0]);
            GUI.Label(new Rect(r.x + 138f, r.y + 58f, 398f, 58f), "\"" + (reply ?? s.Villagers.DailyLine(who)) + "\"", gui.Text);
            if (!home)
            {
                GUI.Label(new Rect(r.x + 138f, r.y + 118f, 398f, 40f), "Đang đợi một căn nhà. Công thức nhà nhỏ có ở bàn chế tạo.", gui.Small);
                if (gui.Button(new Rect(r.x + 200f, r.yMax - 54f, 160f, 36f), "Tạm biệt")) Cancel(game);
                return;
            }
            GUI.Label(new Rect(r.x + 138f, r.y + 122f, 398f, 40f), who.passiveText, gui.Small);
            float y = r.y + 172f;
            if (village)
            {
                DrawLevel(new Rect(r.x + 24f, y, 512f, 30f), s, gui);
                y += 38f;
            }
            DrawSkill(new Rect(r.x + 24f, y, 512f, 90f), game, gui);
            if (village) DrawActions(new Rect(r.x + 24f, y + 98f, 512f, 34f), game, gui);
            if (gui.Button(new Rect(r.x + 200f, r.yMax - 48f, 160f, 34f), "Tạm biệt")) Cancel(game);
        }

        void DrawLevel(Rect r, GameSession s, GuiKit gui)
        {
            int level = s.Villagers.Level(who.id), left = s.Villagers.PointsToNext(who.id);
            GUI.Label(new Rect(r.x, r.y + 4f, 100f, 20f), "Cấp nghề " + level, gui.Bold);
            float done = VillagerSystem.LevelProgress(s.Villagers.Points(who.id));
            gui.Bar(new Rect(r.x + 104f, r.y + 4f, 196f, 20f), done, GuiKit.Green, left == 0 ? "Cao nhất" : "Còn " + left + " điểm");
            GUI.Label(new Rect(r.x + 312f, r.y + 6f, 200f, 20f), "Thân thiết " + s.Villagers.Affinity(who.id) + ",  làm việc " + s.Villagers.Efficiency(who.id, s.Clock.Day) + "%", gui.Small);
        }

        void DrawSkill(Rect r, GameController game, GuiKit gui)
        {
            var s = game.Session;
            gui.Fill(r, GuiKit.PaperDark);
            string problem = s.Villagers.WhyNoSkill(who.id);
            GUI.Label(new Rect(r.x + 12f, r.y + 7f, 340f, 20f), who.activeName, gui.Bold);
            GUI.Label(new Rect(r.x + 12f, r.y + 29f, 350f, 34f), who.activeText, gui.Small);
            GUI.Label(new Rect(r.x + 12f, r.y + 66f, 350f, 18f), problem ?? "Còn " + s.Villagers.UsesLeft(who.id) + " lần hôm nay", gui.Small);
            if (gui.Button(new Rect(r.x + 374f, r.y + 27f, 126f, 36f), "Nhờ giúp", problem == null)) game.AskForSkill(who);
        }

        void DrawActions(Rect r, GameController game, GuiKit gui)
        {
            var s = game.Session;
            float w = (r.width - 24f) / 4f;
            if (gui.Button(new Rect(r.x, r.y, w, r.height), s.Villagers.GiftedToday(who.id) ? "Đã tặng quà" : "Tặng quà", !s.Villagers.GiftedToday(who.id))) game.Ui.Open(new GiftPanel(who, insideHall));
            if (gui.Button(new Rect(r.x + w + 8f, r.y, w, r.height), "Giao việc", s.Work.IsOpen)) game.Ui.Open(new VillagePanel());
            var clothes = s.Gacha.CostumesOf(who.id).ToList();
            string wearing = s.Villagers.Wearing(who.id);
            if (gui.Button(new Rect(r.x + 2f * (w + 8f), r.y, w, r.height), clothes.Count == 0 ? "Chưa có đồ mới" : wearing != null ? "Mặc đồ thường" : "Thay trang phục", clothes.Count > 0)) s.Villagers.Wear(who.id, NextCostume(clothes, wearing));
            if (gui.Button(new Rect(r.x + 3f * (w + 8f), r.y, w, r.height), "Chơi cờ ca rô", s.Villagers.AtHall.Contains(who))) game.Ui.Open(new CaroPanel(who));
        }

        // Lần lượt từng bộ, rồi về đồ thường
        static string NextCostume(List<CostumeDef> clothes, string wearing)
        {
            int next = clothes.FindIndex(c => c.id == wearing) + 1;
            return next < clothes.Count ? clothes[next].id : null;
        }
    }
}
