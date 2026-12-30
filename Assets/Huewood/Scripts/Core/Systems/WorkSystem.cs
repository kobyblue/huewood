using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Giao việc cho dân làng. Kết quả tính khi sang ngày, theo hiệu suất của cấp nghề.
    // Thiếu ăn thì nghỉ làm hôm đó, không ai bỏ đi.
    public class WorkSystem
    {
        public const int MaxTrip = 3;
        const int LongTripRisk = 10;                       // mỗi ngày đi thêm thì khó thành công hơn
        static readonly int[] TripLoot = { 100, 240, 420 }; // nhưng mang về được nhiều hơn, tính bằng phần trăm

        readonly GameState state;
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly ClockSystem clock;
        readonly FarmingSystem farming;
        readonly InventorySystem inventory;
        readonly BuildingSystem buildings;
        readonly VillagerSystem villagers;
        readonly MealSystem meals;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;

        public WorkSystem(GameState state, GameDatabase db, WorldSystem world, ClockSystem clock, FarmingSystem farming, InventorySystem inventory,
            BuildingSystem buildings, VillagerSystem villagers, MealSystem meals, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.world = world;
            this.clock = clock;
            this.farming = farming;
            this.inventory = inventory;
            this.buildings = buildings;
            this.villagers = villagers;
            this.meals = meals;
            this.story = story;
            this.events = events;
            this.rng = rng;
            events.Subscribe<DayStarted>(e => StartDay(e.Day));
            events.Subscribe<FlagSet>(e => { if (e.Flag == StoryFlags.VillageOpen) state.village.openDay = clock.Day; });
            events.Subscribe<FlagSet>(e => { if (e.Flag == StoryFlags.FinnSick || e.Flag == "open_c2_8") ComeHome(); });
        }

        public bool IsOpen { get { return story.Has(StoryFlags.VillageOpen); } }

        public WorkKind WorkOf(string id) { return villagers.StateOf(id).work; }
        public int TripDays(string id) { return Math.Max(1, villagers.StateOf(id).tripDays); }
        public int NightsUntilBack(string id) { return villagers.StateOf(id).tripLeft; }
        public bool IsResting(string id) { return villagers.StateOf(id).resting; }
        public IReadOnlyList<string> Report { get { return state.village.report; } }

        public static string NameOf(WorkKind kind)
        {
            switch (kind)
            {
                case WorkKind.Fields: return "Cánh đồng";
                case WorkKind.Fishing: return "Bãi cá";
                case WorkKind.Minerals: return "Khu khoáng sản";
                case WorkKind.Hunting: return "Khu săn";
                case WorkKind.Construction: return "Công trình";
                case WorkKind.Kitchen: return "Bếp";
                case WorkKind.HerbTent: return "Lều thuốc";
                default: return "Nghỉ ngơi";
            }
        }

        // Lý do không giao được, null = được
        public string WhyNot(string id, WorkKind kind)
        {
            if (!IsOpen) return "Chưa tới lúc giao việc.";
            if (kind == WorkKind.Fishing) return "Chưa có hồ. Cây cầu tới Hồ Gương còn gãy.";
            if (kind >= WorkKind.Construction && db.Villager(id).job != kind) return "Việc này cần đúng nghề.";
            if (villagers.IsAway(id)) return db.Villager(id).name + " đang đi săn, chưa về.";
            return null;
        }

        public bool Assign(string id, WorkKind kind, int tripDays = 1)
        {
            string problem = WhyNot(id, kind);
            if (problem != null) return events.Fail(problem);
            var v = villagers.StateOf(id);
            v.work = kind;
            v.tripDays = Math.Max(1, Math.Min(MaxTrip, tripDays));
            events.Play(Sound.Stamp);
            events.Publish(new VillageChanged());
            return true;
        }

        // Cốt truyện cần mọi người ở nhà
        bool StayClose { get { return story.Has("open_c2_8") && !story.Has(StoryFlags.ChapterTwoDone); } }

        void ComeHome()
        {
            foreach (var v in state.villagers) v.tripLeft = 0;
        }

        // Phần trăm thành công của một chuyến săn
        public int HuntChance(string id, int days) { return villagers.Efficiency(id, clock.Day) - (days - 1) * LongTripRisk; }

        void StartDay(int day)
        {
            // Vừa mở sáng nay thì để người chơi có một ngày chuẩn bị đồ ăn
            if (!IsOpen || state.village.openDay == day) return;
            state.village.report.Clear();
            foreach (var v in villagers.Housed.ToList())
            {
                bool rested = v.resting;
                v.resting = false;
                if (v.work == WorkKind.None || v.hungry || rested || villagers.IsSick(v.id)) continue;
                string result = Work(v, villagers.Efficiency(v.id, day - 1));
                if (result == null) continue;
                state.village.report.Add(db.Villager(v.id).name + ": " + result);
                if (v.work == db.Villager(v.id).job) villagers.AddJob(v.work, VillagerSystem.JobDayPoints);
                story.Add(StoryCounters.WorkDone, 1);
            }
            if (state.village.report.Count > 0) events.Say("Việc đêm qua. " + string.Join("; ", state.village.report) + ".");
            meals.Breakfast();
            events.Publish(new VillageChanged());
        }

        static int Share(int full, int percent) { return Math.Max(1, (full * percent + 50) / 100); }

        // null = chưa có kết quả, vì còn đang đi săn
        string Work(VillagerState v, int percent)
        {
            var b = db.Balance;
            switch (v.work)
            {
                case WorkKind.Fields: return Fields(Share(b.fieldActions, percent));
                case WorkKind.Minerals: return Bring("stone", Share(b.stonePerDay, percent));
                case WorkKind.Hunting: return Hunt(v, percent);
                case WorkKind.Construction:
                    int repaired = buildings.RepairAll();
                    return Bring("wood", Share(b.woodPerDay, percent)) + (repaired > 0 ? ", sửa " + repaired + " đoạn rào" : "");
                case WorkKind.Kitchen:
                    int portions = Share(b.craftPerDay, percent);
                    meals.Cooked("grilled_mushroom", portions);
                    return "thêm " + portions + " phần ăn vào tủ";
                case WorkKind.HerbTent: return Bring("herb", Share(b.craftPerDay, percent));
                default: return null;
            }
        }

        string Bring(string itemId, int count)
        {
            inventory.Add(itemId, count);
            return "+" + count + " " + db.Item(itemId).name.ToLower();
        }

        // ---------- Cánh đồng ----------

        // Mỗi việc thu, gieo, tưới tính một lần. Ô gần Cây Mẹ làm trước.
        string Fields(int actions)
        {
            var r = world.Region;
            var tiles = Enumerable.Range(0, world.RegionState.tiles.Length).Where(i => world.RegionState.tiles[i].tilled)
                .OrderBy(i => { int dx = i % r.width - r.treeX, dy = i / r.width - r.treeY; return dx * dx + dy * dy; }).ToList();
            int harvested = 0, planted = 0, watered = 0;
            foreach (int i in tiles)
            {
                if (actions <= 0) break;
                int x = i % r.width, y = i / r.width;
                var t = world.RegionState.tiles[i];
                if (!farming.IsRipe(t)) continue;
                var crop = db.Crop(t.crop);
                farming.Harvest(x, y, true);
                harvested++;
                actions--;
                if (actions > 0 && string.IsNullOrEmpty(t.crop) && farming.Replant(crop, x, y)) { planted++; actions--; }
            }
            foreach (int i in tiles)
            {
                if (actions <= 0) break;
                var t = world.RegionState.tiles[i];
                if (t.watered || string.IsNullOrEmpty(t.crop) || farming.IsRipe(t)) continue;
                t.watered = true;
                world.NotifyChanged(i % r.width, i / r.width);
                watered++;
                actions--;
            }
            var done = new List<string>();
            if (harvested > 0) done.Add("thu " + harvested + " ô");
            if (planted > 0) done.Add("gieo lại " + planted + " ô");
            if (watered > 0) done.Add("tưới " + watered + " ô");
            return done.Count == 0 ? "ruộng không có việc" : string.Join(", ", done);
        }

        // ---------- Khu săn ----------

        // Chuyến 1 ngày đi về trong đêm. Chuyến dài thì vắng mặt mấy ngày, và lấy phần ăn mang theo từ tủ.
        string Hunt(VillagerState v, int percent)
        {
            int days = Math.Max(1, v.tripDays);
            if (v.tripLeft == 0)
            {
                if (days > 1 && !StayClose && meals.TakePortions(days - 1)) v.tripLeft = days;
                else { v.tripLeft = 1; days = 1; }
            }
            if (--v.tripLeft > 0) return null;
            if (rng.Next(100) >= percent - (days - 1) * LongTripRisk)
            {
                v.resting = true;
                return "đi săn về tay không, hôm nay nghỉ";
            }
            int loot = percent * TripLoot[days - 1] / 100;
            return Bring("meat", Share(db.Balance.meatPerDay, loot)) + ", " + Bring("hide", Share(db.Balance.hidePerDay, loot));
        }
    }
}
