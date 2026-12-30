using System;

namespace Huewood.Core
{
    // Vị trí, đi lại, tầm với
    public class PlayerSystem
    {
        readonly PlayerState state;
        readonly BalanceDef balance;
        readonly WorldSystem world;

        public PlayerSystem(PlayerState state, BalanceDef balance, WorldSystem world, EventBus events)
        {
            this.state = state;
            this.balance = balance;
            this.world = world;
            events.Subscribe<DayStarted>(_ => { state.x = world.Region.treeX + 0.5f; state.y = world.Region.treeY - 0.7f; });
        }

        // Chỉ để thử game: đi nhanh gấp mấy lần. Không lưu.
        public float SpeedBoost = 1f;

        public float X { get { return state.x; } }
        public float Y { get { return state.y; } }
        public int TileX { get { return Floor(state.x); } }
        public int TileY { get { return Floor(state.y); } }

        public void Move(float dirX, float dirY, float dt)
        {
            float length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length < 0.01f) return;
            float speed = state.energy > 0 ? balance.walkSpeed : balance.tiredSpeed;
            speed *= SpeedBoost;
            float step = speed * dt / Math.Max(1f, length);
            float nx = state.x + dirX * step, ny = state.y + dirY * step;
            // Xét từng trục để đi trượt dọc theo vật cản được
            if (CanStand(nx, state.y)) state.x = nx;
            if (CanStand(state.x, ny)) state.y = ny;
        }

        public bool CanStand(float x, float y)
        {
            return !world.IsBlocked(Floor(x - halfW), Floor(y - halfH)) && !world.IsBlocked(Floor(x + halfW), Floor(y - halfH))
                && !world.IsBlocked(Floor(x - halfW), Floor(y + halfH)) && !world.IsBlocked(Floor(x + halfW), Floor(y + halfH));
        }

        const float halfW = 0.28f, halfH = 0.18f;

        // Người chơi có đang đứng lấn vào ô này không
        public bool Touches(int x, int y)
        {
            return state.x + halfW > x && state.x - halfW < x + 1 && state.y + halfH > y && state.y - halfH < y + 1;
        }

        public bool InReach(int x, int y) { return Math.Abs(x - TileX) <= 1 && Math.Abs(y - TileY) <= 1; }

        public bool NearCat { get { return Near(world.Region.catX + 0.5f, world.Region.catY + 0.5f, 1.8f); } }
        public bool NearMotherTree { get { return Near(world.Region.treeX + 0.5f, world.Region.treeY + 0.3f, 2.5f); } }

        public bool Near(float x, float y, float radius)
        {
            float dx = state.x - x, dy = state.y - y;
            return dx * dx + dy * dy <= radius * radius;
        }

        static int Floor(float v) { return (int)Math.Floor(v); }
    }
}
