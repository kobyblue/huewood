using System;

namespace Huewood.Core
{
    [Serializable]
    public class CropDef
    {
        public string id;
        public string name;
        public int order;            // thứ tự ô hạt giống trên thanh công cụ
        public string seedItemId;
        public string produceItemId;
        public int days;             // số ngày lớn
        public int yield;            // số lượng thu mỗi ô
        public int colorPoints;      // lượng màu trả lại cho khu rừng khi thu hoạch
    }
}
