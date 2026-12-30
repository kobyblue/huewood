using System.Collections.Generic;
using System.Linq;

namespace Huewood.Core
{
    // Chế tạo và mở công thức
    public class CraftingSystem
    {
        readonly InventoryState state;
        readonly GameDatabase db;
        readonly InventorySystem inventory;
        readonly ToolSystem tools;
        readonly WorldSystem world;
        readonly PlayerSystem player;
        readonly StorySystem story;
        readonly EventBus events;

        public CraftingSystem(InventoryState state, GameDatabase db, InventorySystem inventory, ToolSystem tools,
            WorldSystem world, PlayerSystem player, StorySystem story, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.inventory = inventory;
            this.tools = tools;
            this.world = world;
            this.player = player;
            this.story = story;
            this.events = events;

            // Bản lưu cũ có thể đã có sẵn đồ trước khi có chế tạo
            foreach (var r in db.Recipes)
                if (inventory.Count(r.unlockItemId) > 0 || story.Has(r.unlockFlag)) Unlock(r);
            events.Subscribe<ItemAdded>(e => UnlockAll(r => r.unlockItemId == e.Item.id));
            events.Subscribe<FlagSet>(e => UnlockAll(r => r.unlockFlag == e.Flag));
        }

        public bool IsUnlocked(RecipeDef recipe) { return state.recipes.Contains(recipe.id); }

        public IEnumerable<RecipeDef> Unlocked { get { return db.Recipes.Where(IsUnlocked); } }

        public string NameOf(RecipeDef recipe)
        {
            var tool = db.Tool(recipe.outputToolId);
            return tool != null ? tool.name : db.Item(recipe.outputItemId).name;
        }

        // Nông cụ và đồ kỷ niệm (túi da) chỉ làm một lần
        public bool IsOwned(RecipeDef recipe)
        {
            var tool = db.Tool(recipe.outputToolId);
            if (tool != null) return tools.Owns(tool);
            return db.Item(recipe.outputItemId).category == ItemCategory.Keepsake && inventory.Count(recipe.outputItemId) > 0;
        }

        public bool NearBench
        {
            get
            {
                return world.Buildings.Any(b => db.Building(b.id).kind == BuildingKind.Bench
                    && System.Math.Abs(b.x - player.TileX) <= 2 && System.Math.Abs(b.y - player.TileY) <= 2);
            }
        }

        // Lý do chưa làm được, null = làm được
        public string WhyNot(RecipeDef recipe)
        {
            if (!IsUnlocked(recipe)) return "Chưa mở công thức này.";
            if (IsOwned(recipe)) return "Bạn đã có rồi.";
            if (recipe.needsBench && !NearBench) return "Cần đứng cạnh bàn chế tạo.";
            if (!inventory.HasAll(recipe.ingredients)) return "Chưa đủ nguyên liệu.";
            if (inventory.Money < recipe.money) return "Không đủ tiền.";
            return null;
        }

        public bool Craft(RecipeDef recipe)
        {
            string problem = WhyNot(recipe);
            if (problem != null) return events.Fail(problem);

            inventory.TryRemoveAll(recipe.ingredients);
            var tool = db.Tool(recipe.outputToolId);
            if (tool == null && !inventory.HasRoom(recipe.outputItemId, recipe.outputAmount))
            {
                foreach (var i in recipe.ingredients) inventory.Add(i.id, i.count);
                return events.Fail(InventorySystem.FullMessage);
            }
            inventory.TrySpend(recipe.money);
            if (tool != null) tools.Add(tool);
            else inventory.Add(recipe.outputItemId, recipe.outputAmount);
            events.Play(Sound.Build);
            events.Say("Đã làm " + NameOf(recipe).ToLower() + ".");
            story.Add(StoryCounters.Craft + recipe.id, 1);
            story.Set("made_" + recipe.id);
            return true;
        }

        void UnlockAll(System.Func<RecipeDef, bool> match)
        {
            var fresh = db.Recipes.Where(r => !IsUnlocked(r) && match(r)).ToList();
            if (fresh.Count == 0) return;
            foreach (var r in fresh) Unlock(r);
            events.Say("Mở công thức: " + string.Join(", ", fresh.Select(r => NameOf(r).ToLower())) + ".");
        }

        void Unlock(RecipeDef recipe) { if (!IsUnlocked(recipe)) state.recipes.Add(recipe.id); }
    }
}
