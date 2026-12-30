namespace Huewood.Core
{
    public enum Sound { Hoe, Water, Chop, Plant, Harvest, Coin, Error, Sleep, Build, Talk, Stamp, Arrow, Quest, Eat, Cook, Pick, Gift, Ticket, Epic, Stone }

    // Sang ngày mới. Hệ thống nào có việc làm qua đêm thì nghe tin này.
    public struct DayStarted { public int Day; public string Message; }

    public struct TileChanged { public int X, Y; }

    public struct CropHarvested { public CropDef Crop; public int Amount; }

    public struct ItemAdded { public ItemDef Item; public int Amount; }

    // Túi đồ vừa đổi, dù thêm hay bớt
    public struct InventoryChanged { }

    // Cốt truyện vừa qua một mốc mới
    public struct FlagSet { public string Flag; }

    public struct CounterChanged { public string Key; public int Amount; }

    // Công trình vừa đặt, dời, cất, hỏng hoặc xây xong
    public struct BuildingsChanged { }

    public struct PropsChanged { }

    public struct Fainted { }

    // Dân làng đổi việc, lên cấp, đổi trang phục, vừa ăn...
    public struct VillageChanged { }

    public struct DifficultyChanged { public DifficultyDef Difficulty; }

    // Vùng vừa có lại toàn bộ màu
    public struct RegionRestored { public RegionDef Region; }

    // Dòng chữ ngắn hiện trên màn hình
    public struct MessageShown { public string Text; }

    public struct SoundPlayed { public Sound Sound; }

    public static class EventBusExtensions
    {
        public static void Say(this EventBus bus, string text) { bus.Publish(new MessageShown { Text = text }); }
        public static void Play(this EventBus bus, Sound sound) { bus.Publish(new SoundPlayed { Sound = sound }); }

        // Báo lỗi cho người chơi rồi trả về false, để viết gọn: return events.Fail("...")
        public static bool Fail(this EventBus bus, string text)
        {
            bus.Say(text);
            bus.Play(Sound.Error);
            return false;
        }
    }
}
