using System.Collections.Generic;

namespace Huewood.Core
{
    // Bản đồ của vùng đang đứng. Mỗi vùng giữ trạng thái riêng trong bản lưu.
    public class WorldSystem
    {
        readonly WorldState state;
        readonly EventBus events;

        public RegionDef Region { get; private set; }
        public RegionState RegionState { get; private set; }

        public WorldSystem(WorldState state, GameDatabase db, EventBus events)
        {
            this.state = state;
            this.events = events;
            Region = db.Region(state.currentRegionId);
            RegionState = state.regions.Find(r => r.id == state.currentRegionId);
        }

        public IEnumerable<RegionState> AllRegions { get { return state.regions; } }

        public bool InMap(int x, int y) { return x >= 0 && y >= 0 && x < Region.width && y < Region.height; }

        // Trả về null nếu ngoài bản đồ
        public TileState Tile(int x, int y) { return InMap(x, y) ? RegionState.tiles[y * Region.width + x] : null; }

        public bool IsBlocked(int x, int y)
        {
            var t = Tile(x, y);
            return t == null || !string.IsNullOrEmpty(t.node);
        }

        // Gọi sau mỗi lần sửa một ô, để phần hình vẽ lại ô đó
        public void NotifyChanged(int x, int y) { events.Publish(new TileChanged { X = x, Y = y }); }
    }
}
