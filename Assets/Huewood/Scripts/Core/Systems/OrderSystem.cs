using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Đơn hằng tuần: đầu mỗi tuần mèo đặt 3 món, trả gấp đôi. Bỏ qua không sao, tuần sau có đơn mới.
    public class OrderSystem
    {
        const int Lines = 3, WorthPerLine = 160;

        readonly OrderState state;
        readonly GameDatabase db;
        readonly ClockSystem clock;
        readonly InventorySystem inventory;
        readonly DifficultySystem difficulty;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;

        public OrderSystem(OrderState state, GameDatabase db, ClockSystem clock, InventorySystem inventory, DifficultySystem difficulty, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.clock = clock;
            this.inventory = inventory;
            this.difficulty = difficulty;
            this.story = story;
            this.events = events;
            this.rng = rng;
            events.Subscribe<DayStarted>(_ => { if (clock.IsWeekStart && story.Has(StoryFlags.ChapterOneDone)) Renew(); });
        }

        public IReadOnlyList<OrderLine> Current { get { return state.lines; } }

        // Số ngày còn lại của đơn, tính cả hôm nay
        public int DaysLeft { get { return 7 - (clock.SeasonDay - 1) % 7; } }

        // Những món kiếm được trong mùa này
        bool CanAsk(ItemDef item)
        {
            if (item.sellPrice <= 0) return false;
            if (item.category == ItemCategory.Produce) return db.Crops.Any(c => c.produceItemId == item.id && c.GrowsIn(clock.Season) && db.Item(c.seedItemId).buyPrice > 0);
            return item.category == ItemCategory.Material;
        }

        internal void Renew()
        {
            state.lines.Clear();
            state.madeOnDay = clock.Day;
            // Luôn có ít nhất một nông sản của mùa, còn lại là đồ nhặt, đồ săn hoặc nông sản khác
            var pool = db.Items.Where(CanAsk).OrderBy(_ => rng.Next()).ToList();
            var first = pool.FirstOrDefault(i => i.category == ItemCategory.Produce);
            if (first != null) { pool.Remove(first); pool.Insert(0, first); }
            foreach (var item in pool.Take(Lines))
                state.lines.Add(new OrderLine { id = item.id, count = Math.Max(1, Math.Min(15, (int)Math.Round(WorthPerLine / (float)item.sellPrice))) });
            if (state.lines.Count == 0) return;
            events.Say("Mèo có đơn đặt hàng mới cho tuần này.");
            story.Set(StoryFlags.FirstOrder);
        }

        // Gấp đôi giá bán, có tính độ khó, không bị giảm vì bán nhiều
        public int Pay(OrderLine line) { return 2 * line.count * ((db.Item(line.id).sellPrice * difficulty.Current.sellPercent + 50) / 100); }

        public bool Deliver(OrderLine line)
        {
            if (line.done) return false;
            if (!inventory.TryRemove(line.id, line.count)) return events.Fail("Chưa đủ hàng cho đơn này.");
            line.done = true;
            inventory.AddMoney(Pay(line));
            events.Play(Sound.Coin);
            events.Say("Giao đơn xong, nhận " + Pay(line).ToString("N0") + " xu.");
            story.Add(StoryCounters.OrderDone, 1);
            return true;
        }
    }
}
