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
        public List<VillagerState> villagers = new List<VillagerState>();
        public AnimalState animals = new AnimalState();
        public string difficulty = GameDatabase.DefaultDifficulty;
    }

    [Serializable]
    public class ClockState
    {
        public int day = 1;
        public float minutes;   // số phút tính từ 0 giờ
        public WeatherKind weather;
    }

    [Serializable]
    public class PlayerState
    {
        public float x, y;
        public int energy;
        public bool warnedExhausted;
        public int energyRemainder;   // phần lẻ của năng lượng đã tiêu, tính bằng phần trăm
        public List<string> tools = new List<string>();          // nông cụ đã làm thêm, ngoài bộ ban đầu
        public List<ItemStack> toolUses = new List<ItemStack>(); // số lần đã dùng, tính độ mòn ở mức khó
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
        public List<string> recipes = new List<string>();   // công thức đã mở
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
        public List<BuildingState> buildings = new List<BuildingState>();
        public List<PropState> props = new List<PropState>();
        public int lastBuildingId;
    }

    // Công trình đã đặt. (x, y) là ô góc dưới bên trái.
    [Serializable]
    public class BuildingState
    {
        public int uid;               // bắt đầu từ 1
        public string id;
        public int x, y;
        public int hp;
        public int nightsLeft;        // còn mấy đêm thì xây xong
        public List<ItemStack> items = new List<ItemStack>();   // đồ trong rương
    }

    // Vật của cốt truyện nằm trên bản đồ, ví dụ dấu chân. Xem PropKinds.
    [Serializable]
    public class PropState
    {
        public string kind;
        public int number;            // 1, 2, 3... khi có nhiều cái cùng loại
        public int x, y;
        public bool seen;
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
        public List<ItemStack> counters = new List<ItemStack>();  // xem StoryCounters
        public int busyDay;           // ngày gần nhất người chơi có làm việc
    }

    [Serializable]
    public class VillagerState
    {
        public string id;
        public int homeId;            // uid căn nhà, 0 = chưa có nhà
        public int homeDay;           // ngày dọn vào
        public int skillUses;         // số lần đã dùng kỹ năng chủ động hôm nay
        public bool hunting;          // đang đi săn, sáng mai mang đồ về
    }

    [Serializable]
    public class AnimalState
    {
        public int nextRaidDay;       // thú phá ruộng trong đêm của ngày này, 0 = chưa hẹn
        public List<string> raiders = new List<string>();
        public List<ItemStack> huntedToday = new List<ItemStack>();
    }
}
