using System;
using System.Linq;

namespace Huewood.Core
{
    // Các phép dùng để thử game, gọi từ bảng God. Luôn đi qua luật thật, nên kết quả giống lúc chơi bình thường.
    public class GodTools
    {
        readonly GameSession s;

        public GodTools(GameSession session) { s = session; }

        // Từng đêm một: cây lớn, thú tới, nhà xây xong như khi ngủ thật
        public void SkipDays(int days)
        {
            for (int i = 0; i < days; i++) s.Clock.StartNextDay("Bảng God: sang ngày " + (s.Clock.Day + 1) + ".");
        }

        public void RaidTonight() { s.Animals.RaidTonight(); }

        // Thêm mỗi món thuộc loại này, không tính túi đầy
        public void Give(ItemCategory kind, int amount)
        {
            foreach (var item in s.Db.Items.Where(i => i.category == kind && !i.isBow && i.extraBagSlots == 0)) s.Inventory.Add(item.id, amount);
        }

        public void SetEnergy(int amount) { s.State.player.energy = amount; }

        void EachTile(Action<TileState> change)
        {
            var r = s.World.Region;
            for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++)
            {
                var t = s.World.Tile(x, y);
                if (!t.tilled) continue;
                change(t);
                s.World.NotifyChanged(x, y);
            }
        }

        public void RipenAll()
        {
            EachTile(t => { if (!string.IsNullOrEmpty(t.crop)) t.growth = Math.Max(t.growth, s.Db.Crop(t.crop).days); });
        }

        public void WaterAll() { EachTile(t => t.watered = true); }

        // Làm xong mọi mục tiêu của một nhiệm vụ, để cảnh tiếp theo tới lượt như bình thường
        public void Finish(QuestDef quest)
        {
            var objectives = quest.lastObjectiveIsEnough ? quest.objectives.Skip(quest.objectives.Length - 1) : quest.objectives;
            foreach (var o in objectives.Where(o => !s.Quests.IsMet(o)))
                switch (o.kind)
                {
                    case ObjectiveKind.Counter: s.Story.Add(o.target, o.count - s.Story.Count(o.target)); break;
                    case ObjectiveKind.Flag: Reach(o.target); break;
                    case ObjectiveKind.Home:
                        s.Villagers.Meet(o.target);
                        for (int tries = 0; tries < 5 && !s.Villagers.HasHome(o.target); tries++) if (!Build(BuildingKind.House)) break;
                        break;
                    case ObjectiveKind.Color: SetColor(o.count / 100f); break;
                    case ObjectiveKind.Fence:
                    case ObjectiveKind.Gate:
                        while (!s.Quests.IsMet(o) && Build(o.kind == ObjectiveKind.Gate ? BuildingKind.Gate : BuildingKind.Fence)) { }
                        break;
                }
        }

        void Reach(string flag)
        {
            var building = flag.StartsWith("built_") ? s.Db.Building(flag.Substring(6)) : null;
            if (building != null) { Build(building); return; }
            if (flag.StartsWith("seen_") && s.Director.HasScene(flag.Substring(5))) { PlayThrough(flag.Substring(5)); return; }
            if (flag == StoryFlags.FinnCured) { PlayThrough("finn_khoi_om"); return; }
            if (flag == StoryFlags.ChapterTwoDone) { PlayThrough("dem_dau_o_sanh"); return; }
            if (flag == "made_fever_potion") s.Inventory.Add("fever_potion", 1);
            s.Story.Set(flag);
            if (flag == StoryFlags.FinnRescued) s.Villagers.Meet("finn");
        }

        // Diễn hết một cảnh, luôn chọn câu đầu tiên
        void PlayThrough(string scene)
        {
            var run = s.Director.Play(scene);
            while (!run.Done) if (run.Choices.Count > 0) run.Choose(0); else run.Next();
        }

        // Bỏ qua chương 1 để thử chương 2. Phải đi qua đoạn mở đầu trước.
        public void SkipChapterOne()
        {
            for (int i = 0; i < 80 && !s.Story.Has(StoryFlags.ChapterTwoStart); i++)
            {
                for (var scene = s.Director.NextScene(); scene != null; scene = s.Director.NextScene()) PlayThrough(scene.Id);
                var next = s.Quests.Active.FirstOrDefault(q => !q.side);
                if (next != null) Finish(next);
                else SkipDays(1);
            }
        }

        public void JumpTo(Season season) { s.Clock.JumpTo(season); }

        // Ai có nhà cũng lên một cấp nghề
        public void LevelUp()
        {
            foreach (var v in s.Villagers.Met.ToList()) s.Villagers.AddAffinity(v.id, s.Villagers.PointsToNext(v.id));
        }

        public void FeedVillage()
        {
            s.Inventory.Add("carrot", 20);
            s.Meals.Store(s.Db.Item("carrot"), 20);
        }

        public void NewOrders() { s.Orders.Renew(); }
        public void AddTickets(int amount) { s.Gacha.AddTickets(amount); }
        public void AddShards(int amount) { s.Gacha.AddShards(amount); }
        public void GrowForage() { s.Forage.Grow(); }

        public void SetColor(float progress)
        {
            s.World.RegionState.colorPoints = (int)Math.Ceiling(s.World.Region.colorGoal * Math.Min(1f, progress));
            s.Quests.Refresh();
        }

        // Dựng ngay một công trình ở chỗ trống gần Cây Mẹ nhất. false = hết chỗ.
        bool Build(BuildingKind kind) { return Build(s.Db.Buildings.First(b => b.kind == kind)); }

        bool Build(BuildingDef def)
        {
            if (!string.IsNullOrEmpty(def.replaces)) return s.Buildings.PlaceFinished(def, 0, 0);
            var r = s.World.Region;
            int bestX = 0, bestY = 0, best = int.MaxValue;
            for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++)
            {
                int dx = x - r.treeX, dy = y - r.treeY, d = dx * dx + dy * dy;
                if (d < 16 || d >= best || !HasSpace(def, x, y)) continue;
                best = d;
                bestX = x;
                bestY = y;
            }
            return best < int.MaxValue && s.Buildings.PlaceFinished(def, bestX, bestY);
        }

        // Chừa một ô trống quanh công trình, và không đè lên đất đã cuốc
        bool HasSpace(BuildingDef def, int x, int y)
        {
            if (s.Buildings.WhyNot(def, x, y, null) != null) return false;
            for (int ty = y - 1; ty <= y + def.height; ty++)
            for (int tx = x - 1; tx <= x + def.width; tx++)
            {
                var t = s.World.Tile(tx, ty);
                if (t == null || t.tilled || s.World.BuildingAt(tx, ty) != null) return false;
            }
            return true;
        }
    }
}
