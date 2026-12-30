using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Sổ nhiệm vụ. Tiến độ luôn tính lại từ trạng thái game, nên làm trước khi nhận nhiệm vụ vẫn được tính.
    public class QuestSystem
    {
        readonly GameDatabase db;
        readonly StorySystem story;
        readonly WorldSystem world;
        readonly VillagerSystem villagers;
        readonly ColorSystem color;
        readonly InventorySystem inventory;
        readonly DifficultySystem difficulty;
        readonly ShopSystem shop;
        readonly GachaSystem gacha;
        readonly EventBus events;
        bool refreshing, again;

        public QuestSystem(GameDatabase db, StorySystem story, WorldSystem world, VillagerSystem villagers, ColorSystem color,
            InventorySystem inventory, DifficultySystem difficulty, ShopSystem shop, GachaSystem gacha, EventBus events)
        {
            this.shop = shop;
            this.gacha = gacha;
            this.db = db;
            this.story = story;
            this.world = world;
            this.villagers = villagers;
            this.color = color;
            this.inventory = inventory;
            this.difficulty = difficulty;
            this.events = events;
            events.Subscribe<FlagSet>(_ => Refresh());
            events.Subscribe<CounterChanged>(_ => Refresh());
            events.Subscribe<BuildingsChanged>(_ => Refresh());
            Refresh();
        }

        public bool IsOpen(QuestDef q) { return story.Has("open_" + q.id) && !IsDone(q); }
        public bool IsDone(QuestDef q) { return story.Has("done_" + q.id); }

        bool Hidden(QuestDef q) { return q.needsRaids && difficulty.Current.raidMinDays == 0; }

        public IEnumerable<QuestDef> Active { get { return db.Quests.Where(q => IsOpen(q) && !Hidden(q)); } }
        public IEnumerable<QuestDef> Finished { get { return db.Quests.Where(IsDone); } }

        public int Progress(ObjectiveDef o) { return Math.Min(o.count, Raw(o)); }
        public bool IsMet(ObjectiveDef o) { return Raw(o) >= o.count; }

        int Raw(ObjectiveDef o)
        {
            switch (o.kind)
            {
                case ObjectiveKind.Counter: return story.Count(o.target);
                case ObjectiveKind.Flag: return story.Has(o.target) ? 1 : 0;
                case ObjectiveKind.Home: return villagers.HasHome(o.target) ? 1 : 0;
                case ObjectiveKind.Color: return (int)Math.Floor(color.Progress * 100f + 0.001f);
                case ObjectiveKind.Fence: return CountBuildings(BuildingKind.Fence);
                case ObjectiveKind.Gate: return CountBuildings(BuildingKind.Gate);
                default: return 0;
            }
        }

        int CountBuildings(BuildingKind kind) { return world.Buildings.Count(b => db.Building(b.id).kind == kind); }

        // Xong một nhiệm vụ có thể mở nhiệm vụ khác, nên lặp tới khi không còn gì đổi
        internal void Refresh()
        {
            again = true;
            if (refreshing) return;
            refreshing = true;
            while (again)
            {
                again = false;
                foreach (var q in db.Quests)
                {
                    if (!story.Has("open_" + q.id) && q.requires.All(story.Has))
                    {
                        story.Set("open_" + q.id);
                        if (!Hidden(q)) events.Say("Nhiệm vụ mới: " + q.name + ".");
                    }
                    if (IsOpen(q) && (q.objectives.All(IsMet) || (q.lastObjectiveIsEnough && IsMet(q.objectives[q.objectives.Length - 1])))) Finish(q);
                }
            }
            refreshing = false;
        }

        void Finish(QuestDef q)
        {
            foreach (var r in q.rewards) inventory.Add(r.id, r.count);
            var got = q.rewards.Select(r => r.count + " " + db.Item(r.id).name.ToLower()).ToList();
            var seeds = q.rewardSeasonSeeds > 0 ? shop.SeasonSeeds : null;
            if (seeds != null && seeds.Count > 0)
            {
                inventory.Add(seeds[0].id, q.rewardSeasonSeeds);
                got.Add(q.rewardSeasonSeeds + " " + seeds[0].name.ToLower());
            }
            if (q.rewardTickets > 0)
            {
                gacha.AddTickets(q.rewardTickets);
                got.Add(q.rewardTickets + " vé may mắn");
            }
            string reward = got.Count == 0 ? "" : " Nhận " + string.Join(", ", got) + ".";
            events.Say("Xong nhiệm vụ: " + q.name + "." + reward);
            events.Play(Sound.Quest);
            story.Set("done_" + q.id);
        }
    }
}
