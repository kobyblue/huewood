using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Nạp mọi file dữ liệu trong Assets/Huewood/Resources/Data.
    // Thêm nội dung mới chỉ cần tạo file trong thư mục đó, không phải khai báo ở đâu khác.
    public class ContentCatalog
    {
        public readonly GameDatabase Database;
        public readonly ItemAsset[] Items = Load<ItemAsset>();
        public readonly CropAsset[] Crops = Load<CropAsset>();
        public readonly ToolAsset[] Tools = Load<ToolAsset>();
        public readonly ResourceNodeAsset[] Nodes = Load<ResourceNodeAsset>();
        public readonly BuildingAsset[] Buildings = Load<BuildingAsset>();
        public readonly VillagerAsset[] Villagers = Load<VillagerAsset>();
        public readonly AnimalAsset[] Animals = Load<AnimalAsset>();

        readonly List<string> errors = new List<string>();

        ContentCatalog()
        {
            var balance = Load<BalanceAsset>().FirstOrDefault();
            Database = new GameDatabase(new GameContent
            {
                Balance = balance == null ? null : balance.def,
                Items = Items.Select(a => a.def),
                Crops = Crops.Select(a => a.def),
                Tools = Tools.Select(a => a.def),
                Nodes = Nodes.Select(a => a.def),
                Regions = Load<RegionAsset>().Select(a => a.def),
                Recipes = Load<RecipeAsset>().Select(a => a.def),
                Buildings = Buildings.Select(a => a.def),
                Villagers = Villagers.Select(a => a.def),
                Animals = Animals.Select(a => a.def),
                Difficulties = Load<DifficultyAsset>().Select(a => a.def),
                Quests = Load<QuestAsset>().Select(a => a.def),
                GachaRewards = Load<GachaRewardAsset>().Select(a => a.def),
                Costumes = Load<CostumeAsset>().Select(a => a.def),
                Scenes = LoadScenes(),
            });
        }

        static T[] Load<T>() where T : Object { return Resources.LoadAll<T>("Data"); }

        // Xếp theo tên file, vì cảnh ở trước được diễn trước
        List<DialogueScene> LoadScenes()
        {
            var scenes = new List<DialogueScene>();
            foreach (var file in Resources.LoadAll<TextAsset>("Data/Dialogue").OrderBy(f => f.name, System.StringComparer.Ordinal))
            {
                try { scenes.AddRange(DialogueParser.Parse(file.name, file.text)); }
                catch (DialogueError e) { errors.Add(e.Message); }
            }
            return scenes;
        }

        public static ContentCatalog Load() { return new ContentCatalog(); }

        public List<string> Validate() { return errors.Concat(Database.Validate()).ToList(); }
    }
}
