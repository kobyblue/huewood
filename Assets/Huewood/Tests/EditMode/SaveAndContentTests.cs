using System.IO;
using Huewood.Core;
using Huewood.Game;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class SaveAndContentTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
        }

        [TearDown] public void TearDown() { Directory.Delete(folder, true); }

        [Test]
        public void SaveAndLoadKeepEverything()
        {
            var game = new TestGame();
            game.PlantCarrot();
            game.Use("can");
            game.Session.Inventory.Add("wood", 7);
            game.Session.Shop.Sell(game.Db.Item("wood"), 2);
            game.Session.Story.Set(StoryFlags.IntroSeen);

            var saves = new SaveService(folder);
            saves.Save(game.Session.State);
            saves.Save(game.Session.State); // lần hai phải ghi đè được
            var loaded = new TestGame(saves.Load(game.Db));

            Assert.AreEqual("carrot", loaded.Target.crop);
            Assert.IsTrue(loaded.Target.watered);
            Assert.AreEqual(5, loaded.Session.Inventory.Count("wood"));
            Assert.AreEqual(206, loaded.Session.Inventory.Money);
            Assert.AreEqual(97, loaded.Session.Energy.Current);
            Assert.IsTrue(loaded.Session.Story.Has(StoryFlags.IntroSeen));
        }

        [Test]
        public void BrokenSaveIsIgnoredButKept()
        {
            string path = Path.Combine(folder, SaveService.FileName(0));
            File.WriteAllText(path, "không phải json");
            Assert.IsNull(new SaveService(folder).Load(TestGame.CreateDb()));
            Assert.IsTrue(File.Exists(path + ".broken"));
        }

        [Test]
        public void RemovedContentIsCleanedFromSave()
        {
            var game = new TestGame();
            game.Target.crop = "da_xoa";
            game.Session.State.inventory.items.Add(new ItemStack { id = "da_xoa", count = 1 });
            Assert.IsTrue(SaveUpgrader.Prepare(game.Session.State, game.Db));
            Assert.IsTrue(string.IsNullOrEmpty(game.Target.crop));
            Assert.AreEqual(0, game.Session.Inventory.Count("da_xoa"));
        }

        [Test]
        public void SaveFromNewerVersionIsRejected()
        {
            var game = new TestGame();
            game.Session.State.version = GameState.CurrentVersion + 1;
            Assert.IsFalse(SaveUpgrader.Prepare(game.Session.State, game.Db));
        }

        // Bản lưu từ trước khi có đoạn mở đầu thì chưa từng chọn. Coi như đã cứu, để mèo không nhắc tới chiếc giày không có thật.
        [Test]
        public void SaveFromBeforeThePrologueCountsAsSaved()
        {
            var game = new TestGame();
            game.Session.State.story.flags.Add(StoryFlags.IntroSeen);
            SaveUpgrader.Prepare(game.Session.State, game.Db);
            Assert.IsTrue(game.Session.Story.Has(StoryFlags.SavedChild));
        }

        [Test]
        public void ChoosingToStandStillIsKept()
        {
            var game = new TestGame();
            game.Session.State.story.flags.Add(StoryFlags.IntroSeen);
            game.Session.State.story.flags.Add(StoryFlags.StoodStill);
            SaveUpgrader.Prepare(game.Session.State, game.Db);
            Assert.IsFalse(game.Session.Story.Has(StoryFlags.SavedChild));
        }

        [Test]
        public void SaveAndLoadKeepChapterOneState()
        {
            var game = new TestGame();
            var s = game.Session;
            game.Give("wood", 30);
            var chest = game.Build("chest", 6, 5);
            s.Buildings.Store(chest, "wood", 12);
            game.Build("house", 8, 3);
            s.Villagers.Meet("willow");
            game.Sleep();
            s.Villagers.UseSkill("willow", 0, 0);
            s.SetDifficulty("hard");
            s.World.AddProp(PropKinds.BootTrack, 2, 3, 3);

            var saves = new SaveService(folder);
            saves.Save(s.State);
            var loaded = new TestGame(saves.Load(game.Db)).Session;

            Assert.AreEqual(12, loaded.World.BuildingAt(6, 5).items[0].count);
            Assert.IsTrue(loaded.Villagers.HasHome("willow"));
            Assert.AreEqual("hard", loaded.Difficulty.Current.id);
            Assert.AreEqual(2, loaded.World.PropAt(3, 3).number);
            Assert.AreEqual(s.State.animals.nextRaidDay, loaded.State.animals.nextRaidDay);
            Assert.AreEqual(s.State.inventory.recipes, loaded.State.inventory.recipes);
        }

        // Dữ liệu thật trong Resources/Data
        [Test]
        public void RealContentIsValid()
        {
            var content = ContentCatalog.Load();
            Assert.IsEmpty(content.Validate());
            Assert.IsNotEmpty(content.Crops);
            Assert.IsNotEmpty(content.Tools);
        }
    }
}
