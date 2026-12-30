using System;
using System.Linq;
using System.Text.RegularExpressions;
using Huewood.Core;
using Huewood.Game;
using NUnit.Framework;

namespace Huewood.Tests
{
    // Mùa, nấu ăn, giao việc, phần ăn, thân thiết, đơn tuần, vé may mắn, cờ ca rô
    public class VillageTests
    {
        GameDatabase db;
        GameSession s;

        [SetUp]
        public void SetUp()
        {
            db = ContentCatalog.Load().Database;
            var state = GameSession.NewGame(db, 9, "easy");
            s = new GameSession(db, state);
            s.Story.Set(StoryFlags.ChapterOneDone);
        }

        void Housed(params string[] names)
        {
            foreach (var who in names)
            {
                s.Villagers.Meet(who);
                var def = db.Building("small_house");
                for (int x = 6; x < 33 && !s.Villagers.HasHome(who); x++)
                for (int y = 4; y < 20 && !s.Villagers.HasHome(who); y++) s.Buildings.PlaceFinished(def, x, y);
                Assert.IsTrue(s.Villagers.HasHome(who));
            }
            s.Story.Set(StoryFlags.VillageOpen);
        }

        // Một ô ruộng trống cạnh chỗ thức dậy
        TileState Field(int index, string crop, int growth)
        {
            var r = s.World.Region;
            var t = s.World.Tile(r.treeX - 8 + index % 12, r.treeY - 6 - index / 12);
            t.node = "";
            t.tilled = true;
            t.crop = crop;
            t.growth = growth;
            return t;
        }

        // ---------- Mùa và cây ----------

        [Test]
        public void SeasonsLastTwentyEightDays()
        {
            Assert.AreEqual(Season.Spring, s.Clock.Season);
            for (int i = 1; i < 28; i++) s.Clock.Sleep();
            Assert.AreEqual(28, s.Clock.SeasonDay);
            Assert.AreEqual(Season.Spring, s.Clock.Season);
            s.Clock.Sleep();
            Assert.AreEqual(Season.Summer, s.Clock.Season);
            Assert.AreEqual(1, s.Clock.SeasonDay);
            Assert.IsTrue(s.Story.Has("season_summer"));
            s.God.JumpTo(Season.Spring);
            Assert.AreEqual(2, s.Clock.Year);
            Assert.IsTrue(s.Story.Has(StoryFlags.SecondYear));
        }

        [Test]
        public void CropsOnlyGoInTheirSeason()
        {
            var t = Field(0, "", 0);
            int x = s.World.Region.treeX - 8, y = s.World.Region.treeY - 6;
            s.Inventory.Add("tomato_seed", 2);
            Assert.IsFalse(s.Farming.Plant(db.Crop("tomato"), x, y));
            Assert.AreEqual(2, s.Inventory.Count("tomato_seed"));
            s.God.JumpTo(Season.Summer);
            Assert.IsTrue(s.Farming.Plant(db.Crop("tomato"), x, y));
            t.growth = 9;
            Assert.IsTrue(s.Farming.Harvest(x, y));
            Assert.AreEqual("tomato", t.crop, "thu xong cây còn nguyên");
            for (int i = 0; i < 3; i++) { Assert.IsFalse(s.Farming.IsRipe(t)); t.watered = true; s.Clock.Sleep(); }
            Assert.IsTrue(s.Farming.IsRipe(t), "3 ngày sau lại có quả");
            s.God.JumpTo(Season.Autumn);
            Assert.IsTrue(s.Farming.Harvest(x, y));
            Assert.AreEqual("", t.crop, "hết mùa thì đây là lần thu cuối");
        }

        [Test]
        public void SpecialSeedsGrowInAnySeason()
        {
            Field(0, "", 0);
            s.God.JumpTo(Season.Winter);
            s.Inventory.Add("snow_strawberry_seed", 1);
            Assert.IsTrue(s.Toolbar.Any(x => x.Id == "snow_strawberry"));
            Assert.IsTrue(s.Farming.Plant(db.Crop("snow_strawberry"), s.World.Region.treeX - 8, s.World.Region.treeY - 6));
        }

        // ---------- Ăn uống ----------

        [Test]
        public void EatingRestoresTheListedEnergy()
        {
            s.SetDifficulty("normal");
            s.God.SetEnergy(20);
            s.Inventory.Add("fried_napa", 2);
            Assert.IsTrue(s.Meals.Eat(db.Item("fried_napa")));
            Assert.AreEqual(40, s.Energy.Current);
            Housed("willow", "finn", "oliver", "rosie");
            Assert.IsTrue(s.Meals.Eat(db.Item("fried_napa")));
            Assert.AreEqual(65, s.Energy.Current, "có Rosie thì thêm 25%");
            s.God.SetEnergy(s.Energy.Full);
            s.Inventory.Add("herb_tea", 1);
            Assert.IsFalse(s.Meals.Eat(db.Item("herb_tea")));
            Assert.AreEqual(1, s.Inventory.Count("herb_tea"));
        }

        [Test]
        public void WarmCoatOnlyHelpsInWinter()
        {
            s.Inventory.Add("warm_coat", 1);
            s.Clock.Sleep();
            Assert.AreEqual(100, s.Energy.Current);
            s.God.JumpTo(Season.Winter);
            Assert.AreEqual(110, s.Energy.Current);
        }

        // Quay mặt về ô nào thì chỉ người đứng ở ô đó được chọn
        [Test]
        public void FacingATilePicksOnlyWhoStandsThere()
        {
            s.Villagers.Meet("willow");
            var w = s.Villagers.WalkerOf("willow");
            s.State.player.x = w.X;
            s.State.player.y = w.Y - 1f;
            int x = (int)System.Math.Floor(w.X), y = (int)System.Math.Floor(w.Y);
            Assert.AreEqual("willow", s.Villagers.FacedAt(x, y).Single().id);
            Assert.IsEmpty(s.Villagers.FacedAt(x, y - 2));
        }

        // Bản lưu từ lúc game mới có Chương 1 không có các mục của Chương 2
        [Test]
        public void ChapterOneSaveContinuesIntoChapterTwo()
        {
            Housed("willow");
            s.State.story.flags.Clear();
            s.Story.Set(StoryFlags.ChapterOneDone);
            string json = UnityEngine.JsonUtility.ToJson(s.State);
            string old = Regex.Replace(json, "\"village\":.*\"difficulty\"", "\"difficulty\"");
            old = Regex.Replace(old, ",\"work\":.*?\"costumeId\":\"[^\"]*\"", "");
            StringAssert.DoesNotContain("pantry", old);
            StringAssert.DoesNotContain("affinity", old);

            var state = UnityEngine.JsonUtility.FromJson<GameState>(old);
            Assert.IsTrue(SaveUpgrader.Prepare(state, db));
            var again = new GameSession(db, state);
            for (int i = 0; i < 3; i++) again.Clock.Sleep();
            Assert.IsTrue(again.Story.Has(StoryFlags.ChapterTwoStart));
            Assert.AreEqual(0, again.Meals.Portions);
            Assert.AreEqual(WorkKind.None, again.Work.WorkOf("willow"));
        }

        // Oliver dọn vào lúc sáng sớm: hôm đó chưa ai đói, người chơi có trọn một ngày để góp đồ ăn
        [Test]
        public void NobodyIsHungryOnTheMorningTheVillageOpens()
        {
            Housed("willow");
            s.State.story.flags.Remove(StoryFlags.VillageOpen);
            s.State.village.openDay = 0;
            s.Events.Subscribe<DayStarted>(_ => s.Story.Set(StoryFlags.VillageOpen));
            s.Clock.Sleep();
            Assert.IsTrue(s.Work.IsOpen);
            Assert.IsFalse(s.Villagers.IsHungry("willow"));
            s.Clock.Sleep();
            Assert.IsTrue(s.Villagers.IsHungry("willow"));
        }

        [Test]
        public void VillagersEatOnePortionADayAndRestWhenHungry()
        {
            Housed("willow", "finn");
            s.Inventory.Add("carrot", 3);
            s.Meals.Store(db.Item("carrot"), 3);
            s.Work.Assign("finn", WorkKind.Minerals);
            s.Clock.Sleep();
            Assert.AreEqual(1, s.Meals.Portions);
            Assert.AreEqual(8, s.Inventory.Count("stone"), "cấp 1 làm được 50% của 16");
            s.Clock.Sleep();
            Assert.AreEqual(16, s.Inventory.Count("stone"));
            Assert.IsTrue(s.Villagers.IsHungry("finn"), "người thứ hai không có phần");
            Assert.IsTrue(s.Story.Has(StoryFlags.VillageHungry));
            s.Clock.Sleep();
            Assert.AreEqual(16, s.Inventory.Count("stone"), "đói thì nghỉ làm");
            Assert.AreEqual(2, s.Villagers.Met.Count(), "không ai bỏ đi");
            s.Inventory.Add("carrot", 2);
            s.Meals.Store(db.Item("carrot"), 2);
            Assert.IsFalse(s.Villagers.IsHungry("finn"), "có đồ ăn thì làm lại ngay hôm đó");
        }

        // ---------- Giao việc và cấp nghề ----------

        [Test]
        public void FieldWorkerHarvestsReplantsAndWaters()
        {
            Housed("finn");
            for (int i = 0; i < 4; i++) Field(i, "carrot", 4);
            for (int i = 4; i < 8; i++) Field(i, "carrot", 1);
            s.Inventory.Add("carrot_seed", 3);
            s.Work.Assign("finn", WorkKind.Fields);
            s.Clock.Sleep();
            Assert.AreEqual(4, s.Inventory.Count("carrot"));
            Assert.AreEqual(0, s.Inventory.Count("carrot_seed"));
            Assert.AreEqual(7, s.World.RegionState.tiles.Count(t => t.crop == "carrot" && t.watered), "3 cây mới và 4 cây cũ");
        }

        [Test]
        public void FieldWorkIsLimitedByLevel()
        {
            Housed("finn");
            for (int i = 0; i < 36; i++) Field(i, "carrot", 0);
            s.Work.Assign("finn", WorkKind.Fields);
            s.Clock.Sleep();
            Assert.AreEqual(20, s.World.RegionState.tiles.Count(t => t.watered), "50% của 40");
        }

        [Test]
        public void LevelsUnlockWhatTheyShould()
        {
            Housed("willow", "finn", "oliver");
            int[] efficiency = { 50, 60, 70, 80, 90 }, uses = { 0, 0, 1, 1, 2 };
            for (int level = 1; level <= 5; level++)
            {
                if (level > 1) s.Villagers.AddAffinity("oliver", s.Villagers.PointsToNext("oliver"));
                Assert.AreEqual(level, s.Villagers.Level("oliver"));
                Assert.AreEqual(efficiency[level - 1], s.Villagers.Efficiency("oliver", s.Clock.Day));
                Assert.AreEqual(uses[level - 1], s.Villagers.UsesLeft("oliver"));
            }
        }

        [Test]
        public void OnlyTheRightJobGivesJobPoints()
        {
            Housed("willow", "finn");
            s.God.FeedVillage();
            s.Work.Assign("willow", WorkKind.Fields);
            s.Work.Assign("finn", WorkKind.Fields);
            s.Clock.Sleep();
            Assert.AreEqual(12 - VillagerSystem.JobDayPoints, s.Villagers.PointsToNext("willow"));
            Assert.AreEqual(12, s.Villagers.PointsToNext("finn"));
        }

        [Test]
        public void FishingWaitsForTheLakeAndTradesNeedTheirOwner()
        {
            Housed("willow");
            Assert.IsFalse(s.Work.Assign("willow", WorkKind.Fishing));
            Assert.IsFalse(s.Work.Assign("willow", WorkKind.Kitchen));
            Assert.IsTrue(s.Work.Assign("willow", WorkKind.Hunting));
        }

        [Test]
        public void LongHuntTakesDaysAndFood()
        {
            Housed("finn");
            s.God.FeedVillage();
            s.Work.Assign("finn", WorkKind.Hunting, 3);
            s.Clock.Sleep();
            Assert.IsTrue(s.Villagers.IsAway("finn"));
            Assert.AreEqual(18, s.Meals.Portions, "mang theo 2 phần, bữa sáng tính trong đó");
            Assert.IsFalse(s.Work.Assign("finn", WorkKind.Fields));
            s.Clock.Sleep();
            Assert.IsTrue(s.Villagers.IsAway("finn"));
            s.Clock.Sleep();
            Assert.IsFalse(s.Villagers.IsAway("finn"));
            bool caught = s.Inventory.Count("meat") > 0;
            Assert.AreNotEqual(caught, s.Work.IsResting("finn"), "về tay không thì nghỉ một ngày");
            if (caught) Assert.AreEqual(8, s.Inventory.Count("meat"), "4 thịt x 50% x 4,2");
        }

        [Test]
        public void HuntSucceedsAboutAsOftenAsTheLevelSays()
        {
            Housed("willow");
            s.Work.Assign("willow", WorkKind.Hunting);
            int won = 0, tries = 0;
            for (int i = 0; i < 1200; i++)
            {
                if (s.Meals.Portions < 5) s.God.FeedVillage();
                int before = s.Inventory.Count("meat");
                bool resting = s.Work.IsResting("willow");
                s.Clock.Sleep();
                if (resting) { Assert.AreEqual(before, s.Inventory.Count("meat")); continue; }
                tries++;
                if (s.Inventory.Count("meat") > before) won++;
            }
            Assert.AreEqual(0.5, won / (double)tries, 0.07);
        }

        [Test]
        public void ThreeNewActiveSkillsWork()
        {
            Housed("willow", "finn", "oliver", "rosie", "hazel");
            foreach (var who in new[] { "oliver", "rosie", "hazel" })
            {
                Assert.IsFalse(s.Villagers.UseSkill(who, 0, 0), "cấp 1 chưa dùng được");
                s.Villagers.AddAffinity(who, 30);
            }
            Assert.IsFalse(s.Villagers.UseSkill("oliver", 0, 0), "không có gì đang dựng");
            Assert.AreEqual(1, s.Villagers.UsesLeft("oliver"));
            s.World.RegionState.buildings.Add(new BuildingState { uid = 99, id = "small_house", x = 3, y = 3, nightsLeft = 1 });
            Assert.IsTrue(s.Villagers.UseSkill("oliver", 0, 0));
            Assert.AreEqual(0, s.World.Buildings.First(b => b.uid == 99).nightsLeft);

            Assert.IsTrue(s.Villagers.UseSkill("rosie", 0, 0));
            Assert.AreEqual(60, s.Villagers.Efficiency("willow", s.Clock.Day));
            Assert.AreEqual(50, s.Villagers.Efficiency("willow", s.Clock.Day + 1));

            s.Inventory.Add("wood", 10);
            Assert.IsFalse(s.Villagers.Transmute("hazel", db.Item("wood"), db.Item("stone")), "đá không phải món hiếm");
            Assert.IsTrue(s.Villagers.Transmute("hazel", db.Item("wood"), db.Item("hide")));
            Assert.AreEqual(0, s.Inventory.Count("wood"));
            Assert.AreEqual(1, s.Inventory.Count("hide"));
        }

        [Test]
        public void HerbsAreDoubledByHazelAndBellsOpenAtNight()
        {
            s.Forage.Grow();
            Assert.AreEqual(3, s.World.Props.Count(p => p.kind == PropKinds.Herb));
            Assert.AreEqual(3, s.World.Props.Count(p => p.kind == PropKinds.Mushroom));
            var bell = s.World.Props.First(p => p.kind == PropKinds.NightBell);
            Assert.IsFalse(s.Forage.Pick(bell));
            s.Clock.SetHour(19);
            Assert.IsTrue(s.Forage.Pick(bell));
            Assert.IsTrue(s.Forage.Pick(s.World.Props.First(p => p.kind == PropKinds.Herb)));
            Assert.AreEqual(1, s.Inventory.Count("herb"));
            Housed("willow", "finn", "oliver", "rosie", "hazel");
            Assert.IsTrue(s.Forage.Pick(s.World.Props.First(p => p.kind == PropKinds.Herb)));
            Assert.AreEqual(3, s.Inventory.Count("herb"));
        }

        // ---------- Thân thiết ----------

        [Test]
        public void TalkingAndGiftsRaiseAffinityOncePerDay()
        {
            Housed("willow");
            s.Villagers.Talk("willow");
            s.Villagers.Talk("willow");
            Assert.AreEqual(1, s.Villagers.Affinity("willow"));
            s.Inventory.Add("strawberry", 2);
            s.Inventory.Add("carrot", 1);
            Assert.IsTrue(s.Villagers.Gift("willow", db.Item("strawberry")));
            Assert.AreEqual(7, s.Villagers.Affinity("willow"));
            Assert.AreEqual(1, s.Story.Count(StoryCounters.GiftLiked));
            Assert.IsFalse(s.Villagers.Gift("willow", db.Item("strawberry")), "mỗi ngày một món");
            s.Clock.Sleep();
            Assert.IsTrue(s.Villagers.Gift("willow", db.Item("carrot")));
            Assert.AreEqual(9, s.Villagers.Affinity("willow"));
            Assert.AreEqual(1, s.Story.Count(StoryCounters.GiftLiked));
        }

        // ---------- Cửa hàng ----------

        [Test]
        public void ChapterTwoGoodsAppearAfterChapterOne()
        {
            var fresh = new GameSession(db, GameSession.NewGame(db, 1));
            Assert.IsTrue(fresh.Shop.ForSale.All(i => i.category == ItemCategory.Seed));
            Assert.IsFalse(fresh.Shop.Sells(db.Item("cabbage_seed")));
            fresh.Story.Set(StoryFlags.ChapterOneDone);
            foreach (var category in new[] { ItemCategory.Blueprint, ItemCategory.Building, ItemCategory.Gift }) Assert.IsTrue(fresh.Shop.ForSale.Any(i => i.category == category));
            var plan = db.Item("blueprint_garden_seat");
            Assert.IsTrue(fresh.Shop.Buy(plan, 1));
            Assert.IsFalse(fresh.Shop.Sells(plan));
            Assert.AreEqual(0, fresh.Inventory.Count(plan.id));
            Assert.IsTrue(fresh.Crafting.IsUnlocked(db.Recipes.First(r => r.id == "garden_seat")));
        }

        [Test]
        public void WeeklyOrderPaysDoubleAndRenews()
        {
            for (int i = 0; i < 6; i++) s.Clock.Sleep();
            Assert.AreEqual(0, s.Orders.Current.Count);
            s.Clock.Sleep();
            Assert.AreEqual(8, s.Clock.Day);
            Assert.AreEqual(3, s.Orders.Current.Count);
            var line = s.Orders.Current[0];
            int before = s.Inventory.Money;
            Assert.IsFalse(s.Orders.Deliver(line));
            s.Inventory.Add(line.id, line.count);
            Assert.IsTrue(s.Orders.Deliver(line));
            Assert.AreEqual(before + 2 * line.count * db.Item(line.id).sellPrice, s.Inventory.Money);
            Assert.IsFalse(s.Orders.Deliver(line));
            for (int i = 0; i < 7; i++) s.Clock.Sleep();
            Assert.AreEqual(3, s.Orders.Current.Count(o => !o.done));
        }

        // ---------- Vé may mắn ----------

        [Test]
        public void GachaRollsSeventyTwentyFiveFive()
        {
            int n = 60000;
            var rolls = Enumerable.Range(0, n).Select(_ => s.Gacha.Roll()).ToList();
            Assert.AreEqual(0.70, rolls.Count(r => r == GachaTier.Common) / (double)n, 0.01);
            Assert.AreEqual(0.25, rolls.Count(r => r == GachaTier.Rare) / (double)n, 0.01);
            Assert.AreEqual(0.05, rolls.Count(r => r == GachaTier.Epic) / (double)n, 0.01);
        }

        [Test]
        public void EpicComesWithinTwentyDrawsAndTheCounterIsSaved()
        {
            s.Gacha.AddTickets(2000);
            int since = 0, longest = 0;
            for (int i = 0; i < 2000; i++)
            {
                since++;
                if (s.Gacha.Draw().Reward.tier == GachaTier.Epic) { longest = Math.Max(longest, since); since = 0; Assert.AreEqual(20, s.Gacha.EpicIn); }
                else Assert.AreEqual(20 - since, s.Gacha.EpicIn);
            }
            Assert.LessOrEqual(longest, 20);
            var again = new GameSession(db, UnityEngine.JsonUtility.FromJson<GameState>(UnityEngine.JsonUtility.ToJson(s.State)));
            Assert.AreEqual(s.Gacha.EpicIn, again.Gacha.EpicIn);
            Assert.IsNull(new GameSession(db, GameSession.NewGame(db, 1)).Gacha.Draw(), "hết vé thì thôi");
        }

        [Test]
        public void DuplicatesBecomeShardsAndTenShardsBuyAPick()
        {
            s.Gacha.AddTickets(3000);
            int shards = 0;
            for (int i = 0; i < 3000; i++) { var r = s.Gacha.Draw(); if (r.Duplicate) { shards++; Assert.IsTrue(s.Gacha.IsCollectible(r.Reward)); } }
            Assert.AreEqual(shards, s.Gacha.Shards);
            Assert.Greater(shards, 100);

            var other = new GameSession(db, GameSession.NewGame(db, 1));
            var pick = other.Gacha.Exchangeable.First(g => g.costumeId == "willow_spring");
            other.Gacha.AddShards(9);
            Assert.IsFalse(other.Gacha.Exchange(pick));
            other.Gacha.AddShards(1);
            Assert.IsTrue(other.Gacha.Exchange(pick));
            Assert.AreEqual(0, other.Gacha.Shards);
            Assert.IsTrue(other.Gacha.IsOwned(pick));
            Assert.IsFalse(other.Gacha.IsCollectible(db.GachaRewards.First(g => g.id == "wood")));
        }

        [Test]
        public void DecorationsWithEffectsWork()
        {
            var t = Field(0, "carrot", 0);
            int x = s.World.Region.treeX - 8, y = s.World.Region.treeY - 6;
            s.World.Tile(x, y - 2).node = "";
            Assert.IsTrue(s.Buildings.PlaceFinished(db.Building("little_fountain"), x, y - 2));
            s.World.Tile(x - 1, y - 2).node = "";
            Assert.IsTrue(s.Buildings.PlaceFinished(db.Building("moon_lamp"), x - 1, y - 2));
            s.Clock.Sleep();
            Assert.IsTrue(t.watered);
            Assert.AreEqual(105, s.Energy.Current);
        }

        // ---------- Cờ ca rô ----------

        [Test]
        public void CaroVillagerPlaysLegalMovesAndBlocks()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var rng = new Random(seed);
                var g = new CaroGame(rng);
                while (!g.Over)
                {
                    int x, y;
                    do { x = rng.Next(CaroGame.Size); y = rng.Next(CaroGame.Size); } while (!g.Play(x, y));
                    if (g.Over) break;
                    int moves = g.Moves;
                    Assert.IsTrue(g.VillagerMove());
                    Assert.AreEqual(moves + 1, g.Moves);
                    Assert.AreEqual(CaroGame.Villager, g.At(g.LastX, g.LastY));
                }
                Assert.AreEqual(CaroGame.Villager, g.Winner, "đi bừa thì thua");
            }
            var h = new CaroGame(new Random(1));
            Assert.IsTrue(h.Play(3, 0));
            h.VillagerMove();
            Assert.IsFalse(h.Play(3, 0), "ô đã có quân");
            Assert.IsFalse(h.VillagerMove(), "chưa tới lượt");
        }

        [Test]
        public void CaroRaisesAffinityWinOrLose()
        {
            Housed("willow");
            Assert.IsTrue(s.Villagers.PlayedCaro("willow"));
            Assert.AreEqual(2, s.Villagers.Affinity("willow"));
        }

        // ---------- Bản lưu ----------

        [Test]
        public void EverythingNewSurvivesSaving()
        {
            Housed("willow", "finn");
            s.State.gacha.costumes.Add("willow_spring");
            s.Villagers.Wear("willow", "willow_spring");
            s.Work.Assign("finn", WorkKind.Minerals);
            s.God.FeedVillage();
            var again = UnityEngine.JsonUtility.FromJson<GameState>(UnityEngine.JsonUtility.ToJson(s.State));
            Assert.IsTrue(SaveUpgrader.Prepare(again, db));
            var s2 = new GameSession(db, again);
            Assert.AreEqual("willow_spring", s2.Villagers.Wearing("willow"));
            Assert.AreEqual(WorkKind.Minerals, s2.Work.WorkOf("finn"));
            Assert.AreEqual(20, s2.Meals.Portions);
            Assert.AreEqual(1, s2.Gacha.CostumesOf("willow").Count());
        }
    }
}
