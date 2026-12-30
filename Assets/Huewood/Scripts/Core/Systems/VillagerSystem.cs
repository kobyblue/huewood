using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Dân làng: gặp, có nhà, kỹ năng nội tại và kỹ năng chủ động
    public class VillagerSystem
    {
        const float TalkDistance = 1.6f, Wander = 2.2f, Speed = 1.2f;

        readonly GameState state;
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly FarmingSystem farming;
        readonly InventorySystem inventory;
        readonly PlayerSystem player;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;
        readonly Dictionary<string, Walker> walkers = new Dictionary<string, Walker>();

        public VillagerSystem(GameState state, GameDatabase db, WorldSystem world, FarmingSystem farming, InventorySystem inventory,
            PlayerSystem player, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.world = world;
            this.farming = farming;
            this.inventory = inventory;
            this.player = player;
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

        // Đang đi săn, sáng mai mới về
        public bool IsAway(string id) { var v = Find(id); return v != null && v.hunting; }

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

        void Anchor(VillagerDef def, out float x, out float y)
        {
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
            foreach (var def in Met)
            {
                var w = walkers[def.id];
                if (player.Near(w.X, w.Y, TalkDistance)) { w.DirX = w.DirY = 0f; continue; } // đứng lại khi người chơi tới gần
                float x, y;
                Anchor(def, out x, out y);
                w.Tick(dt, world, rng, x, y, Wander, Speed);
            }
        }

        public VillagerDef Nearby
        {
            get { return Met.FirstOrDefault(v => !IsAway(v.id) && player.Near(walkers[v.id].X, walkers[v.id].Y, TalkDistance)); }
        }

        // ---------- Kỹ năng ----------

        // Số của kỹ năng nội tại, 0 nếu chưa ai có nhà mang kỹ năng này
        public int PassiveAmount(PassiveSkill skill)
        {
            var owner = PassiveOwner(skill);
            return owner == null ? 0 : owner.passiveAmount;
        }

        public VillagerDef PassiveOwner(PassiveSkill skill) { return db.Villagers.FirstOrDefault(v => v.passive == skill && HasHome(v.id)); }

        public int UsesLeft(string id) { return HasHome(id) ? Math.Max(0, db.Villager(id).usesPerDay - Find(id).skillUses) : 0; }

        // (x, y): ô giữa, chỉ dùng cho kỹ năng nhắm vào ruộng. Không có tác dụng thì không mất lượt.
        public bool UseSkill(string id, int x, int y)
        {
            var def = db.Villager(id);
            var v = Find(id);
            if (!HasHome(id)) return false;
            if (UsesLeft(id) == 0) return events.Fail(def.name + " cần nghỉ tới sáng mai.");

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
                default: return false;
            }
            v.skillUses++;
            events.Play(Sound.Harvest);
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
