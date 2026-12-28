using System;

namespace Huewood.Core
{
    // Thứ nằm trên bản đồ và khai thác được: cây, đá, sau này là quặng, đất sét...
    [Serializable]
    public class ResourceNodeDef
    {
        public string id;
        public string name;
        public ToolKind tool;
        public int requiredLevel = 1;
        public string tooHardMessage;  // hiện khi cấp nông cụ chưa đủ
        public int hits;               // số nhát để phá
        public string dropItemId;
        public int dropAmount;
    }
}
