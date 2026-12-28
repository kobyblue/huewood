namespace Huewood.Core
{
    public enum Sound { Hoe, Water, Chop, Plant, Harvest, Coin, Error, Sleep }

    // Sang ngày mới. Hệ thống nào có việc làm qua đêm thì nghe tin này.
    public struct DayStarted { public int Day; public string Message; }

    public struct TileChanged { public int X, Y; }

    public struct CropHarvested { public CropDef Crop; public int Amount; }

    public struct ItemAdded { public ItemDef Item; public int Amount; }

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
