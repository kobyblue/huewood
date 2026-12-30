using System;

namespace Huewood.Core
{
    // Một nhân vật hay con thú tự đi loanh quanh một chỗ
    public class Walker
    {
        public float X, Y;
        public float DirX, DirY;       // hướng đang đi, 0 = đứng yên
        public bool Walking { get { return DirX != 0f || DirY != 0f; } }

        float wait;

        public void Tick(float dt, WorldSystem world, Random rng, float homeX, float homeY, float radius, float speed)
        {
            wait -= dt;
            if (wait <= 0f)
            {
                if (Walking) Stop(1.5f + (float)rng.NextDouble() * 3f);
                else
                {
                    double angle = rng.NextDouble() * Math.PI * 2;
                    float hx = homeX - X, hy = homeY - Y, far = (float)Math.Sqrt(hx * hx + hy * hy);
                    if (far > radius) { DirX = hx / far; DirY = hy / far; }
                    else { DirX = (float)Math.Cos(angle); DirY = (float)Math.Sin(angle); }
                    wait = 0.6f + (float)rng.NextDouble() * 1.2f;
                }
            }
            if (Walking && !Step(dt * speed, world)) Stop(0.5f);
        }

        public void Run(float dirX, float dirY, float dt, WorldSystem world, float speed)
        {
            DirX = dirX;
            DirY = dirY;
            wait = 0.3f;
            Step(dt * speed, world);
        }

        void Stop(float seconds) { DirX = DirY = 0f; wait = seconds; }

        bool Step(float length, WorldSystem world)
        {
            float nx = X + DirX * length, ny = Y + DirY * length;
            bool moved = false;
            if (Open(world, nx, Y)) { X = nx; moved = true; }
            if (Open(world, X, ny)) { Y = ny; moved = true; }
            return moved;
        }

        static bool Open(WorldSystem world, float x, float y)
        {
            int tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
            return !world.IsBlocked(tx, ty) && world.BuildingAt(tx, ty) == null;
        }
    }
}
