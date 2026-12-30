using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum PassiveSkill { None, WaterCrops, EarlyWarning, CheaperBuildings, BetterMeals, DoubleHerbs }
    public enum ActiveSkill { None, GrowCrops, SureHunt, FinishBuilding, Feast, Transmute }

    // Chỗ làm việc. Ba chỗ cuối chỉ dành cho người có đúng nghề đó.
    public enum WorkKind { None, Fields, Fishing, Minerals, Hunting, Construction, Kitchen, HerbTent }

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
        public int activeFromLevel = 1;
        public string activeName;
        public string activeText;
        public ItemStack[] huntRewards = new ItemStack[0];

        public WorkKind job;          // làm đúng nghề thì lên cấp
        public string favoriteItemId;

        public string morningLine;
        public string dayLine;
        public string eveningLine;    // ở sảnh
        public string likedLine;      // nhận món thích
        public string hungryLine;     // chưa có phần ăn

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
        public string hatColor;       // để trống = không đội mũ
        public bool pointedHat;
    }
}
