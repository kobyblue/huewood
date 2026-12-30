using System.Linq;
using Huewood.Core;
using Huewood.Game;
using NUnit.Framework;

namespace Huewood.Tests
{
    // Đi hết kịch bản Chương 2 bằng dữ liệu thật
    public class ChapterTwoTests
    {
        GameDatabase db;
        GameSession s;

        [SetUp]
        public void SetUp()
        {
            db = ContentCatalog.Load().Database;
            s = new GameSession(db, GameSession.NewGame(db, 5));
            s.Story.Set(StoryFlags.IntroSeen);
            s.Story.Set(StoryFlags.SavedChild);
            s.God.SkipChapterOne();
            s.Inventory.AddMoney(5000);
        }

        static void Finish(DialogueRunner run, int choice)
        {
            while (!run.Done) if (run.Choices.Count > 0) run.Choose(choice); else run.Next();
        }

        void PlayScenes()
        {
            for (var scene = s.Director.NextScene(); scene != null; scene = s.Director.NextScene()) Finish(s.Director.Play(scene.Id), 0);
        }

        void Talk(string who, string expected)
        {
            var scene = s.Director.TalkScene(who);
            Assert.IsNotNull(scene, who + " không có gì để nói, đáng lẽ là " + expected);
            Assert.AreEqual(expected, scene.Id);
            Finish(s.Director.Play(scene.Id), 0);
            PlayScenes();
        }

        BuildingState Put(string id)
        {
            var def = db.Building(id);
            var r = s.World.Region;
            for (int y = 3; y < r.height - 5; y++)
            for (int x = 3; x < r.width - 6; x++)
            {
                if (s.Buildings.WhyNot(def, x, y, null) != null || !string.IsNullOrEmpty(def.replaces)) continue;
                Assert.IsTrue(s.Buildings.Place(def, x, y));
                return s.World.BuildingAt(x, y);
            }
            Assert.Fail("hết chỗ đặt " + id);
            return null;
        }

        void Craft(string id)
        {
            var recipe = db.Recipes.First(r => r.id == id);
            foreach (var i in s.Crafting.Cost(recipe)) if (s.Inventory.Count(i.id) < i.count) s.Inventory.Add(i.id, i.count);
            var station = s.World.Buildings.First(b => b.nightsLeft == 0 && db.Building(b.id).kind == (recipe.needsStove ? BuildingKind.Stove : BuildingKind.Bench));
            StandBy(station);
            Assert.IsNull(s.Crafting.WhyNot(recipe), id);
            Assert.IsTrue(s.Crafting.Craft(recipe));
        }

        void StandBy(BuildingState b) { s.State.player.x = b.x + 0.5f; s.State.player.y = b.y - 0.5f; }

        void House(string who)
        {
            Craft("small_house");
            Put("small_house");
            s.Clock.Sleep();
            Assert.IsTrue(s.Villagers.HasHome(who), who);
            PlayScenes();
        }

        [Test]
        public void ChapterTwoRunsFromStartToEnd()
        {
            if (!s.World.Buildings.Any(b => b.id == "bench")) { s.Inventory.Add("bench", 1); Put("bench"); }
            Assert.IsNull(s.World.Props.FirstOrDefault(p => p.kind == PropKinds.Traveler));
            PlayScenes();
            Assert.IsTrue(s.Story.Has("open_c2_1"));

            Craft("hall_base");
            Put("hall_base");
            PlayScenes();
            Assert.IsTrue(s.Story.Has("done_c2_1") && s.Story.Has("met_oliver"));
            Assert.AreEqual(1, s.Gacha.Tickets, "vé đầu tiên miễn phí");

            Assert.AreEqual(40, s.Crafting.Cost(db.Recipes.First(r => r.id == "small_house")).Single().count);
            House("oliver");
            Assert.AreEqual(32, s.Crafting.Cost(db.Recipes.First(r => r.id == "small_house")).Single().count, "có Oliver thì bớt 20%");
            Assert.IsTrue(s.Story.Has("done_c2_2") && s.Story.Has("open_c2_7"));

            s.God.FeedVillage();
            s.Clock.Sleep();
            Assert.IsFalse(s.Story.Has(StoryFlags.HungryTraveler));
            s.Clock.Sleep();
            Assert.AreEqual(1, s.World.Props.Count(p => p.kind == PropKinds.Traveler));
            PlayScenes();
            Craft("stove");
            Put("stove");
            foreach (var dish in new[] { "grilled_mushroom", "herb_tea", "roast_potato" })
            {
                Craft(dish);
                Assert.IsTrue(s.Director.ServeDish(db.Item(dish)));
                s.Inventory.Add(dish, 1);
                Assert.IsFalse(s.Director.ServeDish(db.Item(dish)), "món đã nấu rồi thì không tính");
                PlayScenes();
            }
            Assert.IsTrue(s.Story.Has("done_c2_3") && s.Story.Has("met_rosie"));
            Assert.AreEqual(0, s.World.Props.Count(p => p.kind == PropKinds.Traveler));

            House("rosie");
            Assert.AreEqual(12, s.Meals.EnergyOf(db.Item("grilled_mushroom")), "Rosie nêm lại, 10 thành 12");
            s.Clock.Sleep();
            Assert.IsFalse(s.Story.Has(StoryFlags.FinnSick));
            s.Clock.Sleep();
            PlayScenes();
            Assert.IsTrue(s.Villagers.IsSick("finn"));
            Assert.IsNull(s.Director.TalkScene("hazel_camp"), "phải thăm Finn trước");
            Talk("finn", "tham_finn");
            Talk("hazel_camp", "nguoi_hai_thuoc");
            Craft("fever_potion");
            PlayScenes();
            Talk("finn", "finn_khoi_om");
            Assert.IsTrue(s.Story.Has("done_c2_5") && s.Story.Has("met_hazel"));
            Assert.AreEqual(0, s.Inventory.Count("fever_potion"));
            House("hazel");
            Assert.IsTrue(s.Story.Has("done_c2_6"));
            Assert.IsFalse(s.Story.Has("open_c2_8"));

            Craft("hall");
            var foundation = s.World.Buildings.First(b => b.id == "hall_base");
            s.State.player.x = 1.5f;
            s.State.player.y = 1.5f;
            if (foundation.x > 6 || foundation.y > 6) Assert.IsFalse(s.Buildings.Place(db.Building("hall"), foundation.x, foundation.y), "đứng xa thì không dựng được");
            StandBy(foundation);
            Assert.IsTrue(s.Buildings.Place(db.Building("hall"), foundation.x, foundation.y));
            Assert.IsFalse(s.World.Buildings.Any(b => b.id == "hall_base"), "móng nằm dưới sảnh");
            s.Clock.Sleep();
            Assert.IsNull(s.Villagers.Hall);
            s.Clock.Sleep();
            Assert.IsNotNull(s.Villagers.Hall);
            PlayScenes();
            Assert.IsTrue(s.Story.Has("open_c2_8"));

            s.Clock.SetHour(18);
            Assert.AreEqual(0, s.Villagers.AtHall.Count());
            s.Clock.SetHour(19);
            Assert.AreEqual(5, s.Villagers.AtHall.Count());
            s.Tick(0.05f);
            foreach (var v in db.Villagers)
            {
                var w = s.Villagers.WalkerOf(v.id);
                Assert.Less(System.Math.Abs(w.X - s.Villagers.Hall.x - 2.5f) + System.Math.Abs(w.Y - s.Villagers.Hall.y), 9f, v.id + " chưa tới sảnh");
            }
            s.Story.Add(StoryCounters.VisitHall, 1);
            Talk("hall", "dem_dau_o_sanh");
            Assert.IsTrue(s.Story.Has(StoryFlags.ChapterTwoDone) && s.Story.Has("done_c2_8"));
        }

        [Test]
        public void GodCanWalkThroughTheWholeChapter()
        {
            for (int i = 0; i < 60 && !s.Story.Has(StoryFlags.ChapterTwoDone); i++)
            {
                PlayScenes();
                var next = s.Quests.Active.FirstOrDefault(q => !q.side);
                if (next != null) s.God.Finish(next);
                else s.God.SkipDays(1);
            }
            Assert.IsTrue(s.Story.Has(StoryFlags.ChapterTwoDone));
            Assert.AreEqual(5, s.Villagers.Met.Count(v => s.Villagers.HasHome(v.id)));
            Assert.IsNotNull(s.Villagers.Hall);
        }

        // Mỗi người hai đoạn, mở đúng ở cấp 2 và cấp 4
        [TestCase("willow")]
        [TestCase("finn")]
        [TestCase("oliver")]
        [TestCase("rosie")]
        [TestCase("hazel")]
        public void PrivateStoriesOpenAtLevelTwoAndFour(string who)
        {
            s.Villagers.Meet(who);
            for (int i = 0; i < 8 && !s.Villagers.HasHome(who); i++) { s.Inventory.Add("small_house", 1); Put("small_house"); s.Clock.Sleep(); }
            Assert.IsNull(s.Director.TalkScene(who));
            s.Villagers.AddAffinity(who, s.Villagers.PointsToNext(who));
            Assert.AreEqual(2, s.Villagers.Level(who));
            Finish(s.Director.Play(s.Director.TalkScene(who).Id), 1);
            s.Villagers.AddAffinity(who, s.Villagers.PointsToNext(who));
            Assert.IsNull(s.Director.TalkScene(who), "cấp 3 chưa có gì mới");
            s.Villagers.AddAffinity(who, s.Villagers.PointsToNext(who));
            Assert.AreEqual(who + "_chuyen_2", s.Director.TalkScene(who).Id);
            Finish(s.Director.Play(who + "_chuyen_2"), 0);
            Assert.IsTrue(s.Story.Has(who + "_healed"));
        }

        [Test]
        public void EachSeasonSellsItsOwnSeeds()
        {
            var expected = new[] { "spring_onion carrot potato cabbage strawberry", "rice tomato corn", "spring_onion rice corn napa_cabbage pumpkin", "napa_cabbage" };
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) s.God.JumpTo((Season)i);
                Assert.AreEqual(expected[i], string.Join(" ", s.Shop.SeasonSeeds.Select(x => x.id.Replace("_seed", ""))));
            }
        }

        // Mùa nào cũng nấu được ít nhất 3 món mà không cần săn thú
        [TestCase(Season.Spring)]
        [TestCase(Season.Summer)]
        [TestCase(Season.Autumn)]
        [TestCase(Season.Winter)]
        public void ThreeDishesArePossibleInEverySeason(Season season)
        {
            int possible = db.Recipes.Count(r => r.needsStove && db.Item(r.outputItemId).category == ItemCategory.Food && r.ingredients.All(i =>
                i.id == "mushroom" || i.id == "herb" || db.Crops.Any(c => c.produceItemId == i.id && c.GrowsIn(season) && db.Item(c.seedItemId).buyPrice > 0)));
            Assert.GreaterOrEqual(possible, 3);
        }

        [Test]
        public void EveryGachaCollectibleCanBeShown()
        {
            Assert.AreEqual(5, db.Costumes.Count);
            foreach (var g in s.Gacha.Exchangeable) Assert.IsNotEmpty(s.Gacha.NameOf(g));
            Assert.AreEqual(10, s.Gacha.Exchangeable.Count());
        }
    }
}
