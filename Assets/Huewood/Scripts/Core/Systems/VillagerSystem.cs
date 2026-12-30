using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Dân làng: gặp, có nhà, thân thiết, cấp nghề, kỹ năng nội tại và kỹ năng chủ động.
    // Giao việc xem WorkSystem, phần ăn xem MealSystem.
    public class VillagerSystem
    {
        const float TalkDistance = 1.6f, Wander = 2.2f, Speed = 1.2f;

        // Điểm cần có để lên cấp 2, 3, 4, 5. Điểm = làm đúng nghề + thân thiết.
        static readonly int[] LevelPoints = { 12, 30, 55, 90 };
        static readonly int[] LevelEfficiency = { 50, 60, 70, 80, 90 };
        public const int MaxLevel = 5, JobDayPoints = 3, FeastBonus = 10, TransmuteCost = 10;
        const int TalkPoints = 1, GiftPoints = 2, LikedPoints = 6, CaroPoints = 2, CaroPerDay = 3;

        readonly GameState state;
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly FarmingSystem farming;
        readonly InventorySystem inventory;
        readonly PlayerSystem player;
        readonly BuildingSystem buildings;
        readonly ClockSystem clock;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;
        readonly Dictionary<string, Walker> walkers = new Dictionary<string, Walker>();
        bool atHall;

        public VillagerSystem(GameState state, GameDatabase db, WorldSystem world, FarmingSystem farming, InventorySystem inventory,
            PlayerSystem player, BuildingSystem buildings, ClockSystem clock, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.world = world;
            this.farming = farming;
            this.inventory = inventory;
            this.player = player;
            this.buildings = buildings;
            this.clock = clock;
            this.story = story;
            this.events = events;
            this.rng = rng;
            events.Subscribe<BuildingsChanged>(_ => { FindHomes(); PlaceWalkers(); });
            events.Subscribe<DayStarted>(e => StartDay());
            PlaceWalkers();
        }

        VillagerState Find(string id) { return state.villagers.Find(v => v.id == id); }

        public IEnumerable<VillagerDef> Met { get { return db.Villagers.Where(v => Find(v.id) != null); } }

        public bool HasHome(string id) { var v = Find(id); return v != null && v.homeId > 0; }

        internal IEnumerable<VillagerState> Housed { get { return state.villagers.Where(v => v.homeId > 0); } }

        internal VillagerState StateOf(string id) { return Find(id); }

        // Đang đi săn, chưa về
        public bool IsAway(string id) { var v = Find(id); return v != null && (v.hunting || v.tripLeft > 0); }

        public bool IsHungry(string id) { var v = Find(id); return v != null && v.hungry; }

        // Finn sốt trong nhiệm vụ C2-5
        public bool IsSick(string id) { return id == "finn" && story.Has(StoryFlags.FinnSick) && !story.Has(StoryFlags.FinnCured); }

        // Đã nghe xong chuyện riêng của người này
        public bool IsHealed(string id) { return story.Has(id + "_healed"); }

        public bool AllHealed { get { return db.Villagers.All(v => IsHealed(v.id)); } }

        // Số ngày đã ở trong nhà, -1 = chưa có nhà
        public int DaysAtHome(string id) { return HasHome(id) ? state.clock.day - Find(id).homeDay : -1; }

        public void Meet(string id)
        {
            if (Find(id) != null) return;
            state.villagers.Add(new VillagerState { id = id });
            story.Set("met_" + id);
            FindHomes();
            PlaceWalkers();
        }

        // Ai tới trước thì được nhà trước, mỗi nhà một người
        void FindHomes()
        {
            foreach (var v in state.villagers)
            {
                if (v.homeId > 0) continue;
                var house = world.Buildings.FirstOrDefault(b => db.Building(b.id).kind == BuildingKind.House && b.nightsLeft == 0
                    && !state.villagers.Exists(o => o.homeId == b.uid));
                if (house == null) return;
                v.homeId = house.uid;
                v.homeDay = state.clock.day;
                story.Set(v.id + "_home");
            }
        }

        public VillagerDef Owner(BuildingState house)
        {
            var v = state.villagers.Find(o => o.homeId == house.uid);
            return v == null ? null : db.Villager(v.id);
        }

        // ---------- Đi lại ----------

        public Walker WalkerOf(string id) { return walkers[id]; }

        public BuildingState Hall { get { return world.Buildings.FirstOrDefault(b => db.Building(b.id).kind == BuildingKind.Hall && b.nightsLeft == 0); } }

        // Sảnh đã xong và đã tới giờ
        public bool HallIsOpen { get { return clock.IsEvening && Hall != null; } }

        // Những người đang ở sảnh
        public IEnumerable<VillagerDef> AtHall { get { return HallIsOpen ? Met.Where(v => HasHome(v.id) && !IsAway(v.id)) : new VillagerDef[0]; } }

        void Anchor(VillagerDef def, out float x, out float y)
        {
            if (HallIsOpen && HasHome(def.id))
            {
                // Đứng thành hàng trước sảnh, chừa lối vào ở giữa
                var hall = Hall;
                int place = Housed.ToList().FindIndex(v => v.id == def.id), side = place % 2 == 0 ? -1 : 1;
                int hx = hall.x + db.Building(hall.id).width / 2 + side * (1 + place / 2), hy = hall.y - 1 - place % 2, ax, ay;
                if (world.IsBlocked(hx, hy) && world.NearestFree(hx, hy, out ax, out ay)) { hx = ax; hy = ay; }
                x = hx + 0.5f;
                y = hy + 0.4f;
                return;
            }
            var home = world.RegionState.buildings.Find(b => b.uid == Find(def.id).homeId);
            int tx = home != null ? home.x + db.Building(home.id).width / 2 : world.Region.treeX + def.waitX;
            int ty = home != null ? home.y - 1 : world.Region.treeY + def.waitY;
            int fx, fy;
            if (world.IsBlocked(tx, ty) && world.NearestFree(tx, ty, out fx, out fy)) { tx = fx; ty = fy; }
            x = tx + 0.5f;
            y = ty + 0.4f;
        }

        void PlaceWalkers()
        {
            foreach (var def in Met)
            {
                Walker w;
                bool fresh = !walkers.TryGetValue(def.id, out w);
                if (fresh) walkers[def.id] = w = new Walker();
                float x, y;
                Anchor(def, out x, out y);
                float dx = x - w.X, dy = y - w.Y;
                bool stuck = world.IsBlocked((int)Math.Floor(w.X), (int)Math.Floor(w.Y));
                if (!fresh && !stuck && dx * dx + dy * dy < 25f) continue;
                w.X = x;
                w.Y = y;
            }
        }

        public void Tick(float dt)
        {
            if (atHall != HallIsOpen) { atHall = HallIsOpen; PlaceWalkers(); }
            foreach (var def in Met)
            {
                var w = walkers[def.id];
                if (player.Near(w.X, w.Y, TalkDistance)) { w.DirX = w.DirY = 0f; continue; } // đứng lại khi người chơi tới gần
                float x, y;
                Anchor(def, out x, out y);
                w.Tick(dt, world, rng, x, y, IsSick(def.id) ? 0.3f : atHall ? 0.6f : Wander, Speed);
            }
        }

        public VillagerDef Nearby
        {
            get
            {
                return Met.Where(v => !IsAway(v.id) && player.Near(walkers[v.id].X, walkers[v.id].Y, TalkDistance)).OrderBy(v =>
                {
                    float dx = walkers[v.id].X - player.X, dy = walkers[v.id].Y - player.Y;
                    return dx * dx + dy * dy;
                }).FirstOrDefault();
            }
        }

        // Những người đứng đúng chỗ người chơi đang quay mặt tới, gần nhất trước
        public IEnumerable<VillagerDef> FacedAt(int x, int y)
        {
            return Met.Where(v => !IsAway(v.id) && player.Near(walkers[v.id].X, walkers[v.id].Y, TalkDistance)
                    && Math.Abs(walkers[v.id].X - x - 0.5f) <= 0.8f && Math.Abs(walkers[v.id].Y - y - 0.4f) <= 0.8f)
                .OrderBy(v => Math.Abs(walkers[v.id].X - x - 0.5f) + Math.Abs(walkers[v.id].Y - y - 0.4f));
        }

        // ---------- Thân thiết và cấp nghề ----------

        // Bắt đầu tính từ chương 2
        bool Growing { get { return story.Has(StoryFlags.ChapterOneDone); } }

        public int Affinity(string id) { var v = Find(id); return v == null ? 0 : v.affinity; }

        static int LevelFor(int points)
        {
            int level = 1;
            while (level < MaxLevel && points >= LevelPoints[level - 1]) level++;
            return level;
        }

        public int Level(string id) { var v = Find(id); return v == null ? 1 : LevelFor(v.job + v.affinity); }

        public int Points(string id) { var v = Find(id); return v == null ? 0 : v.job + v.affinity; }

        // Đã đi được bao nhiêu phần đường tới cấp sau, từ 0 đến 1
        public static float LevelProgress(int points)
        {
            int level = LevelFor(points);
            if (level == MaxLevel) return 1f;
            int from = level == 1 ? 0 : LevelPoints[level - 2];
            return (points - from) / (float)(LevelPoints[level - 1] - from);
        }

        // Điểm còn thiếu để lên cấp sau, 0 = cấp cao nhất
        public int PointsToNext(string id)
        {
            var v = Find(id);
            int level = Level(id);
            return v == null || level == MaxLevel ? 0 : LevelPoints[level - 1] - v.job - v.affinity;
        }

        // Phần trăm so với người chơi tự làm. day: ngày làm việc, để tính bữa tiệc của Rosie.
        public int Efficiency(string id, int day) { return LevelEfficiency[Level(id) - 1] + (state.village.feastDay == day ? FeastBonus : 0); }

        void Gain(VillagerState v, int job, int affinity)
        {
            if (!Growing || v == null) return;
            int before = LevelFor(v.job + v.affinity);
            v.job += job;
            v.affinity += affinity;
            int now = LevelFor(v.job + v.affinity);
            if (now > before) events.Say(db.Villager(v.id).name + " lên cấp nghề " + now + ".");
            MarkLevels();
            events.Publish(new VillageChanged());
        }

        // Mốc <tên>_level2 ... mở chuyện riêng. Ai chưa có nhà thì đợi tới lúc dọn vào.
        void MarkLevels()
        {
            foreach (var v in Housed.ToList())
                for (int level = 2; level <= LevelFor(v.job + v.affinity); level++) story.Set(v.id + "_level" + level);
        }

        internal void AddAffinity(string id, int amount) { Gain(Find(id), 0, amount); }

        // Người có nghề này được điểm nghề, khi người chơi hoặc chính họ làm việc thuộc nghề đó
        internal void AddJob(WorkKind kind, int amount)
        {
            foreach (var v in Housed.Where(v => db.Villager(v.id).job == kind).ToList()) Gain(v, amount, 0);
        }

        public void Talk(string id)
        {
            story.Add(StoryCounters.Talk + id, 1);
            var v = Find(id);
            if (v == null || v.talkedDay == clock.Day) return;
            v.talkedDay = clock.Day;
            Gain(v, 0, TalkPoints);
        }

        public bool CanGift(ItemDef item) { return item.category == ItemCategory.Produce || item.category == ItemCategory.Food && item.energy > 0 || item.category == ItemCategory.Gift || item.villagerFood || item.id == PropKinds.Herb || item.id == PropKinds.NightBell; }

        public bool Likes(string id, ItemDef item) { return item.everyoneLikes || db.Villager(id).favoriteItemId == item.id; }

        public bool GiftedToday(string id) { return Find(id).giftedDay == clock.Day; }

        public bool Gift(string id, ItemDef item)
        {
            var v = Find(id);
            if (v == null || !CanGift(item)) return false;
            if (GiftedToday(id)) return events.Fail(db.Villager(id).name + " đã nhận quà hôm nay rồi.");
            if (!inventory.TryRemove(item.id, 1)) return false;
            v.giftedDay = clock.Day;
            bool liked = Likes(id, item);
            Gain(v, 0, Math.Max(item.giftPoints, liked ? LikedPoints : GiftPoints));
            if (liked) story.Add(StoryCounters.GiftLiked, 1);
            events.Play(Sound.Gift);
            return true;
        }

        // Chơi cờ xong một ván, thắng hay thua đều thân hơn. Mỗi ngày chỉ tính vài ván đầu.
        public bool PlayedCaro(string id)
        {
            var v = Find(id);
            if (v.playedDay != clock.Day) { v.playedDay = clock.Day; v.plays = 0; }
            story.Add(StoryCounters.Caro, 1);
            if (++v.plays > CaroPerDay) return false;
            Gain(v, 0, CaroPoints);
            return true;
        }

        // ---------- Trang phục ----------

        public string Wearing(string id) { var v = Find(id); return v == null || string.IsNullOrEmpty(v.costumeId) ? null : v.costumeId; }

        public void Wear(string id, string costumeId)
        {
            Find(id).costumeId = costumeId ?? "";
            events.Play(Sound.Pick);
            events.Publish(new VillageChanged());
        }

        // Câu nói trong ngày
        public string DailyLine(VillagerDef def)
        {
            if (IsHungry(def.id) && !string.IsNullOrEmpty(def.hungryLine)) return def.hungryLine;
            if (HallIsOpen && HasHome(def.id) && !string.IsNullOrEmpty(def.eveningLine)) return def.eveningLine;
            return clock.Hour < 12f ? def.morningLine : def.dayLine;
        }

        // ---------- Kỹ năng ----------

        // Số của kỹ năng nội tại, 0 nếu chưa ai có nhà mang kỹ năng này
        public int PassiveAmount(PassiveSkill skill)
        {
            var owner = PassiveOwner(skill);
            return owner == null ? 0 : owner.passiveAmount;
        }

        public VillagerDef PassiveOwner(PassiveSkill skill) { return db.Villagers.FirstOrDefault(v => v.passive == skill && HasHome(v.id)); }

        // Cấp 5 dùng được thêm một lần mỗi ngày
        public int UsesLeft(string id)
        {
            var def = db.Villager(id);
            if (!HasHome(id) || Level(id) < def.activeFromLevel) return 0;
            return Math.Max(0, def.usesPerDay + (Level(id) == MaxLevel ? 1 : 0) - Find(id).skillUses);
        }

        // Lý do chưa nhờ được, null = nhờ được
        public string WhyNoSkill(string id)
        {
            var def = db.Villager(id);
            if (Level(id) < def.activeFromLevel) return "Mở ở cấp nghề " + def.activeFromLevel + ".";
            if (IsSick(id)) return def.name + " đang ốm.";
            if (IsHungry(id)) return "Hôm nay " + def.name + " chưa có phần ăn.";
            return UsesLeft(id) == 0 ? def.name + " cần nghỉ tới sáng mai." : null;
        }

        // (x, y): ô giữa, chỉ dùng cho kỹ năng nhắm vào ruộng. Không có tác dụng thì không mất lượt.
        public bool UseSkill(string id, int x, int y)
        {
            var def = db.Villager(id);
            var v = Find(id);
            if (!HasHome(id)) return false;
            string problem = WhyNoSkill(id);
            if (problem != null) return events.Fail(problem);

            switch (def.active)
            {
                case ActiveSkill.GrowCrops:
                    int grown = 0;
                    for (int ty = y - 1; ty <= y + 1; ty++)
                    for (int tx = x - 1; tx <= x + 1; tx++)
                        if (farming.GrowOneDay(tx, ty)) grown++;
                    if (grown == 0) return events.Fail("Ở đây chưa có cây nào cần lớn thêm.");
                    events.Say(grown + " cây vừa lớn thêm một ngày.");
                    break;
                case ActiveSkill.SureHunt:
                    v.hunting = true;
                    events.Say(def.name + " vào rừng rồi. Sáng mai sẽ có đồ mang về.");
                    break;
                case ActiveSkill.FinishBuilding:
                    var site = buildings.Unfinished;
                    if (site == null) return events.Fail("Không có công trình nào đang dựng dở.");
                    buildings.FinishNow(site);
                    events.Say(def.name + " dựng xong " + db.Item(site.id).name.ToLower() + " rồi.");
                    break;
                case ActiveSkill.Feast:
                    if (state.village.feastDay == clock.Day) return events.Fail("Hôm nay làng đã có tiệc rồi.");
                    state.village.feastDay = clock.Day;
                    events.Say("Cả làng ăn tiệc. Hôm nay ai cũng làm việc thêm " + FeastBonus + "% hiệu suất.");
                    break;
                default: return false;
            }
            v.skillUses++;
            events.Play(Sound.Harvest);
            events.Publish(new VillageChanged());
            return true;
        }

        // Hazel: đổi 10 món thường lấy 1 món hiếm
        public bool Transmute(string id, ItemDef from, ItemDef to)
        {
            string problem = WhyNoSkill(id);
            if (problem != null) return events.Fail(problem);
            if (db.Villager(id).active != ActiveSkill.Transmute || !from.commonResource || !to.rareResource) return false;
            if (!inventory.TryRemove(from.id, TransmuteCost)) return events.Fail("Cần " + TransmuteCost + " " + from.name.ToLower() + ".");
            inventory.Add(to.id, 1);
            Find(id).skillUses++;
            events.Say("Đổi " + TransmuteCost + " " + from.name.ToLower() + " lấy 1 " + to.name.ToLower() + ".");
            events.Play(Sound.Epic);
            events.Publish(new VillageChanged());
            return true;
        }

        void StartDay()
        {
            foreach (var v in state.villagers)
            {
                v.skillUses = 0;
                if (!v.hunting) continue;
                v.hunting = false;
                var def = db.Villager(v.id);
                foreach (var r in def.huntRewards) inventory.Add(r.id, r.count);
                events.Say(def.name + " mang về " + string.Join(", ", def.huntRewards.Select(r => r.count + " " + db.Item(r.id).name.ToLower())) + ".");
            }
            WaterField();
            MarkLevels();
            walkers.Clear();
            PlaceWalkers();
        }

        // Tưới cây đang lớn trước, gần Cây Mẹ trước, rồi tới đất đã cuốc
        void WaterField()
        {
            int amount = PassiveAmount(PassiveSkill.WaterCrops);
            if (amount == 0) return;
            var r = world.Region;
            var dry = new List<int>();
            for (int i = 0; i < world.RegionState.tiles.Length; i++)
            {
                var t = world.RegionState.tiles[i];
                if (t.tilled && !t.watered && !farming.IsRipe(t)) dry.Add(i);
            }
            var chosen = dry.OrderBy(i => string.IsNullOrEmpty(world.RegionState.tiles[i].crop) ? 1 : 0)
                .ThenBy(i => { int dx = i % r.width - r.treeX, dy = i / r.width - r.treeY; return dx * dx + dy * dy; })
                .Take(amount).ToList();
            foreach (int i in chosen) world.RegionState.tiles[i].watered = true;
            if (chosen.Count > 0) events.Say(PassiveOwner(PassiveSkill.WaterCrops).name + " đã tưới " + chosen.Count + " ô sáng nay.");
        }
    }
}
