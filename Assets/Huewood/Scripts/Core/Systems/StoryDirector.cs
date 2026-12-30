using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Theo dõi game để đặt các mốc cốt truyện, và cho biết cảnh nào tới lượt diễn
    public class StoryDirector
    {
        const float NightHour = 21f;

        readonly GameSession s;
        IReadOnlyList<DialogueScene> scenes;

        public StoryDirector(GameSession session)
        {
            s = session;
            scenes = s.Db.Scenes;
            s.Events.Subscribe<ItemAdded>(e => s.Story.Set("got_" + e.Item.id));
            s.Events.Subscribe<Fainted>(_ => s.Story.Set(StoryFlags.HasFainted));
            s.Events.Subscribe<CounterChanged>(e =>
            {
                s.State.story.busyDay = s.Clock.Day;
                if (e.Key == StoryCounters.TravelerDish) for (int i = 1; i <= s.Story.Count(e.Key); i++) s.Story.Set(StoryCounters.TravelerDish + "_" + i);
            });
            s.Events.Subscribe<TileChanged>(_ => s.State.story.busyDay = s.Clock.Day);
            s.Events.Subscribe<FlagSet>(e =>
            {
                if (e.Flag == StoryFlags.FinnRescued) ClearFinnTrap();
                if (e.Flag == "met_rosie") s.World.RemoveProps(PropKinds.Traveler);
                if (e.Flag == StoryFlags.FinnCured) s.World.RemoveProps(PropKinds.HazelCamp);
            });
            // Bản lưu từ trước khi có mùa: đã thu hoạch thì tính là thu trong mùa Xuân
            if (s.Color.Harvested > 0 && !s.Story.Has("harvest_spring")) s.Story.Set("harvest_spring");
            s.Events.Subscribe<DayStarted>(e =>
            {
                int busy = s.State.story.busyDay;
                if (busy > 0 && busy < e.Day - 1) s.Story.Set(StoryFlags.IdleDay);
                FindFinnWhenReady(e.Day);
                StartChapterTwo(e.Day);
            });
        }

        // Để test dùng kịch bản riêng
        public void UseScenes(IEnumerable<DialogueScene> list) { scenes = list.ToList(); }

        public void Tick()
        {
            if (s.Clock.Hour >= NightHour) s.Story.Set(StoryFlags.FirstNight);
        }

        // ---------- Cảnh ----------

        static string SeenFlag(DialogueScene scene) { return "seen_" + scene.Id; }

        bool Ready(DialogueScene scene) { return !s.Story.Has(SeenFlag(scene)) && scene.When.All(Check); }

        // Cảnh tự diễn đang tới lượt, null = không có
        public DialogueScene NextScene() { return scenes.FirstOrDefault(x => x.Automatic && !x.Hint && Ready(x)); }

        public DialogueScene NextHint() { return scenes.FirstOrDefault(x => x.Automatic && x.Hint && Ready(x)); }

        public DialogueScene TalkScene(string who) { return scenes.FirstOrDefault(x => x.Talk == who && Ready(x)); }

        public bool HasScene(string id) { return scenes.Any(x => x.Id == id); }

        // Cảnh chỉ được tính là đã xem khi diễn hết, nên thoát game giữa chừng thì lần sau diễn lại từ đầu
        public DialogueRunner Play(string id)
        {
            var scene = scenes.First(x => x.Id == id);
            return new DialogueRunner(scene, Check, Run, () => s.Story.Set(SeenFlag(scene)));
        }

        // Điều kiện: ten_moc, !ten_moc, item:id:số lượng
        public bool Check(string condition)
        {
            if (condition.StartsWith("!")) return !Check(condition.Substring(1));
            if (!condition.StartsWith("item:")) return s.Story.Has(condition);
            var parts = condition.Split(':');
            return s.Inventory.Count(parts[1]) >= (parts.Length > 2 ? int.Parse(parts[2]) : 1);
        }

        void Run(DialogueNode node)
        {
            string arg = node.Args[0];
            int amount = node.Args.Length > 1 ? int.Parse(node.Args[1]) : 1;
            switch (node.Command)
            {
                case "set": s.Story.Set(arg); break;
                case "give": s.Inventory.Add(arg, amount); break;
                case "take": s.Inventory.TryRemove(arg, amount); break;
                case "meet": s.Villagers.Meet(arg); break;
            }
        }

        // Xem một vật của cốt truyện
        public void Inspect(PropState prop)
        {
            if (prop.seen) return;
            prop.seen = true;
            s.Story.Add(StoryCounters.Inspect + prop.kind, 1);
        }

        // ---------- Tìm Finn (nhiệm vụ C1-5) ----------

        // Sáng thứ hai sau khi Willow có nhà, sớm nhất ngày 5
        void FindFinnWhenReady(int day)
        {
            if (day < 5 || s.Villagers.DaysAtHome("willow") < 2 || s.Story.Has(StoryFlags.BootTracks)) return;
            PlaceFinnTrap();
            s.Story.Set(StoryFlags.BootTracks);
        }

        // Finn nằm sát mép bản đồ, sau một lùm rừng rậm. Ba dấu ủng dẫn tới đó.
        void PlaceFinnTrap()
        {
            var r = s.World.Region;
            int bestRow = 4, bestScore = int.MaxValue;
            bool left = true;
            for (int side = 0; side < 2; side++)
            for (int y = 4; y < r.height - 4; y++)
            {
                int score = Math.Abs(y - r.treeY);   // hàng càng gần Cây Mẹ càng dễ tìm
                for (int i = 1; i <= 9; i++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int x = side == 0 ? i : r.width - 1 - i;
                    if (s.World.BuildingAt(x, y + dy) != null || s.World.Tile(x, y + dy).tilled) score += 100;
                }
                if (score >= bestScore) continue;
                bestScore = score;
                bestRow = y;
                left = side == 0;
            }
            Func<int, int> column = i => left ? i : r.width - 1 - i;

            for (int dy = -1; dy <= 1; dy++) Overgrow(column(2), bestRow + dy);
            Uncover(column(1), bestRow);
            Uncover(column(1), bestRow - 1);    // để tán cây phía trước không che mất Finn
            s.World.AddProp(PropKinds.FinnTrap, 1, column(1), bestRow);
            for (int n = 1; n <= 3; n++)
            {
                int x = column(12 - n * 3), y = bestRow, fx, fy;
                Uncover(x, y);
                if (!s.World.IsFree(x, y) && s.World.NearestFree(x, y, out fx, out fy)) { x = fx; y = fy; }
                s.World.AddProp(PropKinds.BootTrack, n, x, y);
            }
        }

        // ---------- Chương 2 ----------

        void StartChapterTwo(int day)
        {
            if (s.Clock.SeasonDay == 1) s.Story.Set("season_" + Seasons.Id(s.Clock.Season));
            if (!s.Story.Has(StoryFlags.ChapterOneDone)) return;
            s.Story.Set(StoryFlags.ChapterTwoStart);
            if (day > s.Db.Balance.seasonDays) s.Story.Set(StoryFlags.SecondSeason);
            if (s.Clock.Year > 1) s.Story.Set(StoryFlags.SecondYear);

            // Hai ngày sau khi người trước dọn vào thì chuyện tiếp theo tới
            if (s.Villagers.DaysAtHome("oliver") >= 2 && !s.Story.Has(StoryFlags.HungryTraveler))
            {
                PlaceVisitor(PropKinds.Traveler, s.World.Region.catX + 2, s.World.Region.catY - 1);
                s.Story.Set(StoryFlags.HungryTraveler);
            }
            if (s.Villagers.DaysAtHome("rosie") >= 2 && s.Villagers.HasHome("finn") && !s.Story.Has(StoryFlags.FinnSick))
            {
                PlaceHazel();
                s.Story.Set(StoryFlags.FinnSick);
            }
        }

        void PlaceVisitor(string kind, int x, int y)
        {
            int fx, fy;
            if (!s.World.IsFree(x, y) && s.World.NearestFree(x, y, out fx, out fy)) { x = fx; y = fy; }
            s.World.AddProp(kind, 1, x, y);
        }

        // Hazel dựng nồi ở bìa rừng: ô đi tới được, sát rừng rậm, gần ngang Cây Mẹ
        void PlaceHazel()
        {
            var r = s.World.Region;
            var reach = s.World.Reachable();
            int best = -1, bestScore = int.MaxValue;
            for (int i = 0; i < reach.Length; i++)
            {
                int x = i % r.width, y = i / r.width;
                bool edge = x <= r.borderSize + 1 || x >= r.width - r.borderSize - 2 || y <= r.borderSize + 1;
                if (!reach[i] || !edge || !s.World.IsFree(x, y) || s.World.Tile(x, y).tilled || s.World.IsDoorstep(x, y)) continue;
                int score = Math.Abs(y - r.treeY + 3);
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            if (best >= 0) s.World.AddProp(PropKinds.HazelCamp, 1, best % r.width, best / r.width);
            else PlaceVisitor(PropKinds.HazelCamp, r.borderSize + 1, r.treeY - 3);
        }

        // Đưa một món cho lữ khách. Phải là món khác các lần trước.
        public bool WantsDish(ItemDef item) { return item.category == ItemCategory.Food && item.energy > 0 && !s.Story.Has("served_" + item.id); }

        public bool ServeDish(ItemDef item)
        {
            if (!WantsDish(item) || !s.Inventory.TryRemove(item.id, 1)) return false;
            s.Story.Set("served_" + item.id);
            s.Story.Add(StoryCounters.TravelerDish, 1);
            s.Events.Play(Sound.Gift);
            return true;
        }

        void Overgrow(int x, int y)
        {
            var t = s.World.Tile(x, y);
            if (s.World.BuildingAt(x, y) != null || t.tilled) return;
            t.node = s.World.Region.borderNodeId;
            t.hits = 0;
            s.World.NotifyChanged(x, y);
        }

        void Uncover(int x, int y)
        {
            var t = s.World.Tile(x, y);
            if (Landmarks.Is(t.node)) return;
            t.node = "";
            t.hits = 0;
            s.World.NotifyChanged(x, y);
        }

        void ClearFinnTrap()
        {
            s.World.RemoveProps(PropKinds.FinnTrap);
            s.World.RemoveProps(PropKinds.BootTrack);
        }
    }
}
