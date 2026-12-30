using System;

namespace Huewood.Core
{
    // Một vùng đất. Màu lan ra từ tâm Cây Mẹ (treeX, treeY).
    [Serializable]
    public class RegionDef
    {
        public string id;
        public string name;
        public int width;
        public int height;

        public int treeX;
        public int treeY;
        public int catX;
        public int catY;

        // Sinh bản đồ
        public string borderNodeId;   // vật chắn quanh mép bản đồ
        public int borderSize;
        public string treeNodeId;
        public string rockNodeId;
        public float clearRadius;     // khoảng trống quanh Cây Mẹ
        public float treeChance;      // tỉ lệ có cây ngay ngoài khoảng trống
        public float treeChancePerTile;
        public float treeChanceMax;
        public float rockChance;

        // Đá mọc lại: cứ rockDays ngày thêm rockAmount tảng, bắt đầu từ sáng ngày rockDays + 1
        public int rockDays = 3;
        public int rockAmount = 3;

        // Hồi sinh màu sắc
        public int colorGoal;         // đủ điểm này thì cả vùng có màu
        public float colorStartRadius;
        public float colorEndRadius;
    }
}
