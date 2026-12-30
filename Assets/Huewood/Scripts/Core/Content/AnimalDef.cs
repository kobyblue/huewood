using System;

namespace Huewood.Core
{
    [Serializable]
    public class AnimalDef
    {
        public string id;
        public string name;
        public bool big;
        public int perDay;            // số con xuất hiện trong rừng mỗi ngày
        public float speed;
        public ItemStack[] drops = new ItemStack[0];

        // Phá ruộng
        public int herdSize;          // số con khi đi theo đàn, 0 = không đi theo đàn
        public int raidFromDay;       // 0 = không bao giờ đi phá ruộng một mình
        public int strength;          // sức phá hàng rào mỗi đêm
        public int appetite;          // số cây ăn mất khi vào được ruộng
    }
}
