using System.Collections.Generic;

namespace Huewood.Core
{
    // Đưa bản lưu cũ lên phiên bản hiện tại và dọn những id không còn trong dữ liệu game
    public static class SaveUpgrader
    {
        // Trả về false nếu bản lưu không dùng được
        public static bool Prepare(GameState s, GameDatabase db)
        {
            if (s == null || s.version < 1 || s.version > GameState.CurrentVersion) return false;

            // Khi tăng CurrentVersion lên 2, thêm vào đây:
            // if (s.version == 1) { ...sửa dữ liệu...; s.version = 2; }

            if (s.clock == null || s.player == null || s.inventory == null || s.shop == null || s.world == null || s.story == null) return false;

            var current = db.Region(s.world.currentRegionId);
            if (current == null || !s.world.regions.Exists(r => r.id == current.id)) return false;

            foreach (var region in s.world.regions)
            {
                var def = db.Region(region.id);
                if (def == null) continue; // vùng đã bị gỡ khỏi game: giữ nguyên, không dùng tới
                if (region.tiles == null || region.tiles.Length != def.width * def.height) return false;
                foreach (var t in region.tiles) CleanTile(t, db);
                region.buildings.RemoveAll(b => db.Building(b.id) == null);
                foreach (var b in region.buildings) CleanStacks(b.items, db);
            }
            CleanStacks(s.inventory.items, db);
            CleanStacks(s.shop.soldToday, db);
            CleanStacks(s.village.pantry, db);
            s.orders.lines.RemoveAll(o => db.Item(o.id) == null);
            s.gacha.costumes.RemoveAll(id => db.Costume(id) == null);
            s.villagers.RemoveAll(v => db.Villager(v.id) == null);
            foreach (var v in s.villagers) if (db.Costume(v.costumeId) == null) v.costumeId = "";
            s.animals.raiders.RemoveAll(id => db.Animal(id) == null);
            s.player.tools.RemoveAll(id => db.Tool(id) == null);
            ChooseForOldSave(s.story.flags);
            return true;
        }

        // Bản lưu từ trước khi có đoạn mở đầu: coi như đã cứu đứa trẻ
        static void ChooseForOldSave(List<string> flags)
        {
            if (flags.Contains(StoryFlags.IntroSeen) && !flags.Contains(StoryFlags.SavedChild) && !flags.Contains(StoryFlags.StoodStill)) flags.Add(StoryFlags.SavedChild);
        }

        static void CleanTile(TileState t, GameDatabase db)
        {
            if (!string.IsNullOrEmpty(t.node) && !Landmarks.Is(t.node) && db.Node(t.node) == null)
            {
                t.node = "";
                t.hits = 0;
            }
            if (!string.IsNullOrEmpty(t.crop) && db.Crop(t.crop) == null)
            {
                t.crop = "";
                t.growth = 0;
            }
        }

        static void CleanStacks(List<ItemStack> stacks, GameDatabase db)
        {
            stacks.RemoveAll(s => s.count <= 0 || db.Item(s.id) == null);
        }
    }
}
