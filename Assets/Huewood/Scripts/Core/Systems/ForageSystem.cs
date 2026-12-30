using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Nấm, thảo dược và hoa chuông đêm mọc trong rừng, từ chương 2
    public class ForageSystem
    {
        const int PerDay = 3, MaxOnMap = 9, Bells = 2;

        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly ClockSystem clock;
        readonly InventorySystem inventory;
        readonly VillagerSystem villagers;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;

        public ForageSystem(GameDatabase db, WorldSystem world, ClockSystem clock, InventorySystem inventory, VillagerSystem villagers, StorySystem story, EventBus events, Random rng)
        {
            this.db = db;
            this.world = world;
            this.clock = clock;
            this.inventory = inventory;
            this.villagers = villagers;
            this.story = story;
            this.events = events;
            this.rng = rng;
            events.Subscribe<DayStarted>(_ => { if (story.Has(StoryFlags.ChapterOneDone)) Grow(); });
        }

        internal void Grow()
        {
            if (db.Item(PropKinds.Herb) == null) return;
            var reach = world.Reachable();
            var free = new List<int>();
            for (int i = 0; i < reach.Length; i++) if (reach[i] && GoodSpot(i % world.Region.width, i / world.Region.width)) free.Add(i);
            var edge = free.Where(NextToDeepForest).ToList();
            for (int have = Count(PropKinds.NightBell); have < Bells; have++) Put(PropKinds.NightBell, edge.Count > 0 ? edge : free, free);
            foreach (var kind in new[] { PropKinds.Mushroom, PropKinds.Herb })
                for (int i = 0; i < PerDay && Count(kind) < MaxOnMap; i++) Put(kind, free, free);
        }

        int Count(string kind) { return world.Props.Count(p => p.kind == kind); }

        void Put(string kind, List<int> from, List<int> free)
        {
            if (from.Count == 0) return;
            int i = from[rng.Next(from.Count)];
            from.Remove(i);
            free.Remove(i);
            world.AddProp(kind, 1, i % world.Region.width, i / world.Region.width);
        }

        // Không mọc trên ruộng, trước cửa nhà, hay sau tán Cây Mẹ
        bool GoodSpot(int x, int y)
        {
            int up = y - world.Region.treeY;
            bool hidden = up > 0 && up <= 8 && Math.Abs(x - world.Region.treeX) <= 4;
            return !hidden && world.IsFree(x, y) && !world.Tile(x, y).tilled && !world.IsWakeSpot(x, y) && !world.IsDoorstep(x, y);
        }

        bool NextToDeepForest(int i)
        {
            int x = i % world.Region.width, y = i / world.Region.width;
            for (int d = 0; d < 4; d++)
            {
                var t = world.Tile(x + (d == 0 ? 1 : d == 1 ? -1 : 0), y + (d == 2 ? 1 : d == 3 ? -1 : 0));
                if (t != null && t.node == world.Region.borderNodeId) return true;
            }
            return false;
        }

        // Hoa chuông đêm ban ngày khép lại
        public bool IsOpen(PropState p) { return p.kind != PropKinds.NightBell || clock.IsEvening; }

        public bool Pick(PropState p)
        {
            if (!PropKinds.IsForage(p.kind)) return false;
            if (!IsOpen(p)) return events.Fail("Hoa còn khép. Sau " + (int)db.Balance.eveningHour + " giờ nó mới nở.");
            int amount = p.kind == PropKinds.Herb && villagers.PassiveAmount(PassiveSkill.DoubleHerbs) > 0 ? 2 : 1;
            if (!inventory.HasRoom(p.kind, amount)) return events.Fail(InventorySystem.FullMessage);
            world.RemoveProp(p);
            inventory.Add(p.kind, amount);
            story.Add(StoryCounters.Gather + p.kind, amount);
            if (p.kind != PropKinds.Mushroom) villagers.AddJob(WorkKind.HerbTent, 1);
            events.Say("+" + amount + " " + db.Item(p.kind).name.ToLower());
            events.Play(Sound.Pick);
            return true;
        }
    }
}
