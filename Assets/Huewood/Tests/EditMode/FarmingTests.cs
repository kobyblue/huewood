using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class FarmingTests
    {
        TestGame game;

        [SetUp] public void SetUp() { game = new TestGame(); }

        [Test]
        public void PlantWaterSleepHarvest()
        {
            game.PlantCarrot();
            game.WaterAndSleep();
            Assert.IsFalse(game.Session.Farming.IsRipe(game.Target));
            Assert.IsFalse(game.Target.watered);
            game.WaterAndSleep();

            Assert.IsTrue(game.Use("hoe")); // cây chín thì cầm gì cũng thu hoạch được
            Assert.AreEqual(2, game.Session.Inventory.Count("carrot"));
            Assert.IsTrue(string.IsNullOrEmpty(game.Target.crop));
            Assert.IsTrue(game.Target.tilled);
        }

        [Test]
        public void CropDoesNotGrowWithoutWater()
        {
            game.PlantCarrot();
            game.Session.Clock.Sleep();
            Assert.AreEqual(0, game.Target.growth);
        }

        [Test]
        public void CannotPlantOnGrassOrWithoutSeeds()
        {
            game.Session.Inventory.Add("carrot_seed", 1);
            Assert.IsFalse(game.Use("carrot"));
            Assert.AreEqual(1, game.Session.Inventory.Count("carrot_seed"));

            game.Session.Inventory.TryRemove("carrot_seed", 1);
            game.Use("hoe");
            Assert.IsFalse(game.Use("carrot"));
            Assert.IsTrue(string.IsNullOrEmpty(game.Target.crop));
        }

        [Test]
        public void CannotUseToolOutOfReach()
        {
            Assert.IsFalse(game.Session.Use(game.Session.Toolbar[0], game.X, game.Y - 3));
            Assert.IsFalse(game.Session.Use(game.Session.Toolbar[0], -1, -1));
        }

        [Test]
        public void HarvestSpreadsColorAndReportsOnce()
        {
            int restored = 0;
            game.Session.Events.Subscribe<RegionRestored>(_ => restored++);
            float before = game.Session.Color.Radius;
            for (int i = 0; i < 3; i++)
            {
                game.PlantCarrot();
                game.WaterAndSleep();
                game.WaterAndSleep();
                game.Use("hoe");
            }
            Assert.AreEqual(1f, game.Session.Color.Progress);
            Assert.Greater(game.Session.Color.Radius, before);
            Assert.AreEqual(1, restored);
        }

        // Lời hứa chính của base code: thêm cây mới chỉ cần thêm dữ liệu
        [Test]
        public void NewCropNeedsOnlyData()
        {
            var db = TestGame.CreateDb(new CropDef { id = "wheat", seedItemId = "carrot_seed", produceItemId = "wood", days = 1, yield = 4, order = 9 });
            Assert.IsEmpty(db.Validate());
            var session = new GameSession(db, GameSession.NewGame(db, 1));
            Assert.AreEqual("wheat", session.Toolbar.Last().Crop.id);
        }
    }
}
