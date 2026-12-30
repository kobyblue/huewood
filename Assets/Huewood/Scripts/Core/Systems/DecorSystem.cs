using System;
using System.Linq;

namespace Huewood.Core
{
    // Đồ trang trí có hiệu ứng: đài phun nước tưới quanh nó, đèn trăng thêm năng lượng
    public class DecorSystem
    {
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly EnergySystem energy;

        public DecorSystem(GameDatabase db, WorldSystem world, EnergySystem energy, EventBus events)
        {
            this.db = db;
            this.world = world;
            this.energy = energy;
            events.Subscribe<DayStarted>(_ => StartDay());
        }

        void StartDay()
        {
            int bonus = world.Buildings.Select(b => db.Building(b.id).morningEnergy).DefaultIfEmpty(0).Max();
            if (bonus > 0) energy.Restore(bonus, energy.Full + bonus);
            foreach (var b in world.Buildings)
            {
                int radius = db.Building(b.id).waterRadius;
                if (radius == 0) continue;
                for (int y = b.y - radius; y <= b.y + radius; y++)
                for (int x = b.x - radius; x <= b.x + radius; x++)
                {
                    var t = world.Tile(x, y);
                    if (t == null || !t.tilled || t.watered) continue;
                    t.watered = true;
                    world.NotifyChanged(x, y);
                }
            }
        }
    }
}
