using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Toàn bộ nội dung của game, tra theo id. Không đổi trong lúc chơi nên không được lưu.
    public class GameDatabase
    {
        public BalanceDef Balance { get; private set; }
        public IReadOnlyList<ItemDef> Items { get; private set; }
        public IReadOnlyList<CropDef> Crops { get; private set; }
        public IReadOnlyList<ToolDef> Tools { get; private set; }
        public IReadOnlyList<ResourceNodeDef> Nodes { get; private set; }
        public IReadOnlyList<RegionDef> Regions { get; private set; }

        public IReadOnlyList<RecipeDef> Recipes { get; private set; }
        public IReadOnlyList<BuildingDef> Buildings { get; private set; }
        public IReadOnlyList<VillagerDef> Villagers { get; private set; }
        public IReadOnlyList<AnimalDef> Animals { get; private set; }
        public IReadOnlyList<DifficultyDef> Difficulties { get; private set; }
        public IReadOnlyList<QuestDef> Quests { get; private set; }
        public IReadOnlyList<GachaRewardDef> GachaRewards { get; private set; }
        public IReadOnlyList<CostumeDef> Costumes { get; private set; }
        public IReadOnlyList<DialogueScene> Scenes { get; private set; }

        readonly Dictionary<string, ItemDef> items;
        readonly Dictionary<string, CropDef> crops;
        readonly Dictionary<string, ResourceNodeDef> nodes;
        readonly Dictionary<string, RegionDef> regions;
        readonly Dictionary<string, ToolDef> tools;
        readonly Dictionary<string, BuildingDef> buildings;
        readonly Dictionary<string, VillagerDef> villagers;
        readonly Dictionary<string, AnimalDef> animals;
        readonly Dictionary<string, QuestDef> quests;
        readonly Dictionary<string, CostumeDef> costumes;
        readonly List<string> errors = new List<string>();

        public GameDatabase(GameContent c)
        {
            Balance = c.Balance;
            Items = c.Items.OrderBy(i => i.order).ToList();
            Crops = c.Crops.OrderBy(i => i.order).ToList();
            Tools = c.Tools.OrderBy(t => t.order).ThenBy(t => t.level).ToList();
            Nodes = c.Nodes.ToList();
            Regions = c.Regions.ToList();
            Recipes = c.Recipes.OrderBy(r => r.order).ToList();
            Buildings = c.Buildings.ToList();
            Villagers = c.Villagers.OrderBy(v => v.order).ToList();
            Animals = c.Animals.ToList();
            Difficulties = c.Difficulties.OrderBy(d => d.order).ToList();
            Quests = c.Quests.OrderBy(q => q.order).ToList();
            GachaRewards = c.GachaRewards.OrderBy(g => g.tier).ThenBy(g => g.order).ToList();
            Costumes = c.Costumes.ToList();
            Scenes = c.Scenes.ToList();

            items = Index("Vật phẩm", Items, i => i.id);
            crops = Index("Nông sản", Crops, c => c.id);
            tools = Index("Nông cụ", Tools, t => t.id);
            nodes = Index("Tài nguyên", Nodes, n => n.id);
            regions = Index("Vùng", Regions, r => r.id);
            buildings = Index("Công trình", Buildings, b => b.id);
            villagers = Index("Dân làng", Villagers, v => v.id);
            animals = Index("Thú rừng", Animals, a => a.id);
            quests = Index("Nhiệm vụ", Quests, q => q.id);
            costumes = Index("Trang phục", Costumes, x => x.id);
            Index("Phần thưởng", GachaRewards, g => g.id);
            Index("Công thức", Recipes, r => r.id);
            Index("Độ khó", Difficulties, d => d.id);
            Index("Cảnh", Scenes, x => x.Id);
        }

        // Trả về null nếu không có id đó
        public ItemDef Item(string id) { return Find(items, id); }
        public CropDef Crop(string id) { return Find(crops, id); }
        public ResourceNodeDef Node(string id) { return Find(nodes, id); }
        public RegionDef Region(string id) { return Find(regions, id); }
        public ToolDef Tool(string id) { return Find(tools, id); }
        public BuildingDef Building(string id) { return Find(buildings, id); }
        public VillagerDef Villager(string id) { return Find(villagers, id); }
        public AnimalDef Animal(string id) { return Find(animals, id); }
        public CostumeDef Costume(string id) { return Find(costumes, id); }
        public QuestDef Quest(string id) { return Find(quests, id); }

        // Id lạ thì trả về mức trung bình
        public DifficultyDef Difficulty(string id)
        {
            return Difficulties.FirstOrDefault(d => d.id == id) ?? Difficulties.FirstOrDefault(d => d.id == DefaultDifficulty) ?? new DifficultyDef();
        }

        public const string DefaultDifficulty = "normal";

        static T Find<T>(Dictionary<string, T> map, string id) where T : class
        {
            T value;
            return !string.IsNullOrEmpty(id) && map.TryGetValue(id, out value) ? value : null;
        }

        Dictionary<string, T> Index<T>(string kind, IEnumerable<T> defs, Func<T, string> idOf)
        {
            var map = new Dictionary<string, T>();
            foreach (var def in defs)
            {
                string id = idOf(def);
                if (string.IsNullOrEmpty(id)) errors.Add(kind + " có một mục chưa điền id.");
                else if (map.ContainsKey(id)) errors.Add(kind + " bị trùng id \"" + id + "\".");
                else map.Add(id, def);
            }
            return map;
        }

        // Liệt kê lỗi nhập liệu. Danh sách rỗng nghĩa là dữ liệu dùng được.
        public List<string> Validate()
        {
            var found = new List<string>(errors);
            Action<bool, string> check = (ok, message) => { if (!ok) found.Add(message); };

            foreach (var c in Crops)
            {
                string who = "Nông sản \"" + c.id + "\"";
                check(Item(c.seedItemId) != null, who + ": không có hạt giống \"" + c.seedItemId + "\".");
                check(Item(c.produceItemId) != null, who + ": không có vật phẩm thu hoạch \"" + c.produceItemId + "\".");
                check(c.days > 0 && c.yield > 0, who + ": days và yield phải lớn hơn 0.");
                check(c.regrowDays >= 0 && c.regrowDays < c.days, who + ": regrowDays phải nhỏ hơn days.");
            }
            foreach (var n in Nodes)
            {
                string who = "Tài nguyên \"" + n.id + "\"";
                check(Item(n.dropItemId) != null, who + ": không có vật phẩm rơi ra \"" + n.dropItemId + "\".");
                check(n.hits > 0, who + ": hits phải lớn hơn 0.");
            }
            foreach (var r in Regions)
            {
                string who = "Vùng \"" + r.id + "\"";
                check(r.width > 0 && r.height > 0, who + ": kích thước phải lớn hơn 0.");
                check(r.colorGoal > 0, who + ": colorGoal phải lớn hơn 0.");
                foreach (var id in new[] { r.borderNodeId, r.treeNodeId, r.rockNodeId })
                    check(Node(id) != null, who + ": không có tài nguyên \"" + id + "\".");
                check(r.treeX >= 1 && r.treeX < r.width - 1 && r.treeY >= 3 && r.treeY < r.height - 1, who + ": Cây Mẹ nằm sát mép hoặc ngoài bản đồ.");
                check(r.catX >= 0 && r.catX < r.width && r.catY >= 0 && r.catY < r.height, who + ": mèo nằm ngoài bản đồ.");
            }

            ValidateChapter(check);

            if (Balance == null) found.Add("Thiếu Balance (các con số chung).");
            else
            {
                check(Region(Balance.startRegionId) != null, "Balance: không có vùng bắt đầu \"" + Balance.startRegionId + "\".");
                check(Balance.realMinutesPerDay > 0, "Balance: realMinutesPerDay phải lớn hơn 0.");
                check(Balance.dayEndHour > Balance.dayStartHour, "Balance: dayEndHour phải sau dayStartHour.");
                check(Balance.maxEnergy > 0, "Balance: maxEnergy phải lớn hơn 0.");
            }
            return found;
        }

        void ValidateChapter(Action<bool, string> check)
        {
            Action<string, IEnumerable<ItemStack>> checkItems = (who, stacks) =>
            {
                foreach (var s in stacks) check(Item(s.id) != null && s.count > 0, who + ": vật phẩm \"" + s.id + "\" không có hoặc số lượng sai.");
            };
            foreach (var r in Recipes)
            {
                string who = "Công thức \"" + r.id + "\"";
                check(Item(r.outputItemId) != null || Tool(r.outputToolId) != null, who + ": không có thành phẩm.");
                check(Item(r.unlockItemId) != null || !string.IsNullOrEmpty(r.unlockFlag), who + ": chưa ghi cách mở.");
                checkItems(who, r.ingredients);
            }
            foreach (var b in Buildings)
            {
                string who = "Công trình \"" + b.id + "\"";
                check(Item(b.id) != null, who + ": không có vật phẩm cùng id.");
                check(b.width > 0 && b.height > 0, who + ": kích thước phải lớn hơn 0.");
                check(string.IsNullOrEmpty(b.replaces) || Building(b.replaces) != null, who + ": không có công trình \"" + b.replaces + "\" để dựng lên.");
                check(b.durability == 0 || Item(b.repairItemId) != null, who + ": không có vật phẩm để sửa.");
            }
            foreach (var v in Villagers)
            {
                checkItems("Dân làng \"" + v.id + "\"", v.huntRewards);
                check(string.IsNullOrEmpty(v.favoriteItemId) || Item(v.favoriteItemId) != null, "Dân làng \"" + v.id + "\": không có món thích \"" + v.favoriteItemId + "\".");
            }
            foreach (var c in Costumes) check(Villager(c.villagerId) != null, "Trang phục \"" + c.id + "\": không có dân làng \"" + c.villagerId + "\".");
            foreach (var g in GachaRewards)
                check(g.count > 0 && (g.seasonSeeds || Item(g.itemId) != null || Costume(g.costumeId) != null), "Phần thưởng \"" + g.id + "\": chưa ghi món nào.");
            foreach (GachaTier tier in Enum.GetValues(typeof(GachaTier)))
                check(GachaRewards.Count == 0 || GachaRewards.Any(g => g.tier == tier), "Vé may mắn: bậc " + tier + " chưa có phần thưởng nào.");
            foreach (var a in Animals) checkItems("Thú rừng \"" + a.id + "\"", a.drops);
            foreach (var d in Difficulties) check(d.raidMinDays <= d.raidMaxDays && (d.raidMinDays == 0 || d.raidMinDays >= 2), "Độ khó \"" + d.id + "\": raidMinDays phải từ 2 trở lên và không quá raidMaxDays.");
            foreach (var q in Quests)
            {
                string who = "Nhiệm vụ \"" + q.id + "\"";
                check(q.objectives.Length > 0, who + ": chưa có mục tiêu.");
                checkItems(who, q.rewards);
                foreach (var o in q.objectives)
                    check(o.kind != ObjectiveKind.Home || Villager(o.target) != null, who + ": không có dân làng \"" + o.target + "\".");
            }
            foreach (var x in Scenes)
            foreach (var error in x.Validate(this)) check(false, error);
        }
    }
}
