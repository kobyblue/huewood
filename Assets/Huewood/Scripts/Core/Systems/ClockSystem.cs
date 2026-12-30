namespace Huewood.Core
{
    // Đồng hồ trong game. Là nơi duy nhất phát tin DayStarted.
    public class ClockSystem
    {
        readonly ClockState state;
        readonly BalanceDef balance;
        readonly EventBus events;

        public ClockSystem(ClockState state, BalanceDef balance, EventBus events)
        {
            this.state = state;
            this.balance = balance;
            this.events = events;
        }

        public int Day { get { return state.day; } }
        public float Minutes { get { return state.minutes; } }
        public float Hour { get { return state.minutes / 60f; } }

        // ---------- Mùa ----------

        public Season Season { get { return (Season)((state.day - 1) / balance.seasonDays % Seasons.Count); } }
        public int SeasonDay { get { return (state.day - 1) % balance.seasonDays + 1; } }
        public int Year { get { return (state.day - 1) / (balance.seasonDays * Seasons.Count) + 1; } }
        public int DaysLeftInSeason { get { return balance.seasonDays - SeasonDay; } }
        public bool IsWeekStart { get { return (SeasonDay - 1) % 7 == 0; } }

        public bool IsEvening { get { return Hour >= balance.eveningHour; } }

        // Chỉ để thử game: sang sáng ngày đầu tiên của một mùa, bỏ qua các ngày ở giữa
        internal void JumpTo(Season season)
        {
            int year = balance.seasonDays * Seasons.Count, first = (int)season * balance.seasonDays;
            int day = state.day;
            do day++; while ((day - 1) % year != first);
            state.day = day - 1;
            StartNextDay("Bảng God: sang mùa " + Seasons.Name(season) + ".");
        }

        // Chỉ để thử game: 0 = đứng yên, 1 = bình thường. Không lưu.
        public float Speed = 1f;

        // Chỉ đổi giờ trong ngày, không sang ngày mới
        public void SetHour(float hour)
        {
            state.minutes = System.Math.Max(balance.dayStartHour * 60f, System.Math.Min(balance.dayEndHour * 60f - 10f, hour * 60f));
        }

        public void Tick(float realSeconds)
        {
            float gameMinutes = (balance.dayEndHour - balance.dayStartHour) * 60f;
            state.minutes += realSeconds * Speed * gameMinutes / (balance.realMinutesPerDay * 60f);
            if (state.minutes >= balance.dayEndHour * 60f) StartNextDay("Bạn ngủ quên lúc nửa đêm. Không sao, sáng mai làm tiếp.");
        }

        public void Sleep() { StartNextDay("Một buổi sáng mới dưới gốc Cây Mẹ."); }

        public void StartNextDay(string message)
        {
            state.day++;
            state.minutes = balance.dayStartHour * 60f;
            events.Play(Sound.Sleep);
            events.Publish(new DayStarted { Day = state.day, Message = message });
        }
    }
}
