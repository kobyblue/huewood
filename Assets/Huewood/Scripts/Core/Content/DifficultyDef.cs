using System;

namespace Huewood.Core
{
    [Serializable]
    public class DifficultyDef
    {
        public string id = "normal";
        public string name = "Trung bình";
        public string description;
        public int order;

        public int energyPercent = 100;   // 0 = làm việc không mất năng lượng
        public bool universalTool;        // một nông cụ làm mọi việc
        public int toolDurability;        // số lần dùng trước khi mòn, 0 = không mòn
        public int raidMinDays;           // 0 = không có thú phá ruộng
        public int raidMaxDays;
        public bool herd;                 // thú đi theo đàn
        public int faintMoneyPercent = 5;
        public bool faintLosesItem;
        public int sellPercent = 100;
    }
}
