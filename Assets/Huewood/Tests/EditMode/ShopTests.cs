using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class ShopTests
    {
        TestGame game;

        [SetUp] public void SetUp() { game = new TestGame(); }

        [Test]
        public void CannotBuyWithoutEnoughMoney()
        {
            var seed = game.Db.Item("carrot_seed");
            Assert.IsTrue(game.Session.Shop.Buy(seed, 10));
            Assert.AreEqual(50, game.Session.Inventory.Money);
            Assert.IsFalse(game.Session.Shop.Buy(seed, 10));
            Assert.AreEqual(50, game.Session.Inventory.Money);
            Assert.AreEqual(10, game.Session.Inventory.Count("carrot_seed"));
        }

        [Test]
        public void PriceDropsAfterLimitAndResetsNextDay()
        {
            var carrot = game.Db.Item("carrot");
            game.Session.Inventory.Add("carrot", 25);
            game.Session.Shop.Sell(carrot, 22);
            Assert.AreEqual(200 + 20 * 35 + 2 * 24, game.Session.Inventory.Money);
            Assert.AreEqual(24, game.Session.Shop.NextSellPrice(carrot));
            game.Session.Clock.Sleep();
            Assert.AreEqual(35, game.Session.Shop.NextSellPrice(carrot));
        }

        [Test]
        public void SellsOnlyWhatPlayerHas()
        {
            game.Session.Inventory.Add("wood", 2);
            Assert.IsTrue(game.Session.Shop.Sell(game.Db.Item("wood"), 99));
            Assert.AreEqual(206, game.Session.Inventory.Money);
            Assert.IsFalse(game.Session.Shop.Sell(game.Db.Item("wood"), 1));
        }
    }
}
