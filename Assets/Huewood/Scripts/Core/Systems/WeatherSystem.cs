namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì bản lưu ghi enum bằng số thứ tự.
    public enum WeatherKind { Clear, Rain }

    // Thời tiết. Mưa tưới hết đất đã cuốc. Hiện chỉ đổi được bằng bảng God, game chưa tự đổi thời tiết.
    public class WeatherSystem
    {
        readonly ClockState state;
        readonly WorldSystem world;

        public WeatherSystem(ClockState state, WorldSystem world, EventBus events)
        {
            this.state = state;
            this.world = world;
            events.Subscribe<DayStarted>(_ => WaterAll());
            events.Subscribe<TileChanged>(e => Water(e.X, e.Y));
        }

        public WeatherKind Current { get { return state.weather; } }

        public void Set(WeatherKind kind)
        {
            state.weather = kind;
            WaterAll();
        }

        void WaterAll()
        {
            for (int y = 0; y < world.Region.height; y++)
            for (int x = 0; x < world.Region.width; x++)
                Water(x, y);
        }

        void Water(int x, int y)
        {
            var t = world.Tile(x, y);
            if (Current != WeatherKind.Rain || !t.tilled || t.watered) return;
            t.watered = true;
            world.NotifyChanged(x, y);
        }
    }
}
