using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class UniversalToolAndGodTests
    {
        TestGame game;
        GameSession s;

        [SetUp]
        public void SetUp()
        {
            game = new TestGame();
            s = game.Session;
        }

        // ---------- Nông cụ vạn năng ----------

        [Test]
        public void ClickingFastOnATreeDoesNotTillTheGroundUnderIt()
        {
            s.SetDifficulty("easy");
            game.Target.node = "tree";
            for (int i = 0; i < 20; i++) { game.Use("universal"); s.Universal.Tick(0.15f); }
            Assert.AreEqual(3, s.Inventory.Count("wood"));
            Assert.IsFalse(game.Target.tilled);
        }

        [Test]
        public void AfterAShortPauseItTillsAgain()
        {
            s.SetDifficulty("easy");
            game.Target.node = "tree";
            for (int i = 0; i < 5; i++) game.Use("universal");
            s.Universal.Tick(1f);
            Assert.IsTrue(game.Use("universal"));
            Assert.IsTrue(game.Target.tilled);
        }

        [Test]
        public void ChosenFormOnlyDoesItsOwnJob()
        {
            s.SetDifficulty("easy");
            s.Universal.Form = ToolKind.Axe;
            Assert.IsFalse(game.Use("universal"));
            Assert.IsFalse(game.Target.tilled);
            game.Target.node = "tree";
            Assert.IsTrue(game.Use("universal"));
            s.Universal.Form = ToolKind.Hoe;
            Assert.IsFalse(game.Use("universal"));
            game.Target.node = "";
            Assert.IsTrue(game.Use("universal"));
            Assert.IsTrue(game.Target.tilled);
        }

        [Test]
        public void PreviewShowsTheToolForTheTile()
        {
            game.Target.node = "rock";
            Assert.AreEqual(ToolKind.Pickaxe, s.Universal.Preview(game.X, game.Y).kind);
            game.Target.node = "";
            Assert.AreEqual(ToolKind.Hoe, s.Universal.Preview(game.X, game.Y).kind);
            Assert.AreEqual(ToolKind.Hoe, s.Universal.Preview(-1, -1).kind);
        }

        // ---------- Phá ô đất đã cuốc bằng cúp ----------

        [Test]
        public void PickaxeTurnsTilledSoilBackIntoGround()
        {
            game.Use("hoe");
            game.Use("can");
            int energy = s.Energy.Current;
            Assert.IsTrue(game.Use("pickaxe"));
            Assert.IsFalse(game.Target.tilled);
            Assert.IsFalse(game.Target.watered);
            Assert.AreEqual(energy - 4, s.Energy.Current);
            Assert.IsFalse(game.Use("pickaxe"), "đất thường thì không có gì để phá");
            Assert.AreEqual(energy - 4, s.Energy.Current);
            Assert.IsTrue(game.Use("hoe"), "cuốc lại được");
        }

        [Test]
        public void PickaxeLeavesGrowingCropsAlone()
        {
            game.PlantCarrot();
            int energy = s.Energy.Current;
            Assert.IsFalse(game.Use("pickaxe"));
            Assert.IsTrue(game.Target.tilled);
            Assert.AreEqual("carrot", game.Target.crop);
            Assert.AreEqual(energy, s.Energy.Current);
        }

        [Test]
        public void OnlyThePickaxeFormOfTheUniversalToolBreaksSoil()
        {
            s.SetDifficulty("easy");
            game.Target.tilled = true;
            game.Use("universal");
            game.Use("universal");
            Assert.IsTrue(game.Target.tilled, "tự động chỉ tưới");
            s.Universal.Form = ToolKind.Pickaxe;
            Assert.IsTrue(game.Use("universal"));
            Assert.IsFalse(game.Target.tilled);
        }

        // ---------- Thời tiết ----------

        [Test]
        public void RainWatersTilledGroundNowAndEveryMorning()
        {
            game.PlantCarrot();
            s.Weather.Set(WeatherKind.Rain);
            Assert.IsTrue(game.Target.watered);
            var bed = game.Target;   // ngủ dậy thì người chơi đứng ở chỗ khác
            game.Sleep();
            Assert.AreEqual(1, bed.growth);
            Assert.IsTrue(bed.watered);
            s.Weather.Set(WeatherKind.Clear);
            game.Sleep();
            Assert.IsFalse(bed.watered);
        }

        [Test]
        public void GroundTilledInTheRainIsWet()
        {
            s.Weather.Set(WeatherKind.Rain);
            game.Use("hoe");
            Assert.IsTrue(game.Target.watered);
        }

        // ---------- Bảng God ----------

        [Test]
        public void HourAndSpeedCanBeChanged()
        {
            s.Clock.SetHour(21f);
            Assert.AreEqual(21f, s.Clock.Hour, 0.01f);
            s.Clock.SetHour(99f);
            Assert.Less(s.Clock.Hour, 24f);
            s.Clock.SetHour(0f);
            Assert.AreEqual(6f, s.Clock.Hour, 0.01f);
            s.Clock.Speed = 0f;
            s.Clock.Tick(60f);
            Assert.AreEqual(6f, s.Clock.Hour, 0.01f);
            s.Clock.Speed = 10f;
            s.Clock.Tick(5f);   // 15 phút thật = 18 giờ game
            Assert.AreEqual(7f, s.Clock.Hour, 0.01f);
        }

        [Test]
        public void SkippingDaysRunsEveryNight()
        {
            game.PlantCarrot();
            s.Weather.Set(WeatherKind.Rain);
            s.SetDifficulty("easy");
            var bed = game.Target;
            s.God.SkipDays(2);
            Assert.AreEqual(3, s.Clock.Day);
            Assert.IsTrue(s.Farming.IsRipe(bed));
        }

        [Test]
        public void FreeEnergyAndRipeCrops()
        {
            s.Energy.Free = true;
            game.PlantCarrot();
            Assert.AreEqual(100, s.Energy.Current);
            s.State.player.energy = 0;
            game.Target.crop = "";
            game.Target.tilled = false;
            Assert.IsTrue(game.Use("hoe"));
            game.Give("carrot_seed", 1);
            game.Use("carrot");
            s.God.RipenAll();
            Assert.IsTrue(s.Farming.IsRipe(game.Target));
        }

        [Test]
        public void RaidCanBeCalledForTonightOnAnyDifficulty()
        {
            foreach (var level in new[] { "easy", "normal", "hard" })
            {
                s.SetDifficulty(level);
                s.God.RaidTonight();
                Assert.AreEqual(3, s.World.Props.Count(p => p.kind == PropKinds.BeastTrack), level);
                game.Target.tilled = true;
                game.Target.crop = "carrot";
                int x = game.X, y = game.Y;
                game.Sleep();
                Assert.IsTrue(string.IsNullOrEmpty(s.World.Tile(x, y).crop), level);
                Assert.AreEqual(0, s.World.Props.Count(p => p.kind == PropKinds.BeastTrack && !s.Difficulty.Current.herd), level);
                s.State.player.x = 10.5f;
                s.State.player.y = 6.5f;
            }
        }

        [Test]
        public void FinishingAQuestFillsItsObjectives()
        {
            s.Story.Set(StoryFlags.IntroSeen);
            var q1 = s.Quests.Active.First();
            s.God.Finish(q1);
            Assert.IsTrue(s.Quests.IsDone(q1));
            Assert.AreEqual(5, s.Inventory.Count("carrot_seed"));
            var q2 = s.Quests.Active.First();
            s.God.Finish(q2);
            Assert.IsTrue(s.Quests.IsDone(q2));
            Assert.AreEqual(1f, s.Color.Progress);
        }

        [Test]
        public void GiveAddsEveryItemOfAKind()
        {
            int before = s.Inventory.Count("wood");
            s.God.Give(ItemCategory.Material, 20);
            Assert.AreEqual(before + 20, s.Inventory.Count("wood"));
            s.God.SetEnergy(10);
            Assert.AreEqual(10, s.Energy.Current);
        }

        [Test]
        public void GodSettingsAreNotSaved()
        {
            s.Clock.Speed = 0f;
            s.Energy.Free = true;
            var again = new GameSession(game.Db, s.State);
            Assert.AreEqual(1f, again.Clock.Speed);
            Assert.IsFalse(again.Energy.Free);
        }
    }
}
