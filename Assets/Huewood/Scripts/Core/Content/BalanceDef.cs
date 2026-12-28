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
        public int faintMoneyPercent;

        public float dayStartHour;
        public float dayEndHour;
        public float realMinutesPerDay;

        public float walkSpeed;
        public float tiredSpeed;

        // Bán quá fullPriceLimit món cùng loại trong ngày thì chỉ còn overLimitPercent % giá
        public int fullPriceLimit;
        public int overLimitPercent;
    }
}
