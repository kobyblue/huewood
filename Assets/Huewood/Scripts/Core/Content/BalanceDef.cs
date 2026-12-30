using System;

namespace Huewood.Core
{
    // Các con số chung của cả game
    [Serializable]
    public class BalanceDef
    {
        public string startRegionId;
        public int startMoney;

        public int maxEnergy;

        public float dayStartHour;
        public float dayEndHour;
        public float realMinutesPerDay;

        public float walkSpeed;
        public float tiredSpeed;

        // Bán quá fullPriceLimit món cùng loại trong ngày thì chỉ còn overLimitPercent % giá
        public int fullPriceLimit;
        public int overLimitPercent;

        // Túi và rương: mỗi ô chứa tối đa stackSize món cùng loại
        public int bagSlots = 12;
        public int chestSlots = 24;
        public int stackSize = 99;

        public int blessingEnergy = 10;   // Phước lành: năng lượng thêm mỗi sáng
        public int bowEnergy = 2;
    }
}
