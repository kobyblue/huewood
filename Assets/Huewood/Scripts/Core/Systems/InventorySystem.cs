using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    public enum BagSort { Kind, Name, Count }

    // Túi đồ và tiền
    public class InventorySystem
    {
        public const string FullMessage = "Túi đầy rồi. Cất bớt vào rương hoặc bán cho mèo nhé.";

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
        public IReadOnlyList<ItemStack> Items { get { return state.items; } }

        public int Count(string itemId) { return CountIn(state.items, itemId); }

        // Luôn nhận, kể cả khi túi đầy, để phần thưởng không bao giờ bị mất.
        // Việc nào có thể chờ được thì hỏi HasRoom trước.
        public void Add(string itemId, int amount)
        {
            if (amount <= 0) return;
            AddTo(state.items, itemId, amount);
            events.Publish(new InventoryChanged());
            events.Publish(new ItemAdded { Item = db.Item(itemId), Amount = amount });
        }

        // Chỉ trừ khi có đủ
        public bool TryRemove(string itemId, int amount)
        {
            if (amount <= 0 || Count(itemId) < amount) return false;
            AddTo(state.items, itemId, -amount);
            events.Publish(new InventoryChanged());
            return true;
        }

        public bool HasAll(IEnumerable<ItemStack> stacks) { return stacks.All(s => Count(s.id) >= s.count); }

        public bool TryRemoveAll(IEnumerable<ItemStack> stacks)
        {
            if (!HasAll(stacks)) return false;
            foreach (var s in stacks) TryRemove(s.id, s.count);
            return true;
        }

        // ---------- Sức chứa ----------

        public int Slots { get { return db.Balance.bagSlots + state.items.Sum(s => db.Item(s.id).extraBagSlots); } }
        public int UsedSlots { get { return SlotsOf(state.items); } }

        public bool HasRoom(string itemId, int amount) { return Fits(state.items, itemId, amount, Slots); }

        // Đồ kỷ niệm không chiếm chỗ
        internal int SlotsOf(List<ItemStack> stacks) { return stacks.Sum(s => SlotsFor(s.id, s.count)); }

        internal bool Fits(List<ItemStack> stacks, string itemId, int amount, int slots)
        {
            int have = CountIn(stacks, itemId);
            int extra = SlotsFor(itemId, have + amount) - SlotsFor(itemId, have);
            return extra <= 0 || SlotsOf(stacks) + extra <= slots;
        }

        int SlotsFor(string itemId, int count)
        {
            if (db.Item(itemId).category == ItemCategory.Keepsake) return 0;
            return (count + db.Balance.stackSize - 1) / db.Balance.stackSize;
        }

        public void Sort(BagSort by)
        {
            var sorted = by == BagSort.Count ? state.items.OrderByDescending(s => s.count).ThenBy(s => db.Item(s.id).order)
                : by == BagSort.Name ? state.items.OrderBy(s => db.Item(s.id).name, StringComparer.CurrentCulture)
                : state.items.OrderBy(s => db.Item(s.id).order);
            var list = sorted.ToList();
            state.items.Clear();
            state.items.AddRange(list);
            events.Publish(new InventoryChanged());
        }

        // Đánh rơi một món bất kỳ, trừ đồ kỷ niệm. Trả về null nếu không có gì để rơi.
        public ItemDef LoseOne()
        {
            var loose = state.items.Where(s => db.Item(s.id).category != ItemCategory.Keepsake).ToList();
            if (loose.Count == 0) return null;
            var item = db.Item(loose[new Random().Next(loose.Count)].id);
            TryRemove(item.id, 1);
            return item;
        }

        // Chuyển đồ giữa túi và rương. Không phát ItemAdded, vì đây không phải đồ mới nhặt.
        internal bool Transfer(List<ItemStack> chest, string itemId, int amount, bool toChest)
        {
            var from = toChest ? state.items : chest;
            var to = toChest ? chest : state.items;
            if (amount <= 0 || CountIn(from, itemId) < amount) return false;
            if (!Fits(to, itemId, amount, toChest ? db.Balance.chestSlots : Slots)) return events.Fail(toChest ? "Rương đầy rồi." : FullMessage);
            AddTo(from, itemId, -amount);
            AddTo(to, itemId, amount);
            events.Publish(new InventoryChanged());
            return true;
        }

        public int BestWinterEnergy { get { return state.items.Select(s => db.Item(s.id).winterEnergy).DefaultIfEmpty(0).Max(); } }

        // ---------- Tiền ----------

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
