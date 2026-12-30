using System.Collections.Generic;

namespace Huewood.Core
{
    // Mọi dữ liệu đưa vào GameDatabase. Phần nào chưa có thì để trống.
    public class GameContent
    {
        public BalanceDef Balance;
        public IEnumerable<ItemDef> Items = new ItemDef[0];
        public IEnumerable<CropDef> Crops = new CropDef[0];
        public IEnumerable<ToolDef> Tools = new ToolDef[0];
        public IEnumerable<ResourceNodeDef> Nodes = new ResourceNodeDef[0];
        public IEnumerable<RegionDef> Regions = new RegionDef[0];
        public IEnumerable<RecipeDef> Recipes = new RecipeDef[0];
        public IEnumerable<BuildingDef> Buildings = new BuildingDef[0];
        public IEnumerable<VillagerDef> Villagers = new VillagerDef[0];
        public IEnumerable<AnimalDef> Animals = new AnimalDef[0];
        public IEnumerable<DifficultyDef> Difficulties = new DifficultyDef[0];
        public IEnumerable<QuestDef> Quests = new QuestDef[0];
        public IEnumerable<GachaRewardDef> GachaRewards = new GachaRewardDef[0];
        public IEnumerable<CostumeDef> Costumes = new CostumeDef[0];
        public IEnumerable<DialogueScene> Scenes = new DialogueScene[0];
    }
}
