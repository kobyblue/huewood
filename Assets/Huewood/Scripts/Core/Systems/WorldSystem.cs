using System.Collections.Generic;

namespace Huewood.Core
{
    // Bản đồ của vùng đang đứng. Mỗi vùng giữ trạng thái riêng trong bản lưu.
    public class WorldSystem
    {
        readonly WorldState state;
        readonly GameDatabase db;
        readonly EventBus events;

        public RegionDef Region { get; private set; }
        public RegionState RegionState { get; private set; }

        public WorldSystem(WorldState state, GameDatabase db, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.events = events;
            Region = db.Region(state.currentRegionId);
            RegionState = state.regions.Find(r => r.id == state.currentRegionId);
        }

        public IEnumerable<RegionState> AllRegions { get { return state.regions; } }

        public bool InMap(int x, int y) { return x >= 0 && y >= 0 && x < Region.width && y < Region.height; }

        // Trả về null nếu ngoài bản đồ
        public TileState Tile(int x, int y) { return InMap(x, y) ? RegionState.tiles[y * Region.width + x] : null; }

        // Không đi qua được
        public bool IsBlocked(int x, int y)
        {
            var t = Tile(x, y);
            if (t == null || !string.IsNullOrEmpty(t.node)) return true;
            var b = BuildingAt(x, y);
            if (b != null && db.Building(b.id).kind != BuildingKind.Gate) return true;
            return RegionState.props.Exists(p => p.x == x && p.y == y && PropKinds.IsSolid(p.kind));
        }

        // Trống hẳn: không có cây, đá, công trình hay vật của cốt truyện
        public bool IsFree(int x, int y)
        {
            var t = Tile(x, y);
            return t != null && string.IsNullOrEmpty(t.node) && BuildingAt(x, y) == null && !HasStoryProp(x, y);
        }

        // Ô người chơi thức dậy, luôn phải để trống
        public bool IsWakeSpot(int x, int y) { return x == Region.treeX && y == Region.treeY - 1; }

        // ---------- Công trình ----------

        public IReadOnlyList<BuildingState> Buildings { get { return RegionState.buildings; } }

        public BuildingState BuildingAt(int x, int y)
        {
            foreach (var b in RegionState.buildings)
            {
                var def = db.Building(b.id);
                if (x >= b.x && x < b.x + def.width && y >= b.y && y < b.y + def.height) return b;
            }
            return null;
        }

        // Ô ngay trước cửa nhà
        public bool IsDoorstep(int x, int y)
        {
            return RegionState.buildings.Exists(b => db.Building(b.id).kind == BuildingKind.House && x == b.x + db.Building(b.id).width / 2 && y == b.y - 1);
        }

        // ---------- Vật của cốt truyện ----------

        public IReadOnlyList<PropState> Props { get { return RegionState.props; } }

        // Dấu chân thú thì cứ cuốc hay xây đè lên, các vật khác thì không
        public bool HasStoryProp(int x, int y) { return RegionState.props.Exists(p => p.x == x && p.y == y && p.kind != PropKinds.BeastTrack); }

        public PropState PropAt(int x, int y) { return RegionState.props.Find(p => p.x == x && p.y == y); }

        public void AddProp(string kind, int number, int x, int y)
        {
            RegionState.props.Add(new PropState { kind = kind, number = number, x = x, y = y });
            events.Publish(new PropsChanged());
        }

        public void RemoveProps(string kind)
        {
            if (RegionState.props.RemoveAll(p => p.kind == kind) > 0) events.Publish(new PropsChanged());
        }

        // Ô trống gần (x, y) nhất, chưa trồng trọt. Trả về false nếu cả vùng không còn ô nào.
        public bool NearestFree(int x, int y, out int foundX, out int foundY)
        {
            foundX = foundY = 0;
            int best = int.MaxValue;
            for (int ty = 0; ty < Region.height; ty++)
            for (int tx = 0; tx < Region.width; tx++)
            {
                int d = (tx - x) * (tx - x) + (ty - y) * (ty - y);
                if (d >= best || !IsFree(tx, ty) || Tile(tx, ty).tilled) continue;
                best = d;
                foundX = tx;
                foundY = ty;
            }
            return best < int.MaxValue;
        }

        // Các ô đi bộ tới được từ chỗ thức dậy, không tính cổng và rào
        public bool[] Reachable()
        {
            int w = Region.width;
            var seen = new bool[w * Region.height];
            var queue = new Queue<int>();
            int start = (Region.treeY - 1) * w + Region.treeX;
            seen[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int x = i % w + (d == 0 ? 1 : d == 1 ? -1 : 0), y = i / w + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (IsBlocked(x, y) || seen[y * w + x]) continue;
                    seen[y * w + x] = true;
                    queue.Enqueue(y * w + x);
                }
            }
            return seen;
        }

        public void RemoveProp(PropState prop)
        {
            if (RegionState.props.Remove(prop)) events.Publish(new PropsChanged());
        }

        // Gọi sau mỗi lần sửa một ô, để phần hình vẽ lại ô đó
        public void NotifyChanged(int x, int y) { events.Publish(new TileChanged { X = x, Y = y }); }
    }

    public static class PropKinds
    {
        public const string BootTrack = "boot_track";     // dấu ủng của Finn
        public const string BeastTrack = "beast_track";   // dấu chân thú lớn
        public const string FinnTrap = "finn_trap";       // Finn kẹt trong bẫy
        public const string Mushroom = "mushroom";        // ba loại này trùng id vật phẩm, hái được
        public const string Herb = "herb";
        public const string NightBell = "night_bell";
        public const string Traveler = "traveler";        // lữ khách đói, cạnh cửa hàng
        public const string HazelCamp = "hazel_camp";     // người hái thuốc ở bìa rừng

        public static bool IsSolid(string kind) { return kind == FinnTrap || kind == Traveler || kind == HazelCamp; }
        public static bool IsForage(string kind) { return kind == Mushroom || kind == Herb || kind == NightBell; }
    }
}
