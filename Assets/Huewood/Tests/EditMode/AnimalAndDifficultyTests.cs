using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class AnimalAndDifficultyTests
    {
        TestGame game;
        GameSession s;

        [SetUp] public void SetUp() { game = new TestGame(); s = game.Session; }

        void Crop(int x, int y)
        {
            var t = s.World.Tile(x, y);
            t.node = ""; t.tilled = true; t.crop = "carrot";
        }

        int Crops { get { return s.World.RegionState.tiles.Count(t => !string.IsNullOrEmpty(t.crop)); } }
        bool HasTracks { get { return s.World.Props.Any(p => p.kind == PropKinds.BeastTrack); } }

        // Rào kín ô (9, 4)
        BuildingState[] FenceAround(int x, int y)
        {
            return new[] { game.Build("fence", x - 1, y), game.Build("fence", x + 1, y), game.Build("fence", x, y - 1), game.Build("fence", x, y + 1) };
        }

        [Test]
        public void TracksAlwaysAppearTheDayBeforeARaid()
        {
            for (int day = 0; day < 40; day++)
            {
                int raid = s.State.animals.nextRaidDay;
                bool tracks = HasTracks;
                for (int x = 6; x < 14; x++) Crop(x, 4);
                int before = Crops;
                game.Sleep();
                bool raided = Crops < before;
                if (raided) Assert.IsTrue(tracks, "ngày " + s.Clock.Day);
                if (raid - 1 == s.Clock.Day) Assert.IsTrue(HasTracks);
            }
        }

        [Test]
        public void RaidsKeepTheirRhythm()
        {
            int last = 0, count = 0;
            for (int i = 0; i < 60; i++)
            {
                int raid = s.State.animals.nextRaidDay;
                if (raid != last && last > 0) { Assert.That(raid - last, Is.InRange(5, 7)); count++; }
                last = raid;
                game.Sleep();
            }
            Assert.Greater(count, 5);
        }

        [Test]
        public void OpenFieldLosesCropsUpToAppetite()
        {
            for (int x = 6; x < 12; x++) Crop(x, 4);
            Assert.AreEqual(2, s.Animals.Raid(new[] { "deer" }));
            Assert.AreEqual(4, Crops);
        }

        [Test]
        public void FenceMustBreakBeforeAnimalsGetIn()
        {
            Crop(9, 4);
            var fences = FenceAround(9, 4);
            Assert.AreEqual(0, s.Animals.Raid(new[] { "deer" }));
            Assert.AreEqual(1, Crops);
            Assert.AreEqual(1, fences.Count(f => f.hp == 10));
            Assert.AreEqual(1, s.Animals.Raid(new[] { "deer" }));
            Assert.AreEqual(3, s.World.RegionState.buildings.Count);
        }

        [Test]
        public void RepairedFenceHoldsAgain()
        {
            Crop(9, 4);
            var fences = FenceAround(9, 4);
            s.Animals.Raid(new[] { "deer" });
            var hurt = fences.First(f => f.hp < 50);
            Assert.IsFalse(s.Buildings.Repair(hurt), "chưa có gỗ");
            game.Give("wood", 1);
            Assert.IsTrue(s.Buildings.Repair(hurt));
            Assert.AreEqual(50, hurt.hp);
            Assert.AreEqual(0, s.Inventory.Count("wood"));
        }

        [Test]
        public void FinnWarnsTwoDaysAhead()
        {
            s.Villagers.Meet("finn");
            game.Build("house", 4, 4);
            game.Sleep();
            for (int i = 0; i < 30; i++)
            {
                game.Messages.Clear();
                game.Sleep();
                if (s.State.animals.nextRaidDay - 2 == s.Clock.Day)
                {
                    Assert.IsTrue(game.Messages.Any(m => m.StartsWith("Finn:")));
                    return;
                }
            }
            Assert.Fail("không có đợt thú nào");
        }

        [Test]
        public void WildlifeAppearsFromDayThree()
        {
            game.Sleep();
            Assert.AreEqual(0, s.Animals.Wild.Count);
            game.Sleep();
            Assert.AreEqual(3, s.Animals.Wild.Count);
        }

        [Test]
        public void ArrowHitGivesMeatAndHide()
        {
            game.Sleep(2);
            var rabbit = s.Animals.Wild.First(a => a.Def.id == "rabbit");
            s.State.player.x = 10.5f; s.State.player.y = 5.5f;
            Assert.IsFalse(s.Animals.Shoot(1f, 0f), "chưa có cung");
            game.Give("bow", 1);
            rabbit.X = 12.5f; rabbit.Y = 5.5f;
            Assert.IsTrue(s.Animals.Shoot(1f, 0f));
            for (int i = 0; i < 40; i++) { rabbit.X = 12.5f; rabbit.Y = 5.5f; s.Animals.Tick(0.02f); }
            Assert.IsFalse(s.Animals.Wild.Contains(rabbit));
            Assert.AreEqual(1, s.Inventory.Count("meat"));
            Assert.AreEqual(1, s.Story.Count("hunt_small"));
        }

        [Test]
        public void RocksComeBackEveryThreeDays()
        {
            s.SetDifficulty("easy");   // không có thú phá ruộng xen vào
            game.Build("chest", 5, 5);
            Crop(6, 5);
            int[] rocks = new int[8];
            for (int day = 1; day <= 7; day++)
            {
                rocks[day] = s.World.RegionState.tiles.Count(t => t.node == "rock");
                game.Sleep();
            }
            Assert.AreEqual(new[] { 0, 0, 0, 0, 3, 3, 3, 6 }, rocks);
            Assert.AreEqual("carrot", s.World.Tile(6, 5).crop);
            Assert.IsTrue(string.IsNullOrEmpty(s.World.Tile(5, 5).node));
        }

        // Tán Cây Mẹ che khuất vài ô phía sau. Đá mọc ở đó thì người chơi vấp mà không thấy.
        [Test]
        public void RocksNeverGrowBehindTheMotherTree()
        {
            s.SetDifficulty("easy");
            game.Sleep(90);
            for (int y = 10; y < 16; y++) for (int x = 7; x <= 13; x++) Assert.AreNotEqual("rock", s.World.Tile(x, y).node, x + "," + y);
            Assert.Greater(s.World.RegionState.tiles.Count(t => t.node == "rock"), 60);
        }

        // ---------- Độ khó ----------

        [Test]
        public void EasyCostsNoEnergyAndUsesOneTool()
        {
            s.SetDifficulty("easy");
            Assert.AreEqual(0, s.Toolbar.Count(t => t.Tool != null));
            game.Target.node = "tree";
            for (int i = 0; i < 3; i++) Assert.IsTrue(game.Use("universal"));
            s.Universal.Tick(1f);   // ngừng tay một lát rồi mới cuốc
            Assert.IsTrue(game.Use("universal"), "cuốc");
            Assert.IsTrue(game.Use("universal"), "tưới");
            Assert.IsTrue(game.Target.watered);
            Assert.AreEqual(100, s.Energy.Current);
        }

        [Test]
        public void EasyCancelsRaidsAtOnce()
        {
            while (!HasTracks) game.Sleep();
            s.SetDifficulty("easy");
            Assert.IsFalse(HasTracks);
            for (int x = 6; x < 12; x++) Crop(x, 4);
            game.Sleep(20);
            Assert.AreEqual(6, Crops);
        }

        [Test]
        public void HardCostsHalfMoreAndCountsSmallCosts()
        {
            s.SetDifficulty("hard");
            game.Use("hoe");
            Assert.AreEqual(97, s.Energy.Current);
            game.Use("can");
            game.Target.watered = false;
            game.Use("can");
            Assert.AreEqual(94, s.Energy.Current);
        }

        [Test]
        public void WornToolStillWorksButCostsDoubleUntilRepaired()
        {
            s.SetDifficulty("hard");
            var hoe = game.Db.Tools.First(t => t.id == "hoe");
            for (int i = 0; i < 3; i++) { game.Target.tilled = false; game.Use("hoe"); }
            Assert.IsTrue(s.Tools.IsWorn(hoe));
            int before = s.Energy.Current;
            game.Target.tilled = false;
            Assert.IsTrue(game.Use("hoe"));
            Assert.AreEqual(before - 6, s.Energy.Current);
            game.Give("wood", 2);
            game.Give("stone", 1);
            Assert.IsTrue(s.Tools.Repair(hoe));
            Assert.IsFalse(s.Tools.IsWorn(hoe));
            s.SetDifficulty("normal");
            for (int i = 0; i < 9; i++) { game.Target.tilled = false; game.Use("hoe"); }
            Assert.IsFalse(s.Tools.IsWorn(hoe));
        }

        [Test]
        public void HardFaintLosesTenPercentAndOneItem()
        {
            s.SetDifficulty("hard");
            game.Give("wood", 5);
            game.Give("bow", 1);
            s.State.player.energy = 0;
            game.Use("hoe");
            game.Use("hoe");
            Assert.AreEqual(2, s.Clock.Day);
            Assert.AreEqual(180, s.Inventory.Money);
            Assert.AreEqual(4, s.Inventory.Count("wood"));
            Assert.AreEqual(1, s.Inventory.Count("bow"));
        }

        [Test]
        public void HardSellsAtNinetyPercent()
        {
            s.SetDifficulty("hard");
            Assert.AreEqual(18, s.Shop.NextSellPrice(game.Db.Item("meat")));
        }

        [Test]
        public void SwitchingToHardBringsRaidCloserButStillWarnsFirst()
        {
            for (int i = 0; i < 25; i++)
            {
                s.SetDifficulty("easy");
                s.SetDifficulty("normal");
                s.SetDifficulty("hard");
                int wait = s.State.animals.nextRaidDay - s.Clock.Day;
                Assert.That(wait, Is.InRange(2, 4));
                game.Sleep();
            }
        }
    }
}
