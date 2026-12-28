namespace Huewood.Core
{
    // Cuốc, gieo, tưới, lớn, thu hoạch
    public class FarmingSystem
    {
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly InventorySystem inventory;
        readonly EnergySystem energy;
        readonly EventBus events;

        public FarmingSystem(GameDatabase db, WorldSystem world, InventorySystem inventory, EnergySystem energy, EventBus events)
        {
            this.db = db;
            this.world = world;
            this.inventory = inventory;
            this.energy = energy;
            this.events = events;
            events.Subscribe<DayStarted>(_ => GrowOvernight());
        }

        public bool Till(ToolDef hoe, int x, int y)
        {
            var t = world.Tile(x, y);
            if (world.IsBlocked(x, y) || t.tilled || !energy.SpendHeavy(hoe.energyCost)) return false;
            t.tilled = true;
            return Done(Sound.Hoe, x, y);
        }

        public bool Water(ToolDef can, int x, int y)
        {
            var t = world.Tile(x, y);
            if (t == null || !t.tilled || t.watered || !energy.SpendLight(can.energyCost)) return false;
            t.watered = true;
            return Done(Sound.Water, x, y);
        }

        public bool Plant(CropDef crop, int x, int y)
        {
            if (world.IsBlocked(x, y)) return false;
            var t = world.Tile(x, y);
            if (!t.tilled) return events.Fail("Cần cuốc đất trước khi gieo.");
            if (!string.IsNullOrEmpty(t.crop)) return false;
            if (!inventory.TryRemove(crop.seedItemId, 1))
                return events.Fail("Hết " + db.Item(crop.seedItemId).name.ToLower() + ". Mua thêm ở chỗ mèo nhé.");
            t.crop = crop.id;
            t.growth = 0;
            return Done(Sound.Plant, x, y);
        }

        public bool Harvest(int x, int y)
        {
            var t = world.Tile(x, y);
            if (!IsRipe(t)) return false;
            var crop = db.Crop(t.crop);
            t.crop = "";
            t.growth = 0;
            inventory.Add(crop.produceItemId, crop.yield);
            events.Say("+" + crop.yield + " " + db.Item(crop.produceItemId).name.ToLower());
            events.Publish(new CropHarvested { Crop = crop, Amount = crop.yield });
            return Done(Sound.Harvest, x, y);
        }

        public bool IsRipe(TileState t)
        {
            var crop = t == null ? null : db.Crop(t.crop);
            return crop != null && t.growth >= crop.days;
        }

        // 0 = mới gieo, 1 = nảy mầm, 2 = gần chín, 3 = chín
        public int Stage(TileState t)
        {
            int days = db.Crop(t.crop).days;
            if (t.growth >= days) return 3;
            if (t.growth == 0) return 0;
            return t.growth * 2 >= days ? 2 : 1;
        }

        // Tính cho mọi vùng, kể cả vùng người chơi không đứng
        void GrowOvernight()
        {
            foreach (var region in world.AllRegions)
            foreach (var t in region.tiles)
            {
                if (t.watered && !string.IsNullOrEmpty(t.crop)) t.growth++;
                t.watered = false;
            }
        }

        bool Done(Sound sound, int x, int y)
        {
            events.Play(sound);
            world.NotifyChanged(x, y);
            return true;
        }
    }
}
