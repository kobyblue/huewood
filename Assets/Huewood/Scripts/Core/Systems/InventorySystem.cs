using System.Collections.Generic;

namespace Huewood.Core
{
    // Túi đồ và tiền
    public class InventorySystem
    {
        readonly InventoryState state;
        readonly GameDatabase db;
        readonly EventBus events;

        public InventorySystem(InventoryState state, GameDatabase db, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.events = events;
        }

        public int Money { get { return state.money; } }

        public int Count(string itemId) { return CountIn(state.items, itemId); }

        public void Add(string itemId, int amount)
        {
            if (amount <= 0) return;
            AddTo(state.items, itemId, amount);
            events.Publish(new ItemAdded { Item = db.Item(itemId), Amount = amount });
        }

        // Chỉ trừ khi có đủ
        public bool TryRemove(string itemId, int amount)
        {
            if (amount <= 0 || Count(itemId) < amount) return false;
            AddTo(state.items, itemId, -amount);
            return true;
        }

        public void AddMoney(int amount) { state.money += amount; }

        public bool TrySpend(int amount)
        {
            if (state.money < amount) return false;
            state.money -= amount;
            return true;
        }

        // Dùng chung cho mọi danh sách ItemStack trong bản lưu
        internal static int CountIn(List<ItemStack> stacks, string itemId)
        {
            var stack = stacks.Find(s => s.id == itemId);
            return stack == null ? 0 : stack.count;
        }

        internal static void AddTo(List<ItemStack> stacks, string itemId, int amount)
        {
            var stack = stacks.Find(s => s.id == itemId);
            if (stack == null) stacks.Add(stack = new ItemStack { id = itemId });
            stack.count += amount;
            if (stack.count <= 0) stacks.Remove(stack);
        }
    }
}
