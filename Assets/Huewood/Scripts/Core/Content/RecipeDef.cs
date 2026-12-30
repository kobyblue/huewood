using System;

namespace Huewood.Core
{
    // Một công thức chế tạo. Cho ra vật phẩm (outputItemId) hoặc nông cụ (outputToolId).
    [Serializable]
    public class RecipeDef
    {
        public string id;
        public int order;
        public string outputItemId;
        public int outputAmount = 1;
        public string outputToolId;
        public string description;
        public bool needsBench;       // phải đứng cạnh bàn chế tạo
        public bool needsStove;       // nấu ở bếp lửa
        public int money;
        public ItemStack[] ingredients = new ItemStack[0];

        // Mở khi nhặt vật phẩm này lần đầu, hoặc khi cốt truyện đạt mốc này
        public string unlockItemId;
        public string unlockFlag;
    }
}
