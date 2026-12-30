using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum BuildingKind { Decor, Bench, Chest, Fence, Gate, House, Stove, Foundation, Hall }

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
        public string replaces;       // phải dựng lên trên công trình này, ví dụ sảnh dựng trên móng

        // Đồ trang trí có hiệu ứng
        public int waterRadius;       // mỗi sáng tưới các ô quanh nó
        public int morningEnergy;     // mỗi sáng thêm năng lượng, nhiều món chỉ tính món cao nhất
    }
}
