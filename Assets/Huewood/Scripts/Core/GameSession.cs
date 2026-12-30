using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Một ô trên thanh công cụ: nông cụ, hạt giống, công trình đang cầm, cây cung, hoặc nông cụ vạn năng ở mức dễ
    public class ToolbarSlot
    {
        public ToolDef Tool;
        public CropDef Crop;
        public ItemDef Item;
        public bool Universal;

        public string Id { get { return Universal ? "universal" : Tool != null ? Tool.id : Crop != null ? Crop.id : Item.id; } }
    }

    // Một lượt chơi: tạo các hệ thống và nối chúng với nhau.
    // Thêm hệ thống mới thì tạo nó trong hàm khởi tạo ở đây.
    public class GameSession
    {
        public readonly GameDatabase Db;
        public readonly GameState State;
        public readonly EventBus Events = new EventBus();

        public readonly ClockSystem Clock;
        public readonly StorySystem Story;
        public readonly DifficultySystem Difficulty;
        public readonly InventorySystem Inventory;
        public readonly ToolSystem Tools;
        public readonly UniversalTool Universal;
        public readonly WeatherSystem Weather;
        public readonly GodTools God;
        public readonly EnergySystem Energy;
        public readonly WorldSystem World;
        public readonly PlayerSystem Player;
        public readonly FarmingSystem Farming;
        public readonly GatheringSystem Gathering;
        public readonly ColorSystem Color;
        public readonly ShopSystem Shop;
        public readonly CraftingSystem Crafting;
        public readonly BuildingSystem Buildings;
        public readonly VillagerSystem Villagers;
        public readonly AnimalSystem Animals;
        public readonly RockSystem Rocks;
        public readonly QuestSystem Quests;
        public readonly StoryDirector Director;
        public readonly GachaSystem Gacha;
        public readonly OrderSystem Orders;
        public readonly ForageSystem Forage;
        public readonly MealSystem Meals;
        public readonly WorkSystem Work;
        public readonly DecorSystem Decor;

        List<ToolbarSlot> toolbar;

        // Thứ tự tạo cũng là thứ tự nhận tin DayStarted: cây lớn, nhà xong, Willow tưới, dân làng làm việc rồi ăn sáng, thú tới, đá mọc, rồi tới cốt truyện
        public GameSession(GameDatabase db, GameState state)
        {
            Db = db;
            State = state;
            var rng = new Random();

            Clock = new ClockSystem(state.clock, db.Balance, Events);
            Story = new StorySystem(state.story, Events);
            Difficulty = new DifficultySystem(state, db, Events);
            Inventory = new InventorySystem(state.inventory, db, Events);
            Tools = new ToolSystem(state.player, db, Inventory, Difficulty, Events);
            Energy = new EnergySystem(state.player, db.Balance, Inventory, Clock, Difficulty, Tools, Story, Events);
            World = new WorldSystem(state.world, db, Events);
            Player = new PlayerSystem(state.player, db.Balance, World, Events);
            Farming = new FarmingSystem(db, World, Inventory, Energy, Clock, Story, Events);
            Weather = new WeatherSystem(state.clock, World, Events);
            Universal = new UniversalTool(db, World, Tools);
            Gathering = new GatheringSystem(db, World, Inventory, Energy, Story, Events);
            Color = new ColorSystem(World, Events);
            Shop = new ShopSystem(state.shop, db, Inventory, Difficulty, Clock, Story, Events);
            Buildings = new BuildingSystem(db, World, Player, Inventory, Story, Events);
            Villagers = new VillagerSystem(state, db, World, Farming, Inventory, Player, Buildings, Clock, Story, Events, rng);
            Crafting = new CraftingSystem(state.inventory, db, Inventory, Tools, World, Player, Villagers, Story, Events);
            Meals = new MealSystem(state, db, Inventory, Energy, Villagers, Story, Events);
            Work = new WorkSystem(state, db, World, Clock, Farming, Inventory, Buildings, Villagers, Meals, Story, Events, rng);
            Animals = new AnimalSystem(state.animals, db, World, Clock, Player, Inventory, Energy, Buildings, Villagers, Difficulty, Story, Events, rng);
            Rocks = new RockSystem(World, Story, Events, rng);
            Forage = new ForageSystem(db, World, Clock, Inventory, Villagers, Story, Events, rng);
            Decor = new DecorSystem(db, World, Energy, Events);
            Orders = new OrderSystem(state.orders, db, Clock, Inventory, Difficulty, Story, Events, rng);
            Gacha = new GachaSystem(state.gacha, db, Inventory, Shop, Story, Events, rng);
            Quests = new QuestSystem(db, Story, World, Villagers, Color, Inventory, Difficulty, Shop, Gacha, Events);
            Director = new StoryDirector(this);
            God = new GodTools(this);

            Events.Subscribe<InventoryChanged>(_ => toolbar = null);
            Events.Subscribe<DifficultyChanged>(_ => toolbar = null);
            Events.Subscribe<FlagSet>(_ => toolbar = null);
            Events.Subscribe<DayStarted>(_ => toolbar = null);
        }

        // Nông cụ, hạt giống, rồi tới những thứ đang có trong túi mà cầm lên dùng được
        public IReadOnlyList<ToolbarSlot> Toolbar
        {
            get
            {
                if (toolbar != null) return toolbar;
                toolbar = new List<ToolbarSlot>();
                if (Difficulty.Current.universalTool) toolbar.Add(new ToolbarSlot { Universal = true });
                else foreach (var tool in Tools.InHand) toolbar.Add(new ToolbarSlot { Tool = tool });
                // Hạt đang bán trong mùa thì luôn có ô, hạt khác thì có trong túi mới hiện
                foreach (var crop in Db.Crops)
                    if (Inventory.Count(crop.seedItemId) > 0 || Shop.Sells(Db.Item(crop.seedItemId))) toolbar.Add(new ToolbarSlot { Crop = crop });
                foreach (var item in Db.Items)
                    if ((item.isBow || Db.Building(item.id) != null) && Inventory.Count(item.id) > 0) toolbar.Add(new ToolbarSlot { Item = item });
                return toolbar;
            }
        }

        public void SetDifficulty(string id) { Difficulty.Set(id); }

        // Phần chuyển động theo thời gian thật
        public void Tick(float dt)
        {
            Villagers.Tick(dt);
            Animals.Tick(dt);
            Clock.Tick(dt);
            Universal.Tick(dt);
            Director.Tick();
        }

        public static GameState NewGame(GameDatabase db, int seed, string difficulty = GameDatabase.DefaultDifficulty)
        {
            var region = db.Region(db.Balance.startRegionId);
            var s = new GameState { difficulty = difficulty };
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
            if (slot.Item != null) return PlaceItem(slot.Item, x, y);
            var tool = slot.Universal ? Universal.Choose(x, y) : slot.Tool;
            return tool != null && UseTool(tool, x, y);
        }

        bool UseTool(ToolDef tool, int x, int y)
        {
            switch (tool.kind)
            {
                case ToolKind.Hoe: return Farming.Till(tool, x, y);
                case ToolKind.WateringCan: return Farming.Water(tool, x, y);
                case ToolKind.Pickaxe: return World.Tile(x, y).tilled ? Farming.Untill(tool, x, y) : Gathering.Hit(tool, x, y);
                default: return Gathering.Hit(tool, x, y);
            }
        }

        bool PlaceItem(ItemDef item, int x, int y)
        {
            var def = Db.Building(item.id);
            if (def == null) return false;
            int originX, originY;
            Buildings.Origin(def, x, y, out originX, out originY);
            return Buildings.Place(def, originX, originY);
        }
    }
}
