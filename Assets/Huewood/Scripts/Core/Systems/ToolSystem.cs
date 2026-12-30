using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Nông cụ đang có, cấp nông cụ và độ mòn (chỉ ở mức khó).
    // Nông cụ mòn vẫn dùng được nhưng tốn gấp đôi năng lượng, nên người chơi không bao giờ bị kẹt.
    public class ToolSystem
    {
        public static readonly ItemStack[] RepairCost = { new ItemStack { id = "wood", count = 2 }, new ItemStack { id = "stone", count = 1 } };

        readonly PlayerState state;
        readonly GameDatabase db;
        readonly InventorySystem inventory;
        readonly DifficultySystem difficulty;
        readonly EventBus events;

        public ToolSystem(PlayerState state, GameDatabase db, InventorySystem inventory, DifficultySystem difficulty, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.inventory = inventory;
            this.difficulty = difficulty;
            this.events = events;
        }

        public bool Owns(ToolDef tool) { return tool.level <= 1 || state.tools.Contains(tool.id); }

        // Cấp cao nhất của mỗi loại
        public IEnumerable<ToolDef> InHand
        {
            get { return db.Tools.Where(t => Owns(t) && !db.Tools.Any(o => o.kind == t.kind && o.level > t.level && Owns(o))); }
        }

        public ToolDef Best(ToolKind kind) { return InHand.First(t => t.kind == kind); }

        public void Add(ToolDef tool)
        {
            if (Owns(tool)) return;
            state.tools.Add(tool.id);
            events.Publish(new InventoryChanged());
        }

        // ---------- Độ mòn ----------

        int Durability(ToolDef tool) { return difficulty.Current.toolDurability * tool.level; }

        // 1 = mới, 0 = mòn. Các mức khác luôn là 1.
        public float Condition(ToolDef tool)
        {
            int max = Durability(tool);
            if (max == 0) return 1f;
            float left = 1f - InventorySystem.CountIn(state.toolUses, tool.id) / (float)max;
            return left < 0f ? 0f : left;
        }

        public bool IsWorn(ToolDef tool) { return Condition(tool) <= 0f; }

        public int EnergyCost(ToolDef tool) { return IsWorn(tool) ? tool.energyCost * 2 : tool.energyCost; }

        public void Wear(ToolDef tool)
        {
            if (Durability(tool) == 0 || IsWorn(tool)) return;
            InventorySystem.AddTo(state.toolUses, tool.id, 1);
            if (IsWorn(tool)) events.Say(tool.name + " mòn rồi, dùng sẽ tốn gấp đôi năng lượng. Sửa ở bàn chế tạo.");
        }

        public bool Repair(ToolDef tool)
        {
            if (Condition(tool) >= 1f) return false;
            if (!inventory.TryRemoveAll(RepairCost)) return events.Fail("Cần 2 gỗ và 1 đá để sửa.");
            state.toolUses.RemoveAll(u => u.id == tool.id);
            events.Play(Sound.Build);
            return true;
        }
    }
}
