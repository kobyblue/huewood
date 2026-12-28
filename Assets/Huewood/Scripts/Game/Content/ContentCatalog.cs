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
        public readonly ItemAsset[] Items;
        public readonly CropAsset[] Crops;
        public readonly ToolAsset[] Tools;
        public readonly ResourceNodeAsset[] Nodes;

        ContentCatalog()
        {
            Items = Resources.LoadAll<ItemAsset>("Data");
            Crops = Resources.LoadAll<CropAsset>("Data");
            Tools = Resources.LoadAll<ToolAsset>("Data");
            Nodes = Resources.LoadAll<ResourceNodeAsset>("Data");
            var regions = Resources.LoadAll<RegionAsset>("Data");
            var balance = Resources.LoadAll<BalanceAsset>("Data").FirstOrDefault();

            Database = new GameDatabase(balance == null ? null : balance.def,
                Items.Select(a => a.def), Crops.Select(a => a.def), Tools.Select(a => a.def),
                Nodes.Select(a => a.def), regions.Select(a => a.def));
        }

        public static ContentCatalog Load() { return new ContentCatalog(); }

        public List<string> Validate() { return Database.Validate(); }
    }
}
