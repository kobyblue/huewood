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
                startRegionId = "forest", startMoney = 200, maxEnergy = 100, faintMoneyPercent = 5,
                dayStartHour = 6, dayEndHour = 24, realMinutesPerDay = 15, walkSpeed = 4, tiredSpeed = 2,
                fullPriceLimit = 20, overLimitPercent = 70,
            };
            return new GameDatabase(balance, items, crops.Concat(extraCrops), tools, nodes, new[] { region });
        }

        // Ô trống ngay dưới chân người chơi
        public int X { get { return Session.Player.TileX; } }
        public int Y { get { return Session.Player.TileY - 1; } }
        public TileState Target { get { return Session.World.Tile(X, Y); } }

        public bool Use(string slotId)
        {
            var slot = Session.Toolbar.First(s => (s.Tool != null ? s.Tool.id : s.Crop.id) == slotId);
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
