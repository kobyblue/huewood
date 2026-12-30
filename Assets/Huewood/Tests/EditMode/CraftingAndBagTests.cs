using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class CraftingAndBagTests
    {
        TestGame game;
        GameSession s;

        [SetUp] public void SetUp() { game = new TestGame(); s = game.Session; }

        RecipeDef Recipe(string id) { return game.Db.Recipes.First(r => r.id == id); }

        [Test]
        public void CraftingTakesExactIngredientsAndGivesItem()
        {
            game.Give("wood", 12);
            game.Give("stone", 4);
            Assert.IsTrue(s.Crafting.Craft(Recipe("bench")));
            Assert.AreEqual(2, s.Inventory.Count("wood"));
            Assert.AreEqual(0, s.Inventory.Count("stone"));
            Assert.AreEqual(1, s.Inventory.Count("bench"));
        }

        [Test]
        public void MissingOneIngredientTakesNothing()
        {
            game.Give("wood", 12);
            game.Give("stone", 3);
            Assert.IsFalse(s.Crafting.Craft(Recipe("bench")));
            Assert.AreEqual(12, s.Inventory.Count("wood"));
            Assert.AreEqual(3, s.Inventory.Count("stone"));
        }

        [Test]
        public void BenchRecipeNeedsBenchNearby()
        {
            game.Give("wood", 15);
            Assert.IsFalse(s.Crafting.Craft(Recipe("chest")));
            game.Build("bench", game.X, game.Y);
            Assert.IsTrue(s.Crafting.Craft(Recipe("chest")));
        }

        [Test]
        public void FirstPickupUnlocksRecipesOnceWithMessage()
        {
            Assert.IsFalse(s.Crafting.IsUnlocked(Recipe("bench")));
            game.Give("wood", 1);
            Assert.IsTrue(s.Crafting.IsUnlocked(Recipe("bench")));
            Assert.IsFalse(s.Crafting.IsUnlocked(Recipe("stone_axe")));
            Assert.AreEqual("Mở công thức: bàn chế tạo, rương.", game.Messages.Last());
            int before = game.Messages.Count;
            game.Give("wood", 1);
            Assert.AreEqual(before, game.Messages.Count);
        }

        [Test]
        public void StoryFlagUnlocksHouseAndMoneyIsPaid()
        {
            s.Story.Set("met_willow");
            game.Build("bench", game.X, game.Y);
            game.Give("wood", 40);
            Assert.IsTrue(s.Crafting.Craft(Recipe("house")));
            Assert.AreEqual(100, s.Inventory.Money);
        }

        [Test]
        public void StoneAxeReplacesAxeAndCutsDeepForest()
        {
            game.Build("bench", game.X + 1, game.Y);
            game.Give("wood", 10);
            game.Give("stone", 8);
            s.Crafting.Craft(Recipe("stone_axe"));
            Assert.AreEqual(1, s.Toolbar.Count(t => t.Tool != null && t.Tool.kind == ToolKind.Axe));
            game.Target.node = "deep_tree";
            for (int i = 0; i < 5; i++) Assert.IsTrue(game.Use("stone_axe"));
            Assert.IsTrue(string.IsNullOrEmpty(game.Target.node));
            Assert.IsFalse(s.Crafting.Craft(Recipe("stone_axe")), "không làm lại nông cụ đã có");
        }

        [Test]
        public void FullBagStopsGatheringButNeverLosesRewards()
        {
            s.Inventory.Add("wood", 99 * s.Inventory.Slots);
            Assert.IsFalse(s.Inventory.HasRoom("stone", 1));
            game.Target.node = "rock";
            Assert.IsFalse(game.Use("pickaxe"));
            Assert.AreEqual(100, s.Energy.Current);
            s.Inventory.Add("stone", 1);
            Assert.AreEqual(1, s.Inventory.Count("stone"));
        }

        [Test]
        public void LeatherBagAddsSlots()
        {
            int before = s.Inventory.Slots;
            game.Give("bag", 1);
            Assert.AreEqual(before + 2, s.Inventory.Slots);
        }

        [Test]
        public void ChestKeepsItemsThroughMove()
        {
            var chest = game.Build("chest", game.X, game.Y);
            game.Give("wood", 7);
            Assert.IsTrue(s.Buildings.Store(chest, "wood", 7));
            Assert.AreEqual(0, s.Inventory.Count("wood"));
            Assert.IsFalse(s.Buildings.PickUp(chest), "rương còn đồ thì không cất vào túi được");
            Assert.IsTrue(s.Buildings.Move(chest, game.X + 1, game.Y));
            Assert.IsTrue(s.Buildings.Take(chest, "wood", 7));
            Assert.AreEqual(7, s.Inventory.Count("wood"));
            Assert.IsTrue(s.Buildings.PickUp(chest));
        }

        [Test]
        public void SortingPutsItemsInCatalogOrder()
        {
            game.Give("wood", 5);
            game.Give("carrot", 9);
            s.Inventory.Sort(BagSort.Count);
            Assert.AreEqual("carrot", s.State.inventory.items[0].id);
            s.Inventory.Sort(BagSort.Name);
            Assert.AreEqual("carrot", s.State.inventory.items[0].id);
            game.Give("stone", 20);
            s.Inventory.Sort(BagSort.Count);
            Assert.AreEqual("stone", s.State.inventory.items[0].id);
        }
    }
}
