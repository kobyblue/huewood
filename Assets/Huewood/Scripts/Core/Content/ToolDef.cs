using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum ToolKind { Hoe, WateringCan, Axe, Pickaxe }

    [Serializable]
    public class ToolDef
    {
        public string id;
        public string name;
        public ToolKind kind;
        public int order;
        public int level = 1;   // so với ResourceNodeDef.requiredLevel
        public int energyCost;
    }
}
