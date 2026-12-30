using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum ItemCategory { Produce, Seed, Material, Building, Keepsake }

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
    }
}
