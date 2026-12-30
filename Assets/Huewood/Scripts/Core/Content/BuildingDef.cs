using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum BuildingKind { Decor, Bench, Chest, Fence, Gate, House }

    // Thứ đặt được lên bản đồ. id trùng với id của vật phẩm tương ứng trong túi.
    [Serializable]
    public class BuildingDef
    {
        public string id;
        public BuildingKind kind;
        public int width = 1;
        public int height = 1;
        public int nights;            // số đêm để xây xong, 0 = xong ngay
        public int durability;        // độ bền trước thú rừng, 0 = thú không phá
        public string repairItemId;
        public int repairAmount;
    }
}
