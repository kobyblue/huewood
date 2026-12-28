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

        readonly Dictionary<string, ItemDef> items;
        readonly Dictionary<string, CropDef> crops;
        readonly Dictionary<string, ResourceNodeDef> nodes;
        readonly Dictionary<string, RegionDef> regions;
        readonly List<string> errors = new List<string>();

        public GameDatabase(BalanceDef balance, IEnumerable<ItemDef> itemDefs, IEnumerable<CropDef> cropDefs,
            IEnumerable<ToolDef> toolDefs, IEnumerable<ResourceNodeDef> nodeDefs, IEnumerable<RegionDef> regionDefs)
        {
            Balance = balance;
            Items = itemDefs.OrderBy(i => i.order).ToList();
            Crops = cropDefs.OrderBy(c => c.order).ToList();
            Tools = toolDefs.OrderBy(t => t.order).ToList();
            Nodes = nodeDefs.ToList();
            Regions = regionDefs.ToList();

            items = Index("Vật phẩm", Items, i => i.id);
            crops = Index("Nông sản", Crops, c => c.id);
            Index("Nông cụ", Tools, t => t.id);
            nodes = Index("Tài nguyên", Nodes, n => n.id);
            regions = Index("Vùng", Regions, r => r.id);
        }

        // Trả về null nếu không có id đó
        public ItemDef Item(string id) { return Find(items, id); }
        public CropDef Crop(string id) { return Find(crops, id); }
        public ResourceNodeDef Node(string id) { return Find(nodes, id); }
        public RegionDef Region(string id) { return Find(regions, id); }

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
    }
}
