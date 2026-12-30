using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    public class GachaResult
    {
        public GachaRewardDef Reward;
        public string Text;
        public string ItemId;        // null = trang phục hoặc mảnh sao
        public bool Duplicate;       // đã có rồi nên đổi thành mảnh sao
    }

    // Vé may mắn của mèo. Vé chỉ mua bằng xu trong game.
    public class GachaSystem
    {
        readonly GachaState state;
        readonly GameDatabase db;
        readonly InventorySystem inventory;
        readonly ShopSystem shop;
        readonly StorySystem story;
        readonly EventBus events;
        readonly Random rng;

        public GachaSystem(GachaState state, GameDatabase db, InventorySystem inventory, ShopSystem shop, StorySystem story, EventBus events, Random rng)
        {
            this.state = state;
            this.db = db;
            this.inventory = inventory;
            this.shop = shop;
            this.story = story;
            this.events = events;
            this.rng = rng;
            // Vé đầu tiên miễn phí
            events.Subscribe<FlagSet>(e => { if (e.Flag == OpenFlag) AddTickets(1); });
        }

        const string OpenFlag = "open_p2_3";

        public bool IsOpen { get { return story.Has(OpenFlag); } }
        public int Tickets { get { return state.tickets; } }
        public int Shards { get { return state.shards; } }

        // Còn nhiều nhất bao nhiêu lượt nữa thì chắc chắn ra món sử thi
        public int EpicIn { get { return db.Balance.epicWithin - state.sinceEpic; } }

        public void AddTickets(int amount) { state.tickets += amount; }
        internal void AddShards(int amount) { state.shards += amount; }

        public bool BuyTicket()
        {
            if (!inventory.TrySpend(db.Balance.ticketPrice)) return events.Fail("Không đủ tiền.");
            state.tickets++;
            events.Play(Sound.Coin);
            return true;
        }

        // null = hết vé
        public GachaResult Draw()
        {
            if (state.tickets <= 0) { events.Fail("Hết vé rồi."); return null; }
            state.tickets--;
            var tier = EpicIn <= 1 ? GachaTier.Epic : Roll();
            state.sinceEpic = tier == GachaTier.Epic ? 0 : state.sinceEpic + 1;
            var pool = db.GachaRewards.Where(g => g.tier == tier).ToList();
            var result = Give(pool[rng.Next(pool.Count)]);
            events.Play(tier == GachaTier.Epic ? Sound.Epic : Sound.Ticket);
            story.Add(StoryCounters.TicketUsed, 1);
            return result;
        }

        internal GachaTier Roll()
        {
            int r = rng.Next(100);
            return r < db.Balance.epicPercent ? GachaTier.Epic : r < db.Balance.epicPercent + db.Balance.rarePercent ? GachaTier.Rare : GachaTier.Common;
        }

        // ---------- Phần thưởng ----------

        public bool IsDecor(GachaRewardDef g) { var b = db.Building(g.itemId); return b != null && b.kind == BuildingKind.Decor; }

        // Chỉ đồ trang trí và trang phục mới tính trùng và mới đổi được bằng mảnh sao
        public bool IsCollectible(GachaRewardDef g) { return IsDecor(g) || db.Costume(g.costumeId) != null; }

        public bool IsOwned(GachaRewardDef g) { return db.Costume(g.costumeId) != null ? state.costumes.Contains(g.costumeId) : IsDecor(g) && story.Has("got_" + g.itemId); }

        public string NameOf(GachaRewardDef g)
        {
            var costume = db.Costume(g.costumeId);
            if (costume != null) return costume.name + " của " + db.Villager(costume.villagerId).name;
            return g.seasonSeeds ? "Hạt giống trong mùa" : db.Item(g.itemId).name;
        }

        GachaResult Give(GachaRewardDef g)
        {
            if (IsCollectible(g) && IsOwned(g))
            {
                state.shards++;
                return new GachaResult { Reward = g, Duplicate = true, Text = NameOf(g) + ": có rồi, đổi thành 1 mảnh sao." };
            }
            if (db.Costume(g.costumeId) != null)
            {
                state.costumes.Add(g.costumeId);
                return new GachaResult { Reward = g, Text = NameOf(g) };
            }
            string item = g.itemId;
            if (g.seasonSeeds)
            {
                var seeds = shop.SeasonSeeds;
                item = seeds.Count > 0 ? seeds[rng.Next(seeds.Count)].id : db.Items.First(i => i.category == ItemCategory.Seed).id;
            }
            inventory.Add(item, g.count);
            return new GachaResult { Reward = g, ItemId = item, Text = g.count + " " + db.Item(item).name.ToLower() };
        }

        // ---------- Đổi mảnh sao ----------

        public IEnumerable<GachaRewardDef> Exchangeable { get { return db.GachaRewards.Where(IsCollectible); } }

        public bool Exchange(GachaRewardDef g)
        {
            if (!IsCollectible(g) || IsOwned(g)) return false;
            if (state.shards < db.Balance.shardsPerPick) return events.Fail("Cần " + db.Balance.shardsPerPick + " mảnh sao.");
            state.shards -= db.Balance.shardsPerPick;
            Give(g);
            events.Play(Sound.Epic);
            return true;
        }

        // ---------- Trang phục ----------

        public IEnumerable<CostumeDef> CostumesOf(string villagerId) { return db.Costumes.Where(c => c.villagerId == villagerId && state.costumes.Contains(c.id)); }
    }
}
