using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Toàn bộ dữ liệu được lưu, mỗi hệ thống một phần.
    // JsonUtility không lưu được Dictionary, và đọc chuỗi null thành "": luôn kiểm tra bằng string.IsNullOrEmpty.
    [Serializable]
    public class GameState
    {
        // Thêm trường mới thì không cần tăng. Đổi tên hoặc đổi ý nghĩa trường cũ thì tăng, rồi viết bước nâng cấp trong SaveUpgrader.
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public ClockState clock = new ClockState();
        public PlayerState player = new PlayerState();
        public InventoryState inventory = new InventoryState();
        public ShopState shop = new ShopState();
        public WorldState world = new WorldState();
        public StoryState story = new StoryState();
    }

    [Serializable]
    public class ClockState
    {
        public int day = 1;
        public float minutes;   // số phút tính từ 0 giờ
    }

    [Serializable]
    public class PlayerState
    {
        public float x, y;
        public int energy;
        public bool warnedExhausted;
    }

    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class InventoryState
    {
        public int money;
        public List<ItemStack> items = new List<ItemStack>();
    }

    [Serializable]
    public class ShopState
    {
        public List<ItemStack> soldToday = new List<ItemStack>();
    }

    [Serializable]
    public class TileState
    {
        public string node;   // id tài nguyên hoặc Landmarks; rỗng = trống
        public int hits;      // số nhát đã chặt, đập
        public bool tilled;
        public bool watered;
        public string crop;   // id nông sản; rỗng = chưa trồng
        public int growth;    // số ngày đã lớn
    }

    [Serializable]
    public class RegionState
    {
        public string id;
        public int colorPoints;
        public int harvested;
        public TileState[] tiles;
    }

    [Serializable]
    public class WorldState
    {
        public string currentRegionId;
        public List<RegionState> regions = new List<RegionState>();
    }

    [Serializable]
    public class StoryState
    {
        // Các mốc đã qua, ví dụ StoryFlags.IntroSeen
        public List<string> flags = new List<string>();
    }
}
