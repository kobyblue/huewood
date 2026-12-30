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

        public int seasonDays = 28;
        public float eveningHour = 19f;   // dân làng tới sảnh, hoa chuông đêm nở

        // Vé may mắn của mèo
        public int ticketPrice = 300;
        public int rarePercent = 25;
        public int epicPercent = 5;
        public int epicWithin = 20;       // chắc chắn có món sử thi trong từng này lượt
        public int shardsPerPick = 10;

        // Dân làng làm việc: năng suất của người chơi tự làm trong một ngày, nhân với hiệu suất theo cấp
        public int fieldActions = 40;     // số lần tưới, thu, gieo
        public int stonePerDay = 16;
        public int meatPerDay = 4;
        public int hidePerDay = 2;
        public int craftPerDay = 4;       // Oliver, Rosie, Hazel làm nghề riêng
        public int woodPerDay = 12;       // Oliver
    }
}
