using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum GachaTier { Common, Rare, Epic }

    // Một phần thưởng của vé may mắn: vật phẩm, hạt giống trong mùa, hoặc trang phục
    [Serializable]
    public class GachaRewardDef
    {
        public string id;
        public GachaTier tier;
        public int order;
        public string itemId;
        public int count = 1;
        public bool seasonSeeds;      // hạt giống của mùa hiện tại, chọn lúc quay
        public string costumeId;
    }

    // Trang phục của một dân làng. Màu dạng RRGGBB, để trống thì giữ màu cũ.
    [Serializable]
    public class CostumeDef
    {
        public string id;
        public string name;
        public string villagerId;
        public string clothColor;
        public string accentColor;
        public string hatColor;
    }
}
