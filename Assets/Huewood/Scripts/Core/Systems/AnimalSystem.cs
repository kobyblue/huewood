using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    public class WildAnimal : Walker
    {
        public AnimalDef Def;
        public float HomeX, HomeY;
    }

    public class Arrow
    {
        public float X, Y, DirX, DirY, Left;   // Left: quãng đường còn bay được
    }

    // Thú trong rừng, săn thú, và thú phá ruộng ban đêm.
    // Đợt phá ruộng được hẹn trước nhiều ngày, nên luôn có dấu chân báo trước ít nhất một ngày.
    public class AnimalSystem
    {
        const int FirstWildDay = 3;
        const float ArrowSpeed = 11f, ArrowRange = 7f, HitRadius = 0.6f, ScareDistance = 2.6f;
        const int FenceCost = 1000;    // đi vòng luôn dễ hơn phá rào

        readonly AnimalState state;
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly ClockSystem clock;
        readonly PlayerSystem player;
        readonly InventorySystem inventory;
        readonly EnergySystem energy;
        readonly BuildingSystem buildings;
        readonly VillagerSystem villagers;
        readonly DifficultySystem difficulty;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;
        readonly List<WildAnimal> wild = new List<WildAnimal>();
        readonly List<Arrow> arrows = new List<Arrow>();

        public AnimalSystem(AnimalState state, GameDatabase db, WorldSystem world, ClockSystem clock, PlayerSystem player, InventorySystem inventory,
            EnergySystem energy, BuildingSystem buildings, VillagerSystem villagers, DifficultySystem difficulty, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.world = world;
            this.clock = clock;
            this.player = player;
            this.inventory = inventory;
            this.energy = energy;
            this.buildings = buildings;
            this.villagers = villagers;
            this.difficulty = difficulty;
            this.story = story;
            this.events = events;
            this.rng = rng;
            events.Subscribe<DayStarted>(e => StartDay(e.Day));
            events.Subscribe<DifficultyChanged>(_ => Reschedule());
            if (state.nextRaidDay == 0) Schedule(clock.Day);
            SpawnWild();
        }

        // ---------- Thú trong rừng ----------

        public IReadOnlyList<WildAnimal> Wild { get { return wild; } }
        public IReadOnlyList<Arrow> Arrows { get { return arrows; } }

        void SpawnWild()
        {
            wild.Clear();
            arrows.Clear();
            if (clock.Day < FirstWildDay) return;
            foreach (var def in db.Animals)
            {
                int count = def.perDay - InventorySystem.CountIn(state.huntedToday, def.id);
                for (int i = 0; i < count; i++)
                {
                    int x, y;
                    if (!WildSpot(out x, out y)) return;
                    wild.Add(new WildAnimal { Def = def, X = x + 0.5f, Y = y + 0.5f, HomeX = x + 0.5f, HomeY = y + 0.5f });
                }
            }
        }

        // Ô trống bất kỳ, cách xa người chơi và Cây Mẹ
        bool WildSpot(out int x, out int y)
        {
            for (int tries = 0; tries < 300; tries++)
            {
                x = rng.Next(world.Region.width);
                y = rng.Next(world.Region.height);
                if (!world.IsFree(x, y) || world.Tile(x, y).tilled || player.Near(x + 0.5f, y + 0.5f, 6f)) continue;
                int dx = x - world.Region.treeX, dy = y - world.Region.treeY;
                if (dx * dx + dy * dy >= 36) return true;
            }
            return world.NearestFree(world.Region.borderSize, world.Region.borderSize, out x, out y);
        }

        public void Tick(float dt)
        {
            foreach (var a in wild)
            {
                float dx = a.X - player.X, dy = a.Y - player.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < ScareDistance && d > 0.01f) a.Run(dx / d, dy / d, dt, world, a.Def.speed * 1.8f);
                else a.Tick(dt, world, rng, a.HomeX, a.HomeY, 4f, a.Def.speed);
            }
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                var arrow = arrows[i];
                float step = Math.Min(arrow.Left, ArrowSpeed * dt);
                arrow.X += arrow.DirX * step;
                arrow.Y += arrow.DirY * step;
                arrow.Left -= step;
                var hit = wild.Find(a => Sq(a.X - arrow.X) + Sq(a.Y + 0.2f - arrow.Y) <= HitRadius * HitRadius);
                if (hit != null) Caught(hit);
                if (hit != null || arrow.Left <= 0f) arrows.RemoveAt(i);
            }
        }

        static float Sq(float v) { return v * v; }

        public bool HasBow { get { return inventory.Items.Any(s => db.Item(s.id).isBow); } }

        public bool Shoot(float dirX, float dirY)
        {
            float length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (!HasBow || length < 0.01f || !energy.SpendLight(db.Balance.bowEnergy)) return false;
            arrows.Add(new Arrow { X = player.X, Y = player.Y + 0.3f, DirX = dirX / length, DirY = dirY / length, Left = ArrowRange });
            events.Play(Sound.Arrow);
            return true;
        }

        void Caught(WildAnimal animal)
        {
            wild.Remove(animal);
            InventorySystem.AddTo(state.huntedToday, animal.Def.id, 1);
            foreach (var drop in animal.Def.drops) inventory.Add(drop.id, drop.count);
            events.Say("+" + string.Join(", +", animal.Def.drops.Select(d => d.count + " " + db.Item(d.id).name.ToLower())));
            events.Play(Sound.Harvest);
            story.Add(animal.Def.big ? StoryCounters.HuntBig : StoryCounters.HuntSmall, 1);
        }

        // ---------- Hẹn ngày phá ruộng ----------

        bool RaidsOn { get { return difficulty.Current.raidMinDays > 0; } }

        void Schedule(int fromDay)
        {
            state.raiders.Clear();
            state.nextRaidDay = 0;
            if (!RaidsOn) return;
            state.nextRaidDay = Math.Max(FirstWildDay + 1, fromDay + rng.Next(difficulty.Current.raidMinDays, difficulty.Current.raidMaxDays + 1));
            ChooseRaiders();
        }

        void ChooseRaiders()
        {
            state.raiders.Clear();
            var candidates = db.Animals.Where(a => a.raidFromDay > 0 && a.raidFromDay <= state.nextRaidDay).ToList();
            if (candidates.Count == 0) { state.nextRaidDay = 0; return; }
            var leader = candidates[rng.Next(candidates.Count)];
            state.raiders.Add(leader.id);
            if (!difficulty.Current.herd || leader.herdSize == 0) return;
            foreach (var a in db.Animals)
                for (int i = a == leader ? 1 : 0; i < a.herdSize; i++) state.raiders.Add(a.id);
        }

        // Vừa đổi độ khó. Đợt đã có dấu chân thì giữ nguyên, trừ khi mức mới không có thú phá ruộng.
        void Reschedule()
        {
            bool warned = state.nextRaidDay > 0 && state.nextRaidDay <= clock.Day + 1;
            if (RaidsOn && warned) return;
            if (!RaidsOn) world.RemoveProps(PropKinds.BeastTrack);
            Schedule(clock.Day);
        }

        void StartDay(int day)
        {
            state.huntedToday.Clear();
            if (state.nextRaidDay > 0 && day > state.nextRaidDay)
            {
                int raidDay = state.nextRaidDay;
                Raid(state.raiders.ToArray());
                world.RemoveProps(PropKinds.BeastTrack);
                Schedule(raidDay);
            }
            else if (state.nextRaidDay == 0) Schedule(day);

            int left = state.nextRaidDay - day;
            if (state.nextRaidDay > 0 && left == 1) LeaveTracks();
            var scout = villagers.PassiveOwner(PassiveSkill.EarlyWarning);
            if (state.nextRaidDay > 0 && scout != null && left == scout.passiveAmount)
                events.Say(scout.name + ": Đêm ngày " + state.nextRaidDay + " sẽ có " + RaidersText(state.raiders) + " tới ruộng.");
            SpawnWild();
        }

        string RaidersText(IEnumerable<string> ids)
        {
            return string.Join(", ", ids.GroupBy(id => id).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + db.Animal(g.Key).name.ToLower()));
        }

        // Chỉ để thử game: thú tới ngay đêm nay, kể cả ở mức dễ
        internal void RaidTonight()
        {
            state.nextRaidDay = clock.Day;
            ChooseRaiders();
            world.RemoveProps(PropKinds.BeastTrack);
            LeaveTracks();
        }

        // Ba dấu chân đi từ mép rừng vào trong
        void LeaveTracks()
        {
            var r = world.Region;
            bool fromLeft = rng.Next(2) == 0;
            int y = rng.Next(r.borderSize + 2, r.height - r.borderSize - 2);
            for (int i = 0; i < 3; i++)
            {
                int inside = r.borderSize + 1 + i * 2, x, ty;
                if (world.NearestFree(fromLeft ? inside : r.width - 1 - inside, y, out x, out ty)) world.AddProp(PropKinds.BeastTrack, i + 1, x, ty);
            }
            events.Say("Có dấu chân " + RaidersText(state.raiders) + " ở bìa rừng phía " + (fromLeft ? "tây" : "đông") + ". Đêm " + (state.nextRaidDay > clock.Day ? "mai" : "nay") + " chúng sẽ tới ruộng.");
            story.Set(StoryFlags.BeastTracksSeen);
        }

        // ---------- Phá ruộng ----------

        // Tính kết quả một đêm. Trả về số cây bị ăn.
        public int Raid(IEnumerable<string> raiders)
        {
            int eaten = 0, stopped = 0, broken = 0;
            var names = new List<string>();
            foreach (var id in raiders)
            {
                var animal = db.Animal(id);
                int[] from;
                var cost = WalkCost(out from);
                int target = EasiestCrop(cost);
                if (target < 0) break;
                names.Add(id);
                if (cost[target] >= FenceCost)
                {
                    if (!buildings.Damage(FirstFence(target, from), animal.strength)) { stopped++; continue; }
                    broken++;
                    cost = WalkCost(out from);
                    target = EasiestCrop(cost);
                    if (cost[target] >= FenceCost) { stopped++; continue; }
                }
                for (int i = 0; i < animal.appetite && target >= 0 && cost[target] < FenceCost; i++)
                {
                    var t = world.RegionState.tiles[target];
                    t.crop = "";
                    t.growth = 0;
                    world.NotifyChanged(target % world.Region.width, target / world.Region.width);
                    eaten++;
                    target = EasiestCrop(cost);
                }
            }
            if (names.Count == 0) return 0;
            string who = Capital(RaidersText(names));
            if (eaten > 0)
            {
                events.Say(who + (broken > 0 ? " phá rào" : "") + " vào ruộng đêm qua, mất " + eaten + " cây.");
                story.Set(StoryFlags.CropsEaten);
            }
            else if (stopped > 0) events.Say(who + " tới đêm qua nhưng hàng rào chặn được. Xem lại chỗ nào cần sửa nhé.");
            return eaten;
        }

        static string Capital(string s) { return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1); }

        int EasiestCrop(int[] cost)
        {
            int best = -1;
            for (int i = 0; i < cost.Length; i++)
                if (!string.IsNullOrEmpty(world.RegionState.tiles[i].crop) && cost[i] < int.MaxValue && (best < 0 || cost[i] < cost[best])) best = i;
            return best;
        }

        BuildingState FirstFence(int target, int[] from)
        {
            // Lần ngược từ ruộng ra bìa rừng: đoạn rào cuối cùng gặp được là đoạn thú chạm tới đầu tiên
            BuildingState fence = null;
            for (int i = target; i >= 0; i = from[i])
            {
                var b = world.BuildingAt(i % world.Region.width, i / world.Region.width);
                if (b != null) fence = b;
            }
            return fence;
        }

        // Đường dễ nhất từ mép bản đồ tới mọi ô. Thú chui qua được cây rừng, không qua được nhà, và phải phá hàng rào.
        int[] WalkCost(out int[] from)
        {
            int w = world.Region.width, h = world.Region.height;
            var cost = new int[w * h];
            from = new int[w * h];
            var wall = new int[w * h];
            for (int i = 0; i < cost.Length; i++) { cost[i] = int.MaxValue; from[i] = -1; wall[i] = Landmarks.Is(world.RegionState.tiles[i].node) ? -1 : 1; }
            foreach (var b in world.Buildings)
            {
                var def = db.Building(b.id);
                for (int y = b.y; y < b.y + def.height; y++)
                for (int x = b.x; x < b.x + def.width; x++)
                    wall[y * w + x] = def.durability > 0 ? FenceCost : -1;
            }

            // Hai hàng đợi: ô thường (giá 1) đi trước, ô có hàng rào để dành cho vòng sau
            var layer = new List<int>();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1)
                {
                    int i = y * w + x;
                    if (wall[i] < 0) continue;
                    cost[i] = wall[i];
                    layer.Add(i);
                }
            while (layer.Count > 0)
            {
                layer.Sort((a, b) => cost[a].CompareTo(cost[b]));
                var queue = new Queue<int>(layer);
                var later = new List<int>();
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue(), x = i % w, y = i / w;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int n = ny * w + nx;
                        if (wall[n] < 0 || cost[i] + wall[n] >= cost[n]) continue;
                        cost[n] = cost[i] + wall[n];
                        from[n] = i;
                        if (wall[n] == FenceCost) later.Add(n);
                        else queue.Enqueue(n);
                    }
                }
                layer = later;
            }
            return cost;
        }
    }
}
