using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class BuildingAndVillagerTests
    {
        TestGame game;
        GameSession s;

        [SetUp] public void SetUp() { game = new TestGame(); s = game.Session; }

        [Test]
        public void CannotPlaceOnObstaclesOrOtherBuildings()
        {
            game.Target.node = "rock";
            Assert.IsNull(game.Build("chest", game.X, game.Y));
            Assert.AreEqual(1, s.Inventory.Count("chest"));
            game.Target.node = "";
            Assert.IsNotNull(game.Build("chest", game.X, game.Y));
            Assert.IsNotNull(s.Buildings.WhyNot(game.Db.Building("fence"), game.X, game.Y, null));
        }

        [Test]
        public void CannotBuildOnPlayerCropOrWakeUpSpot()
        {
            var fence = game.Db.Building("fence");
            Assert.IsNotNull(s.Buildings.WhyNot(fence, s.Player.TileX, s.Player.TileY, null));
            Assert.IsNotNull(s.Buildings.WhyNot(fence, 10, 8, null), "chỗ người chơi thức dậy");
            game.PlantCarrot();
            Assert.IsNotNull(s.Buildings.WhyNot(fence, game.X, game.Y, null));
        }

        [Test]
        public void BuildingBlocksWalkingAndDigging()
        {
            game.Build("fence", game.X, game.Y);
            Assert.IsTrue(s.World.IsBlocked(game.X, game.Y));
            Assert.IsFalse(game.Use("hoe"));
        }

        [Test]
        public void GateLetsPlayerThroughButCannotBeDug()
        {
            game.Build("gate", game.X, game.Y);
            Assert.IsFalse(s.World.IsBlocked(game.X, game.Y));
            Assert.IsFalse(game.Use("hoe"));
        }

        [Test]
        public void MovingToBlockedSpotKeepsBuildingWhereItWas()
        {
            var b = game.Build("fence", game.X, game.Y);
            s.World.Tile(game.X + 1, game.Y).node = "rock";
            Assert.IsFalse(s.Buildings.Move(b, game.X + 1, game.Y));
            Assert.AreSame(b, s.World.BuildingAt(game.X, game.Y));
            Assert.IsTrue(s.Buildings.Move(b, game.X - 1, game.Y));
            Assert.IsNull(s.World.BuildingAt(game.X, game.Y));
            Assert.AreSame(b, s.World.BuildingAt(game.X - 1, game.Y));
        }

        [Test]
        public void HouseCanShiftOntoPartOfItsOwnSpot()
        {
            var b = game.Build("house", 4, 4);
            Assert.IsTrue(s.Buildings.Move(b, 5, 4));
            Assert.IsNull(s.World.BuildingAt(4, 4));
        }

        [Test]
        public void VillagerMovesInOnlyWhenHouseIsFinished()
        {
            s.Villagers.Meet("willow");
            game.Build("house", 4, 4);
            Assert.IsFalse(s.Villagers.HasHome("willow"));
            game.Sleep();
            Assert.IsTrue(s.Villagers.HasHome("willow"));
            Assert.IsTrue(s.Story.Has("willow_home"));
        }

        [Test]
        public void OneHouseHoldsOneVillager()
        {
            s.Villagers.Meet("willow");
            s.Villagers.Meet("finn");
            game.Build("house", 4, 4);
            game.Sleep();
            Assert.IsTrue(s.Villagers.HasHome("willow"));
            Assert.IsFalse(s.Villagers.HasHome("finn"));
        }

        [Test]
        public void EmptyHouseWelcomesNextVillagerAtOnce()
        {
            game.Build("house", 4, 4);
            game.Sleep();
            s.Villagers.Meet("finn");
            Assert.IsTrue(s.Villagers.HasHome("finn"));
        }

        void House(string villager)
        {
            s.Villagers.Meet(villager);
            game.Build("house", 4, 4);
            game.Sleep();
        }

        void Crop(int x, int y, int growth = 0)
        {
            var t = s.World.Tile(x, y);
            t.node = ""; t.tilled = true; t.watered = false; t.crop = "carrot"; t.growth = growth;
        }

        [Test]
        public void WillowWatersOnlyHerLimitEachMorning()
        {
            House("willow");
            for (int x = 8; x < 13; x++) Crop(x, 4);
            game.Sleep();
            Assert.AreEqual(3, Enumerable.Range(8, 5).Count(x => s.World.Tile(x, 4).watered));
        }

        [Test]
        public void GreenTouchGrowsNineTilesOncePerDay()
        {
            House("willow");
            for (int x = 7; x < 12; x++) for (int y = 3; y < 6; y++) Crop(x, y);
            Assert.IsTrue(s.Villagers.UseSkill("willow", 9, 4));
            int grown = 0;
            foreach (var t in s.World.RegionState.tiles) if (t.crop == "carrot" && t.growth == 1) grown++;
            Assert.AreEqual(9, grown);
            Assert.IsFalse(s.Villagers.UseSkill("willow", 9, 4));
            game.Sleep();
            Assert.IsTrue(s.Villagers.UseSkill("willow", 9, 4));
        }

        [Test]
        public void GreenTouchOnEmptyGroundIsNotWasted()
        {
            House("willow");
            Assert.IsFalse(s.Villagers.UseSkill("willow", 9, 4));
            Assert.AreEqual(1, s.Villagers.UsesLeft("willow"));
        }

        [Test]
        public void SkillNeedsHome()
        {
            s.Villagers.Meet("willow");
            Crop(9, 4);
            Assert.IsFalse(s.Villagers.UseSkill("willow", 9, 4));
        }

        [Test]
        public void HunterIsAwayUntilMorning()
        {
            House("finn");
            var w = s.Villagers.WalkerOf("finn");
            s.State.player.x = w.X;
            s.State.player.y = w.Y;
            Assert.AreEqual("finn", s.Villagers.Nearby.id);
            s.Villagers.UseSkill("finn", 0, 0);
            Assert.IsTrue(s.Villagers.IsAway("finn"));
            Assert.IsNull(s.Villagers.Nearby);
            game.Sleep();
            Assert.IsFalse(s.Villagers.IsAway("finn"));
        }

        [Test]
        public void LoneHuntBringsRewardsNextMorning()
        {
            House("finn");
            Assert.IsTrue(s.Villagers.UseSkill("finn", 0, 0));
            Assert.AreEqual(0, s.Inventory.Count("meat"));
            game.Sleep();
            Assert.AreEqual(3, s.Inventory.Count("meat"));
            Assert.AreEqual(2, s.Inventory.Count("hide"));
            game.Sleep();
            Assert.AreEqual(3, s.Inventory.Count("meat"));
        }
    }
}
