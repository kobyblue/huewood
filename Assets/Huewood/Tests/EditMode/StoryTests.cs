using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using NUnit.Framework;

namespace Huewood.Tests
{
    public class StoryTests
    {
        const string Script = @"
=== chao
when: intro_seen
Mèo: Dậy rồi à.
[saved] Mèo: Đứa trẻ an toàn.
[!saved] Mèo: Cất chiếc giày cho kỹ.
? Đây là đâu?
    Mèo: Rừng Gốc: nhà bạn.
    > set hoi_noi
? Mèo biết nói?
    Mèo: Còn bạn biết nghe.
Mèo: Trồng cây đi.
> give wood 2
> set da_chao

=== nhac
hint: yes
when: da_chao
Mèo: Tưới đều là được.

=== hoi
talk: cat
when: da_chao
Mèo: Hỏi gì?
";

        static List<DialogueScene> Parse(string text) { return DialogueParser.Parse("test", text); }

        TestGame game;
        GameSession s;

        [SetUp]
        public void SetUp()
        {
            game = new TestGame();
            s = game.Session;
            s.Director.UseScenes(Parse(Script));
        }

        static List<string> PlayAll(DialogueRunner run, int choice)
        {
            var seen = new List<string>();
            while (!run.Done)
            {
                seen.Add(run.Speaker + "|" + run.Text);
                if (run.Choices.Count > 0) run.Choose(choice);
                else run.Next();
            }
            return seen;
        }

        [Test]
        public void ChoicesLeadToTheirOwnLinesThenRejoin()
        {
            var a = PlayAll(s.Director.Play("chao"), 0);
            CollectionAssert.AreEqual(new[] { "Mèo|Dậy rồi à.", "Mèo|Cất chiếc giày cho kỹ.", "Mèo|Rừng Gốc: nhà bạn.", "Mèo|Trồng cây đi." }, a);
            Assert.IsTrue(s.Story.Has("hoi_noi"));
            Assert.AreEqual(2, s.Inventory.Count("wood"));
        }

        [Test]
        public void RememberedFlagChangesLaterLines()
        {
            s.Story.Set("saved");
            var b = PlayAll(s.Director.Play("chao"), 1);
            Assert.AreEqual("Mèo|Đứa trẻ an toàn.", b[1]);
            Assert.AreEqual("Mèo|Còn bạn biết nghe.", b[2]);
            Assert.IsFalse(s.Story.Has("hoi_noi"));
        }

        [Test]
        public void SceneStartsWhenConditionsAreMetAndPlaysOnce()
        {
            Assert.IsNull(s.Director.NextScene());
            s.Story.Set(StoryFlags.IntroSeen);
            var scene = s.Director.NextScene();
            Assert.AreEqual("chao", scene.Id);
            PlayAll(s.Director.Play(scene.Id), 0);
            Assert.IsNull(s.Director.NextScene());
            Assert.AreEqual("nhac", s.Director.NextHint().Id);
            Assert.AreEqual("hoi", s.Director.TalkScene("cat").Id);
        }

        [Test]
        public void InterruptedSceneStartsAgain()
        {
            s.Story.Set(StoryFlags.IntroSeen);
            s.Director.Play("chao").Next();
            Assert.AreEqual("chao", s.Director.NextScene().Id);
        }

        [Test]
        public void ScriptMistakesAreReportedWithLineNumber()
        {
            var e = Assert.Throws<DialogueError>(() => Parse("=== a\nMột câu không có người nói"));
            StringAssert.Contains("dòng 2", e.Message);
        }

        [Test]
        public void QuestOpensUpdatesAndRewards()
        {
            Assert.AreEqual(0, s.Quests.Active.Count());
            s.Story.Set(StoryFlags.IntroSeen);
            var q = s.Quests.Active.Single();
            Assert.AreEqual(0, s.Quests.Progress(q.objectives[0]));
            game.PlantCarrot();
            Assert.AreEqual(1, s.Quests.Progress(q.objectives[0]));
            Assert.IsFalse(s.Quests.IsDone(q));
            game.Use("can");
            Assert.IsTrue(s.Quests.IsDone(q));
            Assert.AreEqual(5, s.Inventory.Count("carrot_seed"));
            Assert.AreEqual("q2", s.Quests.Active.Single().id);
        }

        [Test]
        public void ColorQuestFollowsForestProgress()
        {
            s.Story.Set(StoryFlags.IntroSeen);
            s.Story.Set("done_q1");
            for (int i = 0; i < 2; i++)
            {
                game.PlantCarrot();
                game.WaterAndSleep();
                game.WaterAndSleep();
                game.Use("hoe");
            }
            Assert.IsTrue(s.Story.Has("done_q2"));
        }
    }
}
