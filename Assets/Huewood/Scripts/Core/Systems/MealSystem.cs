using System;
using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Ăn uống của người chơi, và tủ đồ ăn chung: mỗi dân làng có nhà cần một phần mỗi sáng
    public class MealSystem
    {
        readonly GameState state;
        readonly GameDatabase db;
        readonly InventorySystem inventory;
        readonly EnergySystem energy;
        readonly VillagerSystem villagers;
        readonly StorySystem story;
        readonly EventBus events;

        public MealSystem(GameState state, GameDatabase db, InventorySystem inventory, EnergySystem energy, VillagerSystem villagers, StorySystem story, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.inventory = inventory;
            this.energy = energy;
            this.villagers = villagers;
            this.story = story;
            this.events = events;
        }

        // ---------- Người chơi ----------

        // Món Rosie nêm lại thì hồi thêm, làm tròn xuống
        public int EnergyOf(ItemDef item) { return item.energy * (100 + villagers.PassiveAmount(PassiveSkill.BetterMeals)) / 100; }

        public bool Eat(ItemDef item)
        {
            if (item.energy <= 0 || inventory.Count(item.id) == 0) return false;
            if (energy.Current >= energy.Full) return events.Fail("Bạn đang no. Để dành lúc mệt nhé.");
            int before = energy.Current;
            inventory.TryRemove(item.id, 1);
            energy.Restore(EnergyOf(item), energy.Full);
            story.Add(StoryCounters.Eat, 1);
            events.Say("Ăn " + item.name.ToLower() + ", hồi " + (energy.Current - before) + " năng lượng.");
            events.Play(Sound.Eat);
            return true;
        }

        // ---------- Tủ đồ ăn của làng ----------

        public bool IsOpen { get { return story.Has(StoryFlags.VillageOpen); } }

        public bool IsVillagerFood(ItemDef item) { return item.category == ItemCategory.Produce || item.category == ItemCategory.Food && item.energy > 0 || item.villagerFood; }

        public IReadOnlyList<ItemStack> Pantry { get { return state.village.pantry; } }
        public int Portions { get { return state.village.pantry.Sum(s => s.count); } }

        // Bỏ đồ ăn vào tủ. Ai đang đói thì ăn luôn.
        public bool Store(ItemDef item, int amount)
        {
            if (!IsVillagerFood(item) || !inventory.TryRemove(item.id, amount)) return false;
            InventorySystem.AddTo(state.village.pantry, item.id, amount);
            foreach (var v in villagers.Housed.Where(v => v.hungry).ToList()) Feed(v);
            events.Play(Sound.Pick);
            events.Publish(new VillageChanged());
            return true;
        }

        public bool TakeBack(ItemDef item, int amount)
        {
            if (InventorySystem.CountIn(state.village.pantry, item.id) < amount) return false;
            if (!inventory.HasRoom(item.id, amount)) return events.Fail(InventorySystem.FullMessage);
            TakePortion(item.id, amount);
            inventory.Add(item.id, amount);
            return true;
        }

        internal void Cooked(string itemId, int amount) { InventorySystem.AddTo(state.village.pantry, itemId, amount); }

        void TakePortion(string id, int amount) { InventorySystem.AddTo(state.village.pantry, id, -amount); }

        // Lấy trước amount phần cho chuyến đi xa. Không đủ thì không lấy gì.
        internal bool TakePortions(int amount)
        {
            if (Portions < amount) return false;
            for (int i = 0; i < amount; i++) TakePortion(Cheapest.id, 1);
            return true;
        }

        // Ăn món rẻ trước, để dành món ngon
        ItemStack Cheapest { get { return state.village.pantry.OrderBy(s => db.Item(s.id).sellPrice).FirstOrDefault(); } }

        void Feed(VillagerState v)
        {
            var food = Cheapest;
            v.hungry = food == null;
            if (food != null) TakePortion(food.id, 1);
        }

        // Mỗi sáng, sau khi đã tính xong việc của hôm qua. Người đi săn xa mang theo phần của mình.
        internal void Breakfast()
        {
            if (!IsOpen) return;
            foreach (var v in villagers.Housed) if (v.tripLeft > 0) v.hungry = false; else Feed(v);
            var hungry = villagers.Housed.Where(v => v.hungry).Select(v => db.Villager(v.id).name).ToList();
            if (hungry.Count == 0) return;
            events.Say("Chưa có phần ăn: " + string.Join(", ", hungry) + ". Hôm nay họ nghỉ làm. Bỏ đồ ăn vào tủ của làng là họ làm lại ngay.");
            story.Set(StoryFlags.VillageHungry);
        }
    }
}
