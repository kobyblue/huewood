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
            s.Events.Subscribe<CounterChanged>(_ => s.State.story.busyDay = s.Clock.Day);
            s.Events.Subscribe<TileChanged>(_ => s.State.story.busyDay = s.Clock.Day);
            s.Events.Subscribe<FlagSet>(e => { if (e.Flag == StoryFlags.FinnRescued) ClearFinnTrap(); });
            s.Events.Subscribe<DayStarted>(e =>
            {
                int busy = s.State.story.busyDay;
                if (busy > 0 && busy < e.Day - 1) s.Story.Set(StoryFlags.IdleDay);
                FindFinnWhenReady(e.Day);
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
