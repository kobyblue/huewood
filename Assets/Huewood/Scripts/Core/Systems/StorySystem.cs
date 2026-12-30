using System;

namespace Huewood.Core
{
    // Các mốc luật chơi cần biết. Mốc khác được đặt trong file hội thoại hoặc theo mẫu:
    // open_<nhiệm vụ>, done_<nhiệm vụ>, got_<vật phẩm>, made_<công thức>, built_<công trình>, <dân làng>_home, seen_<cảnh>.
    public static class StoryFlags
    {
        public const string IntroSeen = "intro_seen";
        public const string SavedChild = "saved_child";
        public const string StoodStill = "stood_still";
        public const string BootTracks = "boot_tracks";
        public const string FinnRescued = "finn_rescued";
        public const string BeastTracksSeen = "beast_tracks_seen";
        public const string CropsEaten = "crops_eaten";
        public const string HasFainted = "fainted";
        public const string IdleDay = "idle_day";
        public const string RocksRegrown = "rocks_regrown";
        public const string FirstNight = "first_night";
        public const string ChapterOneDone = "chapter1_done";
    }

    // Đếm số lần đã làm một việc từ đầu game. Nhiệm vụ dựa vào đây.
    public static class StoryCounters
    {
        public const string Plant = "plant";
        public const string Water = "water";
        public const string Harvest = "harvest";
        public const string Gather = "gather_";   // + id vật phẩm nhặt được
        public const string Clear = "clear_";     // + id tài nguyên đã phá
        public const string Craft = "craft_";     // + id công thức
        public const string Talk = "talk_";       // + tên người
        public const string Inspect = "inspect_"; // + loại vật cốt truyện
        public const string HuntSmall = "hunt_small";
        public const string HuntBig = "hunt_big";
    }

    // Ghi nhớ các mốc cốt truyện và số lần đã làm từng việc
    public class StorySystem
    {
        readonly StoryState state;
        readonly EventBus events;

        public StorySystem(StoryState state, EventBus events)
        {
            this.state = state;
            this.events = events;
        }

        public bool Has(string flag) { return state.flags.Contains(flag); }

        public void Set(string flag)
        {
            if (Has(flag)) return;
            state.flags.Add(flag);
            events.Publish(new FlagSet { Flag = flag });
        }

        public int Count(string key) { return InventorySystem.CountIn(state.counters, key); }

        public void Add(string key, int amount)
        {
            if (amount <= 0) return;
            InventorySystem.AddTo(state.counters, key, amount);
            events.Publish(new CounterChanged { Key = key, Amount = amount });
        }
    }
}
