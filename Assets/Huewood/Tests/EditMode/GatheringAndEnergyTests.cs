using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class GatheringAndEnergyTests
    {
        TestGame game;

        [SetUp] public void SetUp() { game = new TestGame(); }

        [Test]
        public void TreeFallsAfterAllHitsAndCostsEnergyOnce()
        {
            game.Target.node = "tree";
            Assert.IsFalse(game.Use("pickaxe"));
            game.Use("axe");
            game.Use("axe");
            Assert.AreEqual("tree", game.Target.node);
            game.Use("axe");
            Assert.IsTrue(string.IsNullOrEmpty(game.Target.node));
            Assert.AreEqual(3, game.Session.Inventory.Count("wood"));
            Assert.AreEqual(96, game.Session.Energy.Current);
        }

        [Test]
        public void HardNodeNeedsBetterTool()
        {
            game.Target.node = "deep_tree";
            Assert.IsFalse(game.Use("axe"));
            Assert.AreEqual("quá cứng", game.Messages.Last());
            Assert.AreEqual(0, game.Target.hits);
        }

        [Test]
        public void WarnsOnceThenFaints()
        {
            game.Session.State.player.energy = 1;
            Assert.IsTrue(game.Use("hoe"));
            Assert.AreEqual(0, game.Session.Energy.Current);

            game.Target.tilled = false;
            Assert.IsFalse(game.Use("hoe"));
            Assert.AreEqual(1, game.Session.Clock.Day);
            Assert.IsFalse(game.Use("hoe"));
            Assert.AreEqual(2, game.Session.Clock.Day);
            Assert.AreEqual(190, game.Session.Inventory.Money);
            Assert.AreEqual(100, game.Session.Energy.Current);
        }

        [Test]
        public void WateringWithoutEnergyNeverFaints()
        {
            game.Use("hoe");
            game.Session.State.player.energy = 0;
            for (int i = 0; i < 3; i++) Assert.IsFalse(game.Use("can"));
            Assert.AreEqual(1, game.Session.Clock.Day);
        }

        [Test]
        public void DayEndsAtMidnight()
        {
            game.Session.Clock.Tick(15 * 60 - 1);
            Assert.AreEqual(1, game.Session.Clock.Day);
            game.Session.Clock.Tick(2);
            Assert.AreEqual(2, game.Session.Clock.Day);
            Assert.AreEqual(6f, game.Session.Clock.Hour);
        }

        [Test]
        public void PlayerCannotWalkThroughObstacles()
        {
            game.Target.node = "rock";
            for (int i = 0; i < 100; i++) game.Session.Player.Move(0f, -1f, 0.05f);
            Assert.Greater(game.Session.Player.Y, 6f);
        }
    }
}
