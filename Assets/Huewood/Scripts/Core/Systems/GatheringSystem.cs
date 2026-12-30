namespace Huewood.Core
{
    // Chặt cây, đập đá, sau này là đào quặng, lấy đất sét
    public class GatheringSystem
    {
        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly InventorySystem inventory;
        readonly EnergySystem energy;
        readonly StorySystem story;
        readonly EventBus events;

        public GatheringSystem(GameDatabase db, WorldSystem world, InventorySystem inventory, EnergySystem energy, StorySystem story, EventBus events)
        {
            this.story = story;
            this.db = db;
            this.world = world;
            this.inventory = inventory;
            this.energy = energy;
            this.events = events;
        }

        public bool Hit(ToolDef tool, int x, int y)
        {
            var t = world.Tile(x, y);
            var node = t == null ? null : db.Node(t.node);
            if (node == null || node.tool != tool.kind) return false;
            if (tool.level < node.requiredLevel) return events.Fail(node.tooHardMessage);
            if (!inventory.HasRoom(node.dropItemId, node.dropAmount)) return events.Fail(InventorySystem.FullMessage);

            // Năng lượng trừ ở nhát đầu tiên, các nhát sau không tốn thêm
            if (t.hits == 0 && !energy.SpendHeavy(tool)) return false;
            t.hits++;
            if (t.hits >= node.hits)
            {
                story.Add(StoryCounters.Clear + node.id, 1);
                t.node = "";
                t.hits = 0;
                inventory.Add(node.dropItemId, node.dropAmount);
                story.Add(StoryCounters.Gather + node.dropItemId, node.dropAmount);
                events.Say("+" + node.dropAmount + " " + db.Item(node.dropItemId).name.ToLower());
            }
            events.Play(Sound.Chop);
            world.NotifyChanged(x, y);
            return true;
        }
    }
}
