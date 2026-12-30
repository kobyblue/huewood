using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum PassiveSkill { None, WaterCrops, EarlyWarning }
    public enum ActiveSkill { None, GrowCrops, SureHunt }

    [Serializable]
    public class VillagerDef
    {
        public string id;
        public string name;
        public string title;          // chủng tộc và chức nghiệp
        public int order;

        public PassiveSkill passive;
        public int passiveAmount;     // số ô tưới, hoặc số ngày báo trước
        public string passiveText;

        public ActiveSkill active;
        public int usesPerDay = 1;
        public string activeName;
        public string activeText;
        public ItemStack[] huntRewards = new ItemStack[0];

        public string morningLine;
        public string dayLine;

        // Chỗ đứng khi chưa có nhà, tính từ gốc Cây Mẹ
        public int waitX;
        public int waitY;

        // Màu của hình tạm, dạng RRGGBB
        public string hairColor;
        public string skinColor;
        public string clothColor;
        public string accentColor;
        public bool pointedEars;
        public bool wolfEars;
    }
}
