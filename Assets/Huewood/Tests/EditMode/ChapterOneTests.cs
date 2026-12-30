using System.Linq;
using Huewood.Core;
using Huewood.Game;
using NUnit.Framework;

namespace Huewood.Tests
{
    // Đi hết kịch bản Chương 1 bằng dữ liệu thật
    public class ChapterOneTests
    {
        GameDatabase db;
        GameSession s;

        [SetUp]
        public void SetUp()
        {
            db = ContentCatalog.Load().Database;
            s = new GameSession(db, GameSession.NewGame(db, 5));
        }

        static void Finish(DialogueRunner run, int choice)
        {
            while (!run.Done) if (run.Choices.Count > 0) run.Choose(choice); else run.Next();
        }

        // Đi tới việc cần làm rồi làm, như người chơi
        void PlayPrologue(Prologue p, int choice)
        {
            for (int i = 0; i < 20000 && !p.Finished; i++)
            {
                if (p.Dialogue != null) { Finish(p.Dialogue, choice); p.AfterDialogueInput(); }
                else if (p.AtGoal) p.Interact();
                else p.Move(Prologue.PositionOf(p.Goal) - p.X, 0.05f);
            }
        }

        void PlayScenes()
        {
            for (var scene = s.Director.NextScene(); scene != null; scene = s.Director.NextScene()) Finish(s.Director.Play(scene.Id), 0);
        }

        void Home(string who)
        {
            for (int x = 6; x < 30 && !s.Villagers.HasHome(who); x += 4)
            {
                s.Inventory.Add("small_house", 1);
                s.State.player.x = 1.5f;
                for (int y = 4; y < 20; y++) if (s.Buildings.WhyNot(db.Building("small_house"), x, y, null) == null) { s.Buildings.Place(db.Building("small_house"), x, y); break; }
                s.Clock.Sleep();
            }
        }

        [Test]
        public void SavingTheChildGivesTheBlessing()
        {
            var p = new Prologue(s);
            PlayPrologue(p, 0);
            Assert.IsTrue(p.Finished);
            Assert.IsTrue(s.Story.Has(StoryFlags.SavedChild));
            Assert.AreEqual(0, s.Inventory.Count("small_shoe"));
            Assert.AreEqual(110, s.Energy.Current);
        }

        [Test]
        public void StandingStillLeadsThroughThreeDaysToTheShoe()
        {
            var p = new Prologue(s);
            PlayPrologue(p, 1);
            Assert.IsTrue(p.Finished);
            Assert.AreEqual(3, p.Day);
            Assert.IsFalse(s.Story.Has(StoryFlags.SavedChild));
            Assert.AreEqual(1, s.Inventory.Count("small_shoe"));
            Assert.AreEqual(100, s.Energy.Current);
        }

        [Test]
        public void SkippingStopsAtTheChoice()
        {
            var p = new Prologue(s);
            p.Skip();
            Assert.IsFalse(p.Finished);
            Assert.AreEqual(2, p.Dialogue.Choices.Count);
            Assert.IsFalse(p.CanSkip);
            p.Dialogue.Choose(1);
            p.AfterDialogueInput();
            p.Skip();
            Assert.IsTrue(p.Finished);
            Assert.AreEqual(1, s.Inventory.Count("small_shoe"));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void StoryRunsToTheEndOfChapterOne(int choice)
        {
            PlayPrologue(new Prologue(s), choice);
            PlayScenes();
            Assert.IsTrue(s.Story.Has("open_c1_1"));
            s.Story.Add("talk_cat", 1);
            s.Story.Add(StoryCounters.Plant, 5);
            s.Story.Add(StoryCounters.Water, 5);
            Assert.IsTrue(s.Story.Has("done_c1_1"));
            Assert.AreEqual(5, s.Inventory.Count("spring_onion_seed"));

            s.Story.Add(StoryCounters.Harvest, 1);
            PlayScenes();
            Assert.IsTrue(s.Story.Has("met_willow"));
            Home("willow");
            PlayScenes();
            Assert.IsTrue(s.Story.Has("done_c1_4"));

            for (int i = 0; i < 6 && !s.Story.Has(StoryFlags.BootTracks); i++) s.Clock.Sleep();
            PlayScenes();
            var tracks = s.World.Props.Where(x => x.kind == PropKinds.BootTrack).ToList();
            Assert.AreEqual(3, tracks.Count);
            foreach (var t in tracks)
            {
                s.Director.Inspect(t);
                Finish(s.Director.Play(s.Director.TalkScene("boot_track_" + t.number).Id), 0);
            }
            Assert.AreEqual(3, s.Story.Count("inspect_boot_track"));
            Assert.AreEqual("hoi_meo_ve_riu", s.Director.TalkScene("cat").Id);

            Assert.AreEqual("chiec_bay", s.Director.TalkScene("finn_trap").Id);
            Finish(s.Director.Play("chiec_bay"), 0);
            s.Inventory.TryRemove("wood", s.Inventory.Count("wood"));
            Assert.IsNull(s.Director.TalkScene("finn_trap"), "chưa đủ gỗ thì chưa mở được bẫy");
            s.Inventory.Add("wood", 7);
            Finish(s.Director.Play(s.Director.TalkScene("finn_trap").Id), 0);
            Assert.AreEqual(2, s.Inventory.Count("wood"));
            Assert.IsTrue(s.Story.Has("done_c1_5"));
            Assert.IsFalse(s.World.Props.Any(x => x.kind == PropKinds.FinnTrap));

            Home("finn");
            PlayScenes();
            Assert.AreEqual(1, s.Inventory.Count("wooden_bow"));
            Assert.IsTrue(s.Quests.Active.Any(q => q.id == "p1_2"));
            Assert.IsFalse(s.Story.Has(StoryFlags.ChapterOneDone));

            s.World.RegionState.colorPoints = s.World.Region.colorGoal;
            s.Story.Add(StoryCounters.Harvest, 1);
            PlayScenes();
            Assert.IsTrue(s.Story.Has(StoryFlags.ChapterOneDone));
        }

        // Bảng God đi được hết chương, để thử một đoạn giữa chừng mà không phải chơi lại từ đầu
        [Test]
        public void GodCanWalkThroughTheWholeChapter()
        {
            PlayPrologue(new Prologue(s), 0);
            for (int i = 0; i < 40 && !s.Story.Has(StoryFlags.ChapterOneDone); i++)
            {
                PlayScenes();
                var next = s.Quests.Active.FirstOrDefault(q => !q.side);
                if (next != null) s.God.Finish(next);
                else s.God.SkipDays(1);
            }
            Assert.IsTrue(s.Story.Has(StoryFlags.ChapterOneDone));
            Assert.IsTrue(s.Villagers.HasHome("willow") && s.Villagers.HasHome("finn"));
        }

        // Người chơi phải đi bộ tới được cạnh bẫy sau khi chặt rừng rậm chắn đường
        [Test]
        public void FinnIsBehindDeepForest()
        {
            PlayPrologue(new Prologue(s), 0);
            s.Villagers.Meet("willow");
            Home("willow");
            for (int i = 0; i < 6 && !s.Story.Has(StoryFlags.BootTracks); i++) s.Clock.Sleep();
            var trap = s.World.Props.First(x => x.kind == PropKinds.FinnTrap);
            int inward = trap.x < s.World.Region.width / 2 ? 1 : -1;
            Assert.AreEqual("deep_tree", s.World.Tile(trap.x + inward, trap.y).node);
            Assert.IsTrue(s.World.IsBlocked(trap.x, trap.y));
            // Ô phía trước phải trống, không thì tán cây che mất Finn
            Assert.IsTrue(string.IsNullOrEmpty(s.World.Tile(trap.x, trap.y - 1).node));
        }
    }
}
