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
        public int regrowDays;       // thu xong thì mấy ngày lại ra quả, 0 = thu một lần là hết

        // Mùa gieo được. Không đánh dấu mùa nào = gieo được quanh năm.
        public bool spring, summer, autumn, winter;

        public bool GrowsIn(Season s)
        {
            if (!spring && !summer && !autumn && !winter) return true;
            return s == Season.Spring ? spring : s == Season.Summer ? summer : s == Season.Autumn ? autumn : winter;
        }

        public string SeasonText
        {
            get
            {
                var list = new System.Collections.Generic.List<string>();
                for (int i = 0; i < Seasons.Count; i++) if (GrowsIn((Season)i)) list.Add(Seasons.Name((Season)i));
                return list.Count == Seasons.Count ? "quanh năm" : string.Join(", ", list);
            }
        }
    }
}
