using System;

namespace Huewood.Core
{
    // Đặt, dời, cất, sửa công trình và cất đồ vào rương
    public class BuildingSystem
    {
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly PlayerSystem player;
        readonly InventorySystem inventory;
        readonly StorySystem story;
        readonly EventBus events;

        public BuildingSystem(GameDatabase db, WorldSystem world, PlayerSystem player, InventorySystem inventory, StorySystem story, EventBus events)
        {
            this.db = db;
            this.world = world;
            this.player = player;
            this.inventory = inventory;
            this.story = story;
            this.events = events;
            events.Subscribe<DayStarted>(_ => BuildOvernight());
        }

        public BuildingDef Def(BuildingState b) { return db.Building(b.id); }

        // Ô góc dưới bên trái khi người chơi nhắm vào ô (x, y): công trình lớn mọc ra phía xa người chơi
        public void Origin(BuildingDef def, int x, int y, out int originX, out int originY)
        {
            var site = Site(def);
            if (site != null) { originX = site.x; originY = site.y; return; }
            originX = x > player.TileX ? x : x < player.TileX ? x - def.width + 1 : x - def.width / 2;
            originY = y < player.TileY ? y - def.height + 1 : y;
        }

        // Công trình phải dựng lên trên một công trình khác thì đây là chỗ đó. null = không cần, hoặc chưa có.
        BuildingState Site(BuildingDef def)
        {
            if (string.IsNullOrEmpty(def.replaces)) return null;
            foreach (var b in world.Buildings) if (b.id == def.replaces && b.nightsLeft == 0) return b;
            return null;
        }

        string WhyNotOnSite(BuildingDef def, BuildingState site)
        {
            if (site == null) return "Cần có " + db.Item(def.replaces).name.ToLower() + " trước.";
            bool near = player.TileX >= site.x - 3 && player.TileX < site.x + def.width + 3 && player.TileY >= site.y - 3 && player.TileY < site.y + def.height + 3;
            return near ? null : "Lại gần " + db.Item(def.replaces).name.ToLower() + " rồi hãy dựng.";
        }

        // Lý do không đặt được, null = đặt được. moving: công trình đang dời, không tự vướng chính nó.
        public string WhyNot(BuildingDef def, int x, int y, BuildingState moving)
        {
            if (moving == null && !string.IsNullOrEmpty(def.replaces)) return WhyNotOnSite(def, Site(def));
            for (int ty = y; ty < y + def.height; ty++)
            for (int tx = x; tx < x + def.width; tx++)
            {
                var t = world.Tile(tx, ty);
                if (t == null || !string.IsNullOrEmpty(t.node) || world.HasStoryProp(tx, ty)) return "Chỗ này còn vướng.";
                var other = world.BuildingAt(tx, ty);
                if (other != null && other != moving) return "Chỗ này đã có công trình.";
                if (!string.IsNullOrEmpty(t.crop)) return "Ô này đang có cây trồng.";
                if (world.IsWakeSpot(tx, ty)) return "Chừa chỗ này ra, sáng nào bạn cũng thức dậy ở đây.";
                if (def.kind != BuildingKind.Gate && player.Touches(tx, ty)) return "Bạn đang đứng ở đó.";
            }
            return null;
        }

        // Lấy một món trong túi ra đặt
        public bool Place(BuildingDef def, int x, int y)
        {
            string problem = WhyNot(def, x, y, null);
            if (problem != null) return events.Fail(problem);
            if (!inventory.TryRemove(def.id, 1)) return false;
            Add(def, x, y, def.nights);
            return true;
        }

        // Chỉ để thử game: dựng xong ngay, không cần món đó trong túi
        internal bool PlaceFinished(BuildingDef def, int x, int y)
        {
            var site = Site(def);
            if (site != null) { Add(def, site.x, site.y, 0); return true; }
            if (WhyNot(def, x, y, null) != null) return false;
            Add(def, x, y, 0);
            return true;
        }

        void Add(BuildingDef def, int x, int y, int nights)
        {
            Clear(def, x, y);
            var site = Site(def);
            if (site != null) world.RegionState.buildings.Remove(site);
            world.RegionState.buildings.Add(new BuildingState
            {
                uid = ++world.RegionState.lastBuildingId, id = def.id, x = x, y = y, hp = def.durability, nightsLeft = nights,
            });
            Changed();
            if (nights > 0) events.Say("Đã dựng khung. Ngủ " + (nights == 1 ? "một đêm" : nights + " đêm") + " là xong.");
            else story.Set("built_" + def.id);
        }

        public bool Move(BuildingState b, int x, int y)
        {
            string problem = WhyNot(Def(b), x, y, b);
            if (problem != null) return events.Fail(problem);
            Clear(Def(b), x, y);
            b.x = x;
            b.y = y;
            Changed();
            return true;
        }

        // Lý do không cất vào túi được, null = được
        public string WhyNotPickUp(BuildingState b)
        {
            var kind = Def(b).kind;
            if (kind == BuildingKind.House || kind == BuildingKind.Foundation || kind == BuildingKind.Hall) return "Công trình này chỉ dời được thôi.";
            if (b.nightsLeft > 0) return "Đang dựng dở.";
            if (b.items.Count > 0) return "Lấy hết đồ trong rương ra đã.";
            if (Def(b).durability > 0 && b.hp < Def(b).durability) return "Sửa lại rồi hãy cất.";
            return inventory.HasRoom(b.id, 1) ? null : InventorySystem.FullMessage;
        }

        public bool PickUp(BuildingState b)
        {
            string problem = WhyNotPickUp(b);
            if (problem != null) return events.Fail(problem);
            world.RegionState.buildings.Remove(b);
            inventory.Add(b.id, 1);
            Changed();
            return true;
        }

        // ---------- Rương ----------

        public bool Store(BuildingState chest, string itemId, int amount)
        {
            if (db.Item(itemId).category == ItemCategory.Keepsake) return events.Fail("Món này nên giữ bên mình.");
            return inventory.Transfer(chest.items, itemId, amount, true);
        }

        public bool Take(BuildingState chest, string itemId, int amount) { return inventory.Transfer(chest.items, itemId, amount, false); }

        public int UsedSlots(BuildingState chest) { return inventory.SlotsOf(chest.items); }

        // ---------- Độ bền ----------

        public bool IsDamaged(BuildingState b) { return b.hp < Def(b).durability; }

        public bool Repair(BuildingState b)
        {
            var def = Def(b);
            if (!IsDamaged(b)) return false;
            if (!inventory.TryRemove(def.repairItemId, def.repairAmount))
                return events.Fail("Cần " + def.repairAmount + " " + db.Item(def.repairItemId).name.ToLower() + " để sửa.");
            b.hp = def.durability;
            Changed();
            return true;
        }

        // Trả về true nếu bị phá hỏng hẳn
        internal bool Damage(BuildingState b, int amount)
        {
            b.hp = Math.Max(0, b.hp - amount);
            if (b.hp == 0) world.RegionState.buildings.Remove(b);
            events.Publish(new BuildingsChanged());
            return b.hp == 0;
        }

        // Công trình đang dựng dở, null = không có
        public BuildingState Unfinished { get { foreach (var b in world.Buildings) if (b.nightsLeft > 0) return b; return null; } }

        internal void FinishNow(BuildingState b)
        {
            b.nightsLeft = 0;
            story.Set("built_" + b.id);
            Changed();
        }

        // Oliver sửa mọi hàng rào bị hỏng. Trả về số đoạn đã sửa.
        internal int RepairAll()
        {
            int count = 0;
            foreach (var b in world.Buildings) if (IsDamaged(b)) { b.hp = Def(b).durability; count++; }
            if (count > 0) events.Publish(new BuildingsChanged());
            return count;
        }

        void BuildOvernight()
        {
            bool changed = false;
            foreach (var b in world.RegionState.buildings)
            {
                if (b.nightsLeft == 0) continue;
                b.nightsLeft--;
                changed = true;
                if (b.nightsLeft == 0) story.Set("built_" + b.id);
            }
            if (changed) events.Publish(new BuildingsChanged());
        }

        // Đất đã cuốc mà bỏ trống thì trở lại thành cỏ khi đặt công trình lên
        void Clear(BuildingDef def, int x, int y)
        {
            for (int ty = y; ty < y + def.height; ty++)
            for (int tx = x; tx < x + def.width; tx++)
            {
                var t = world.Tile(tx, ty);
                if (!t.tilled) continue;
                t.tilled = t.watered = false;
                world.NotifyChanged(tx, ty);
            }
        }

        void Changed()
        {
            events.Play(Sound.Build);
            events.Publish(new BuildingsChanged());
        }
    }
}
