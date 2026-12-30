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

        // Chương 2
        public const string ChapterTwoStart = "chapter2_start";      // sáng hôm sau khi hết chương 1
        public const string ChapterTwoDone = "chapter2_done";
        public const string VillageOpen = "done_c2_2";               // giao việc và phần ăn bắt đầu
        public const string HungryTraveler = "hungry_traveler";
        public const string FinnSick = "finn_sick";
        public const string FeverRecipe = "fever_recipe";
        public const string FinnCured = "finn_cured";
        public const string SecondSeason = "second_season";
        public const string SecondYear = "second_year";
        public const string FirstOrder = "first_order";
        public const string VillageHungry = "village_hungry";
        public const string HallOpen = "built_hall";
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
        public const string TravelerDish = "traveler_dish";
        public const string OrderDone = "order_done";
        public const string TicketUsed = "ticket_used";
        public const string GiftLiked = "gift_liked";
        public const string WorkDone = "work_done";
        public const string VisitHall = "visit_hall";
        public const string Eat = "eat";
        public const string Caro = "caro";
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
