using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum ItemCategory { Produce, Seed, Material, Building, Keepsake, Food, Gift, Blueprint }

    [Serializable]
    public class ItemDef
    {
        public string id;
        public string name;
        public ItemCategory category;
        public int order;      // thứ tự hiện trong danh sách
        public int buyPrice;   // 0 = mèo không bán
        public int sellPrice;  // 0 = mèo không mua
        public string description;
        public bool isBow;
        public int extraBagSlots;

        public int energy;            // ăn vào hồi bao nhiêu, 0 = không ăn được
        public bool villagerFood;     // dân làng ăn được, ngoài nông sản và món nấu
        public bool everyoneLikes;    // dân làng nào cũng thích được tặng
        public int giftPoints;        // thân thiết khi tặng, 0 = theo mức thường
        public int winterEnergy;      // có món này thì mùa Đông thêm năng lượng mỗi sáng
        public string shopFlag;       // mèo chỉ bán sau mốc này
        public string blueprintFlag;  // bản thiết kế: mua xong thì qua mốc này, công thức mở theo
        public bool commonResource;   // Hazel đổi được 10 món này
        public bool rareResource;     // lấy 1 món này
    }
}
