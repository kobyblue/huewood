using System.Collections.Generic;

namespace Huewood.Core
{
    // Một ô trên thanh công cụ: hoặc là nông cụ, hoặc là hạt giống
    public class ToolbarSlot
    {
        public ToolDef Tool;
        public CropDef Crop;
    }

    // Một lượt chơi: tạo các hệ thống và nối chúng với nhau.
    // Thêm hệ thống mới thì tạo nó trong hàm khởi tạo ở đây.
    public class GameSession
    {
        public readonly GameDatabase Db;
        public readonly GameState State;
        public readonly EventBus Events = new EventBus();

        public readonly ClockSystem Clock;
        public readonly InventorySystem Inventory;
        public readonly EnergySystem Energy;
        public readonly WorldSystem World;
        public readonly PlayerSystem Player;
        public readonly FarmingSystem Farming;
        public readonly GatheringSystem Gathering;
        public readonly ColorSystem Color;
        public readonly ShopSystem Shop;
        public readonly StorySystem Story;

        public readonly IReadOnlyList<ToolbarSlot> Toolbar;

        public GameSession(GameDatabase db, GameState state)
        {
            Db = db;
            State = state;

            Clock = new ClockSystem(state.clock, db.Balance, Events);
            Inventory = new InventorySystem(state.inventory, db, Events);
            Energy = new EnergySystem(state.player, db.Balance, Inventory, Clock, Events);
            World = new WorldSystem(state.world, db, Events);
            Player = new PlayerSystem(state.player, db.Balance, World, Events);
            Farming = new FarmingSystem(db, World, Inventory, Energy, Events);
            Gathering = new GatheringSystem(db, World, Inventory, Energy, Events);
            Color = new ColorSystem(World, Events);
            Shop = new ShopSystem(state.shop, db, Inventory, Events);
            Story = new StorySystem(state.story);

            var slots = new List<ToolbarSlot>();
            foreach (var tool in db.Tools) slots.Add(new ToolbarSlot { Tool = tool });
            foreach (var crop in db.Crops) slots.Add(new ToolbarSlot { Crop = crop });
            Toolbar = slots;
        }

        public static GameState NewGame(GameDatabase db, int seed)
        {
            var region = db.Region(db.Balance.startRegionId);
            var s = new GameState();
            s.clock.minutes = db.Balance.dayStartHour * 60f;
            s.player.energy = db.Balance.maxEnergy;
            s.player.x = region.treeX + 0.5f;
            s.player.y = region.treeY - 2.5f;
            s.inventory.money = db.Balance.startMoney;
            s.world.currentRegionId = region.id;
            s.world.regions.Add(RegionGenerator.Create(region, seed));
            return s;
        }

        // Dùng món đang cầm lên một ô. Cây chín thì luôn được thu hoạch.
        public bool Use(ToolbarSlot slot, int x, int y)
        {
            if (!World.InMap(x, y) || !Player.InReach(x, y)) return false;
            if (Farming.IsRipe(World.Tile(x, y))) return Farming.Harvest(x, y);
            if (slot.Crop != null) return Farming.Plant(slot.Crop, x, y);

            switch (slot.Tool.kind)
            {
                case ToolKind.Hoe: return Farming.Till(slot.Tool, x, y);
                case ToolKind.WateringCan: return Farming.Water(slot.Tool, x, y);
                default: return Gathering.Hit(slot.Tool, x, y);
            }
        }
    }
}
