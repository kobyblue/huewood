namespace Huewood.Core
{
    // Cuốc, gieo, tưới, lớn, thu hoạch
    public class FarmingSystem
    {
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly InventorySystem inventory;
        readonly EnergySystem energy;
        readonly StorySystem story;
        readonly EventBus events;

        public FarmingSystem(GameDatabase db, WorldSystem world, InventorySystem inventory, EnergySystem energy, StorySystem story, EventBus events)
        {
            this.story = story;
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
            if (!world.IsFree(x, y) || t.tilled || !energy.SpendHeavy(hoe)) return false;
            t.tilled = true;
            return Done(Sound.Hoe, x, y);
        }

        // Cúp phá ô đã cuốc về đất thường. Ô đang có cây thì giữ nguyên, để lỡ tay không mất cây.
        public bool Untill(ToolDef pickaxe, int x, int y)
        {
            var t = world.Tile(x, y);
            if (t == null || !t.tilled) return false;
            if (!string.IsNullOrEmpty(t.crop)) return events.Fail("Ô này đang có cây. Thu hoạch xong mới phá được.");
            if (!energy.SpendHeavy(pickaxe)) return false;
            t.tilled = false;
            t.watered = false;
            return Done(Sound.Hoe, x, y);
        }

        public bool Water(ToolDef can, int x, int y)
        {
            var t = world.Tile(x, y);
            if (t == null || !t.tilled || t.watered || !energy.SpendLight(can)) return false;
            t.watered = true;
            story.Add(StoryCounters.Water, 1);
            return Done(Sound.Water, x, y);
        }

        public bool Plant(CropDef crop, int x, int y)
        {
            if (!world.IsFree(x, y)) return false;
            var t = world.Tile(x, y);
            if (!t.tilled) return events.Fail("Cần cuốc đất trước khi gieo.");
            if (!string.IsNullOrEmpty(t.crop)) return false;
            if (!inventory.TryRemove(crop.seedItemId, 1))
                return events.Fail("Hết " + db.Item(crop.seedItemId).name.ToLower() + ". Mua thêm ở chỗ mèo nhé.");
            t.crop = crop.id;
            t.growth = 0;
            story.Add(StoryCounters.Plant, 1);
            return Done(Sound.Plant, x, y);
        }

        public bool Harvest(int x, int y)
        {
            var t = world.Tile(x, y);
            if (!IsRipe(t)) return false;
            var crop = db.Crop(t.crop);
            if (!inventory.HasRoom(crop.produceItemId, crop.yield)) return events.Fail(InventorySystem.FullMessage);
            t.crop = "";
            t.growth = 0;
            inventory.Add(crop.produceItemId, crop.yield);
            events.Say("+" + crop.yield + " " + db.Item(crop.produceItemId).name.ToLower());
            events.Publish(new CropHarvested { Crop = crop, Amount = crop.yield });
            story.Add(StoryCounters.Harvest, 1);
            return Done(Sound.Harvest, x, y);
        }

        public bool IsRipe(TileState t)
        {
            var crop = t == null ? null : db.Crop(t.crop);
            return crop != null && t.growth >= crop.days;
        }

        // Cây trong ô này lớn thêm một ngày. Trả về false nếu không có cây hoặc cây đã chín.
        public bool GrowOneDay(int x, int y)
        {
            var t = world.Tile(x, y);
            if (t == null || string.IsNullOrEmpty(t.crop) || IsRipe(t)) return false;
            t.growth++;
            world.NotifyChanged(x, y);
            return true;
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
