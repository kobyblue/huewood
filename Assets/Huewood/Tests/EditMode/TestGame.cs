using System.Collections.Generic;
using System.Linq;
using Huewood.Core;

namespace Huewood.Tests
{
    // Bộ dữ liệu nhỏ, tách khỏi dữ liệu thật để chỉnh cân bằng game không làm hỏng test
    public class TestGame
    {
        public readonly GameDatabase Db;
        public readonly GameSession Session;
        public readonly List<string> Messages = new List<string>();

        public TestGame(GameState state = null)
        {
            Db = CreateDb();
            Session = new GameSession(Db, state ?? GameSession.NewGame(Db, 1));
            Session.Events.Subscribe<MessageShown>(e => Messages.Add(e.Text));
        }

        public static GameDatabase CreateDb(params CropDef[] extraCrops)
        {
            var items = new[]
            {
                new ItemDef { id = "carrot", name = "Cà rốt", category = ItemCategory.Produce, sellPrice = 35 },
                new ItemDef { id = "carrot_seed", name = "Hạt cà rốt", category = ItemCategory.Seed, buyPrice = 15 },
                new ItemDef { id = "wood", name = "Gỗ", category = ItemCategory.Material, sellPrice = 3 },
                new ItemDef { id = "stone", name = "Đá", category = ItemCategory.Material, sellPrice = 3 },
            };
            var crops = new[]
            {
                new CropDef { id = "carrot", name = "Cà rốt", seedItemId = "carrot_seed", produceItemId = "carrot", days = 2, yield = 2, colorPoints = 5 },
            };
            var tools = new[]
            {
                new ToolDef { id = "hoe", kind = ToolKind.Hoe, order = 0, energyCost = 2 },
                new ToolDef { id = "can", kind = ToolKind.WateringCan, order = 1, energyCost = 1 },
                new ToolDef { id = "axe", kind = ToolKind.Axe, order = 2, energyCost = 4 },
                new ToolDef { id = "stone_axe", name = "Rìu đá", kind = ToolKind.Axe, order = 2, level = 2, energyCost = 4 },
                new ToolDef { id = "pickaxe", kind = ToolKind.Pickaxe, order = 3, energyCost = 4 },
            };
            var nodes = new[]
            {
                new ResourceNodeDef { id = "tree", tool = ToolKind.Axe, hits = 3, dropItemId = "wood", dropAmount = 3 },
                new ResourceNodeDef { id = "deep_tree", tool = ToolKind.Axe, requiredLevel = 2, tooHardMessage = "quá cứng", hits = 5, dropItemId = "wood", dropAmount = 5 },
                new ResourceNodeDef { id = "rock", tool = ToolKind.Pickaxe, hits = 2, dropItemId = "stone", dropAmount = 2 },
            };
            var region = new RegionDef
            {
                id = "forest", name = "Rừng", width = 20, height = 16, treeX = 10, treeY = 9, catX = 13, catY = 7,
                borderNodeId = "deep_tree", borderSize = 2, treeNodeId = "tree", rockNodeId = "rock", clearRadius = 100f,
                colorGoal = 10, colorStartRadius = 2f, colorEndRadius = 20f,
            };
            var balance = new BalanceDef
            {
                startRegionId = "forest", startMoney = 200, maxEnergy = 100,
                dayStartHour = 6, dayEndHour = 24, realMinutesPerDay = 15, walkSpeed = 4, tiredSpeed = 2,
                fullPriceLimit = 20, overLimitPercent = 70,
            };
            var content = new GameContent
            {
                Balance = balance, Items = items.Concat(Chapter1Items()), Crops = crops.Concat(extraCrops), Tools = tools, Nodes = nodes, Regions = new[] { region },
            };
            AddChapter1(content);
            return new GameDatabase(content);
        }

        static ItemDef[] Chapter1Items()
        {
            return new[]
            {
                new ItemDef { id = "bench", name = "Bàn chế tạo", category = ItemCategory.Building },
                new ItemDef { id = "chest", name = "Rương", category = ItemCategory.Building },
                new ItemDef { id = "fence", name = "Hàng rào gỗ", category = ItemCategory.Building },
                new ItemDef { id = "gate", name = "Cổng gỗ", category = ItemCategory.Building },
                new ItemDef { id = "house", name = "Nhà nhỏ", category = ItemCategory.Building },
                new ItemDef { id = "meat", name = "Thịt", category = ItemCategory.Material, sellPrice = 20 },
                new ItemDef { id = "hide", name = "Da thú", category = ItemCategory.Material, sellPrice = 25 },
                new ItemDef { id = "bow", name = "Cung gỗ", category = ItemCategory.Keepsake, isBow = true },
                new ItemDef { id = "bag", name = "Túi da", category = ItemCategory.Keepsake, extraBagSlots = 2 },
            };
        }

        static void AddChapter1(GameContent c)
        {
            c.Recipes = new[]
            {
                new RecipeDef { id = "bench", outputItemId = "bench", unlockItemId = "wood", ingredients = new[] { Stack("wood", 10), Stack("stone", 4) } },
                new RecipeDef { id = "chest", outputItemId = "chest", unlockItemId = "wood", needsBench = true, ingredients = new[] { Stack("wood", 15) } },
                new RecipeDef { id = "stone_axe", outputToolId = "stone_axe", unlockItemId = "stone", needsBench = true, ingredients = new[] { Stack("wood", 10), Stack("stone", 8) } },
                new RecipeDef { id = "house", outputItemId = "house", unlockFlag = "met_willow", needsBench = true, money = 100, ingredients = new[] { Stack("wood", 40) } },
            };
            c.Buildings = new[]
            {
                new BuildingDef { id = "bench", kind = BuildingKind.Bench },
                new BuildingDef { id = "chest", kind = BuildingKind.Chest },
                new BuildingDef { id = "fence", kind = BuildingKind.Fence, durability = 50, repairItemId = "wood", repairAmount = 1 },
                new BuildingDef { id = "gate", kind = BuildingKind.Gate, durability = 50, repairItemId = "wood", repairAmount = 1 },
                new BuildingDef { id = "house", kind = BuildingKind.House, width = 3, height = 2, nights = 1 },
            };
            c.Villagers = new[]
            {
                new VillagerDef { id = "willow", name = "Willow", passive = PassiveSkill.WaterCrops, passiveAmount = 3, active = ActiveSkill.GrowCrops },
                new VillagerDef { id = "finn", name = "Finn", passive = PassiveSkill.EarlyWarning, passiveAmount = 2, active = ActiveSkill.SureHunt, huntRewards = new[] { Stack("meat", 3), Stack("hide", 2) } },
            };
            c.Animals = new[]
            {
                new AnimalDef { id = "rabbit", name = "Thỏ", strength = 15, herdSize = 2, appetite = 1, perDay = 2, speed = 2, drops = new[] { Stack("meat", 1), Stack("hide", 1) } },
                new AnimalDef { id = "deer", name = "Hươu", big = true, strength = 40, herdSize = 1, appetite = 2, perDay = 1, speed = 2, raidFromDay = 1, drops = new[] { Stack("meat", 2), Stack("hide", 2) } },
            };
            c.Difficulties = new[]
            {
                new DifficultyDef { id = "easy", name = "Dễ", energyPercent = 0, universalTool = true, faintMoneyPercent = 0 },
                new DifficultyDef { id = "normal", name = "Trung bình", raidMinDays = 5, raidMaxDays = 7 },
                new DifficultyDef { id = "hard", name = "Khó", energyPercent = 150, toolDurability = 3, raidMinDays = 3, raidMaxDays = 4, herd = true, faintMoneyPercent = 10, faintLosesItem = true, sellPercent = 90 },
            };
            c.Quests = new[]
            {
                new QuestDef { id = "q1", code = "Q1", name = "Người mới", requires = new[] { StoryFlags.IntroSeen }, rewards = new[] { Stack("carrot_seed", 5) }, objectives = new[]
                {
                    new ObjectiveDef { kind = ObjectiveKind.Counter, target = "plant", count = 1, text = "Gieo hạt" },
                    new ObjectiveDef { kind = ObjectiveKind.Counter, target = "water", count = 1, text = "Tưới" },
                } },
                new QuestDef { id = "q2", code = "Q2", name = "Màu đầu tiên", requires = new[] { "done_q1" }, objectives = new[]
                {
                    new ObjectiveDef { kind = ObjectiveKind.Color, count = 100, text = "Trả màu" },
                } },
            };
        }

        public static ItemStack Stack(string id, int count) { return new ItemStack { id = id, count = count }; }

        public void Give(string id, int count) { Session.Inventory.Add(id, count); }

        public void Sleep(int nights = 1) { for (int i = 0; i < nights; i++) Session.Clock.Sleep(); }

        public BuildingState Build(string id, int x, int y)
        {
            Give(id, 1);
            Session.Buildings.Place(Db.Building(id), x, y);
            return Session.World.BuildingAt(x, y);
        }

        // Ô trống ngay dưới chân người chơi
        public int X { get { return Session.Player.TileX; } }
        public int Y { get { return Session.Player.TileY - 1; } }
        public TileState Target { get { return Session.World.Tile(X, Y); } }

        public bool Use(string slotId)
        {
            var slot = Session.Toolbar.First(s => s.Id == slotId);
            return Session.Use(slot, X, Y);
        }

        public void PlantCarrot()
        {
            Session.Inventory.Add("carrot_seed", 1);
            Use("hoe");
            Use("carrot");
        }

        public void WaterAndSleep()
        {
            Use("can");
            Session.Clock.Sleep();
            // Ngủ dậy thì đứng ở chỗ khác, quay lại chỗ cũ
            Session.State.player.x = 10.5f;
            Session.State.player.y = 6.5f;
        }
    }
}
