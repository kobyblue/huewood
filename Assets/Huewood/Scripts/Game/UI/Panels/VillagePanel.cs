using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Sổ làng: giao việc cho từng người và bỏ đồ ăn vào tủ chung
    public class VillagePanel : GamePanel
    {
        const float RowHeight = 62f;

        bool pantry;
        Vector2 mineScroll, pantryScroll;

        public VillagePanel(bool pantry = false) { this.pantry = pantry; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Village || input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(740f, 470f, "Sổ làng");
            if (gui.Button(new Rect(r.x + 476f, r.y + 14f, 114f, 28f), "Việc làm", pantry)) pantry = false;
            if (gui.Button(new Rect(r.x + 596f, r.y + 14f, 120f, 28f), "Tủ đồ ăn", !pantry)) pantry = true;
            int people = s.Villagers.Met.Count(v => s.Villagers.HasHome(v.id)), portions = s.Meals.Portions;
            GUI.Label(new Rect(r.x + 130f, r.y + 21f, 340f, 20f), "Tủ còn " + portions + " phần ăn, mỗi sáng làng cần " + people + " phần.", portions < people ? gui.Warning : gui.Small);
            if (pantry) DrawPantry(r, s, gui, art);
            else DrawJobs(r, s, gui, art);
            if (gui.Button(new Rect(r.x + 290f, r.yMax - 48f, 160f, 34f), "Đóng")) game.Ui.Close();
        }

        // ---------- Việc làm ----------

        void DrawJobs(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
            float y = r.y + 54f;
            foreach (var who in s.Villagers.Met.Where(v => s.Villagers.HasHome(v.id)))
            {
                DrawWorker(new Rect(r.x + 24f, y, 692f, RowHeight - 6f), who, s, gui, art);
                y += RowHeight;
            }
            var report = s.Work.Report;
            GUI.Label(new Rect(r.x + 24f, r.y + 368f, 692f, 50f), report.Count == 0 ? "Việc giao hôm nay thì sáng mai có kết quả. Bãi cá mở khi tới được Hồ Gương." : "Đêm qua: " + string.Join("; ", report) + ".", gui.Small);
        }

        static void DrawWorker(Rect row, VillagerDef who, GameSession s, GuiKit gui, ArtLibrary art)
        {
            var now = s.Work.WorkOf(who.id);
            gui.Fill(row, GuiKit.PaperDark);
            gui.Portrait(new Rect(row.x + 6f, row.y + 4f, 40f, 48f), art.Villager(who.id, s.Villagers.Wearing(who.id))[0, 0]);
            GUI.Label(new Rect(row.x + 52f, row.y + 4f, 130f, 20f), who.name + ", cấp " + s.Villagers.Level(who.id), gui.Bold);
            string problem = Problem(who, s);
            GUI.Label(new Rect(row.x + 52f, row.y + 25f, 128f, 30f), problem ?? Effect(who, now, s), problem != null ? gui.Warning : gui.Small);

            var jobs = new List<WorkKind> { WorkKind.None, WorkKind.Fields, WorkKind.Minerals, WorkKind.Hunting, WorkKind.Fishing };
            if (who.job >= WorkKind.Construction) jobs.Add(who.job);
            float w = 504f / 6f;
            for (int i = 0; i < jobs.Count; i++)
            {
                var kind = jobs[i];
                var b = new Rect(row.x + 184f + i * w, row.y + 4f, w - 4f, 26f);
                if (kind == now) gui.Fill(new Rect(b.x - 2f, b.y - 2f, b.width + 4f, b.height + 4f), GuiKit.Orange);
                if (gui.Button(b, Short(kind) + (kind == who.job ? " *" : ""), s.Work.WhyNot(who.id, kind) == null) && kind != now) s.Work.Assign(who.id, kind, s.Work.TripDays(who.id));
            }
            if (now != WorkKind.Hunting) { GUI.Label(new Rect(row.x + 184f, row.y + 35f, 490f, 18f), now == who.job ? "Đúng nghề: làm mỗi ngày sẽ lên cấp." : "Dấu * là đúng nghề, làm thì lên cấp.", gui.Small); return; }
            GUI.Label(new Rect(row.x + 184f, row.y + 35f, 100f, 18f), "Đi mấy ngày:", gui.Small);
            for (int days = 1; days <= WorkSystem.MaxTrip; days++)
            {
                var b = new Rect(row.x + 268f + (days - 1) * 140f, row.y + 33f, 134f, 20f);
                if (s.Work.TripDays(who.id) == days) gui.Fill(new Rect(b.x - 2f, b.y - 2f, b.width + 4f, b.height + 4f), GuiKit.Orange);
                if (gui.Button(b, days + " ngày: " + s.Work.HuntChance(who.id, days) + "%", s.Work.WhyNot(who.id, now) == null)) s.Work.Assign(who.id, now, days);
            }
        }

        static string Problem(VillagerDef who, GameSession s)
        {
            if (s.Villagers.IsSick(who.id)) return "Đang ốm";
            if (s.Work.NightsUntilBack(who.id) > 0) return "Đi săn, " + s.Work.NightsUntilBack(who.id) + " đêm nữa về";
            if (s.Villagers.IsHungry(who.id)) return "Thiếu phần ăn, nghỉ làm";
            return s.Work.IsResting(who.id) ? "Nghỉ sau chuyến săn" : null;
        }

        static string Effect(VillagerDef who, WorkKind now, GameSession s) { return now == WorkKind.None ? "Đang nghỉ ngơi" : "Hiệu suất " + s.Villagers.Efficiency(who.id, s.Clock.Day) + "%"; }

        static string Short(WorkKind kind)
        {
            switch (kind)
            {
                case WorkKind.None: return "Nghỉ";
                case WorkKind.Fields: return "Ruộng";
                case WorkKind.Minerals: return "Đá";
                case WorkKind.Hunting: return "Săn";
                case WorkKind.Fishing: return "Cá";
                case WorkKind.Construction: return "Mộc";
                case WorkKind.Kitchen: return "Bếp";
                default: return "Thuốc";
            }
        }

        // ---------- Tủ đồ ăn ----------

        void DrawPantry(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
            var mine = s.Inventory.Items.Where(i => s.Meals.IsVillagerFood(s.Db.Item(i.id))).ToList();
            mineScroll = ChestPanel.DrawList(new Rect(r.x + 24f, r.y + 56f, 316f, 310f), mineScroll, "Đồ ăn trong túi bạn", mine, "Bỏ hết", (id, n) => s.Meals.Store(s.Db.Item(id), n), s, gui, art);
            pantryScroll = ChestPanel.DrawList(new Rect(r.x + 382f, r.y + 56f, 316f, 310f), pantryScroll, "Tủ của làng", s.Meals.Pantry.ToList(), "Lấy hết", (id, n) => s.Meals.TakeBack(s.Db.Item(id), n), s, gui, art);
            GUI.Label(new Rect(r.x + 24f, r.y + 376f, 692f, 40f), "Mỗi sáng mỗi người ăn một phần, món rẻ ăn trước. Thiếu phần thì người đó nghỉ làm, bỏ thêm đồ ăn vào là làm lại ngay.", gui.Small);
        }
    }
}
