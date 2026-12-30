using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Cửa hàng của mèo
    public class ShopSystem
    {
        readonly ShopState state;
        readonly GameDatabase db;
        readonly InventorySystem inventory;
        readonly DifficultySystem difficulty;
        readonly ClockSystem clock;
        readonly StorySystem story;
        readonly EventBus events;

        public ShopSystem(ShopState state, GameDatabase db, InventorySystem inventory, DifficultySystem difficulty, ClockSystem clock, StorySystem story, EventBus events)
        {
            this.clock = clock;
            this.story = story;
            this.difficulty = difficulty;
            this.state = state;
            this.db = db;
            this.inventory = inventory;
            this.events = events;
            events.Subscribe<DayStarted>(_ => state.soldToday.Clear());
        }

        public IEnumerable<ItemDef> ForSale { get { return db.Items.Where(Sells); } }

        // Hạt giống bán theo mùa, món mới bán theo chương, bản thiết kế mua rồi thì thôi
        public bool Sells(ItemDef item)
        {
            if (item.buyPrice <= 0 || (!string.IsNullOrEmpty(item.shopFlag) && !story.Has(item.shopFlag))) return false;
            if (item.category == ItemCategory.Blueprint) return !story.Has(item.blueprintFlag);
            return item.category != ItemCategory.Seed || db.Crops.All(c => c.seedItemId != item.id || c.GrowsIn(clock.Season));
        }

        // Hạt giống mèo đang bán, tức là gieo được trong mùa này
        public List<ItemDef> SeasonSeeds { get { return ForSale.Where(i => i.category == ItemCategory.Seed).ToList(); } }

        // Những món người chơi đang có mà mèo chịu mua
        public IEnumerable<ItemDef> Sellable { get { return db.Items.Where(i => i.sellPrice > 0 && inventory.Count(i.id) > 0); } }

        public bool Buy(ItemDef item, int amount)
        {
            if (amount <= 0 || !Sells(item)) return false;
            if (item.category == ItemCategory.Blueprint)
            {
                if (!inventory.TrySpend(item.buyPrice)) return events.Fail("Không đủ tiền.");
                events.Play(Sound.Coin);
                story.Set(item.blueprintFlag);
                return true;
            }
            if (!inventory.HasRoom(item.id, amount)) return events.Fail(InventorySystem.FullMessage);
            if (!inventory.TrySpend(item.buyPrice * amount)) return events.Fail("Không đủ tiền.");
            inventory.Add(item.id, amount);
            events.Play(Sound.Coin);
            return true;
        }

        // Giá của món kế tiếp, đã tính giảm giá khi bán quá nhiều trong ngày
        public int NextSellPrice(ItemDef item) { return PriceAfter(item, SoldToday(item)); }

        public int SellValue(ItemDef item, int amount)
        {
            int sold = SoldToday(item), sum = 0;
            for (int i = 0; i < amount; i++) sum += PriceAfter(item, sold + i);
            return sum;
        }

        // Bán tối đa amount món, có ít hơn thì bán hết
        public bool Sell(ItemDef item, int amount)
        {
            amount = Math.Min(amount, inventory.Count(item.id));
            if (amount <= 0 || item.sellPrice <= 0) return false;
            int value = SellValue(item, amount);
            inventory.TryRemove(item.id, amount);
            inventory.AddMoney(value);
            InventorySystem.AddTo(state.soldToday, item.id, amount);
            events.Play(Sound.Coin);
            return true;
        }

        int SoldToday(ItemDef item) { return InventorySystem.CountIn(state.soldToday, item.id); }

        int PriceAfter(ItemDef item, int alreadySold)
        {
            // Làm tròn, để món rẻ như gỗ không mất cả một phần ba giá ở mức khó
            int price = (item.sellPrice * difficulty.Current.sellPercent + 50) / 100;
            return alreadySold < db.Balance.fullPriceLimit ? price : price * db.Balance.overLimitPercent / 100;
        }
    }
}
