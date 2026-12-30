using System;

namespace Huewood.Core
{
    // Năng lượng và ngất khi kiệt sức
    public class EnergySystem
    {
        readonly PlayerState state;
        readonly BalanceDef balance;
        readonly InventorySystem inventory;
        readonly ClockSystem clock;
        readonly DifficultySystem difficulty;
        readonly ToolSystem tools;
        readonly StorySystem story;
        readonly EventBus events;

        public EnergySystem(PlayerState state, BalanceDef balance, InventorySystem inventory, ClockSystem clock,
            DifficultySystem difficulty, ToolSystem tools, StorySystem story, EventBus events)
        {
            this.difficulty = difficulty;
            this.tools = tools;
            this.story = story;
            this.state = state;
            this.balance = balance;
            this.inventory = inventory;
            this.clock = clock;
            this.events = events;
            events.Subscribe<DayStarted>(_ => Refill());
        }

        // Chỉ để thử game: làm gì cũng không tốn năng lượng. Không lưu.
        public bool Free;

        int Percent { get { return Free ? 0 : difficulty.Current.energyPercent; } }

        public int Current { get { return state.energy; } }
        public int Max { get { return balance.maxEnergy; } }

        // Mức đầy mỗi sáng. Ai mang Phước lành thì được thêm một ít, có áo ấm thì mùa Đông thêm nữa.
        public int Full
        {
            get
            {
                int coat = clock.Season == Season.Winter ? inventory.BestWinterEnergy : 0;
                return balance.maxEnergy + (story.Has(StoryFlags.SavedChild) ? balance.blessingEnergy : 0) + coat;
            }
        }

        public void Refill()
        {
            state.energy = Full;
            state.energyRemainder = 0;
            state.warnedExhausted = false;
        }

        // Ăn uống, hoặc đồ trang trí có hiệu ứng
        internal void Restore(int amount, int limit)
        {
            state.energy = Math.Max(state.energy, Math.Min(limit, state.energy + amount));
            if (state.energy > 0) state.warnedExhausted = false;
        }

        // Dùng nông cụ: tính cả độ mòn ở mức khó
        public bool SpendLight(ToolDef tool)
        {
            if (!SpendLight(tools.EnergyCost(tool))) return false;
            tools.Wear(tool);
            return true;
        }

        public bool SpendHeavy(ToolDef tool)
        {
            if (!SpendHeavy(tools.EnergyCost(tool))) return false;
            tools.Wear(tool);
            return true;
        }

        // Việc nhẹ: thiếu năng lượng thì không làm được, nhưng không ngất
        public bool SpendLight(int cost)
        {
            if (Percent > 0 && state.energy < cost) return events.Fail("Bạn hết năng lượng rồi. Về gốc Cây Mẹ ngủ một giấc nhé.");
            Take(cost);
            return true;
        }

        // Việc nặng: được làm tới khi cạn. Cạn rồi thì nhắc một lần, cố thêm sẽ ngất.
        public bool SpendHeavy(int cost)
        {
            if (state.energy > 0 || Percent == 0)
            {
                Take(cost);
                return true;
            }
            if (!state.warnedExhausted)
            {
                state.warnedExhausted = true;
                return events.Fail("Bạn kiệt sức rồi. Cố thêm nữa sẽ ngất đấy.");
            }
            Faint();
            return false;
        }

        // Mức khó tốn gấp rưỡi, nên phần lẻ được cộng dồn sang lần sau
        void Take(int cost)
        {
            state.energyRemainder += cost * Percent;
            state.energy = Math.Max(0, state.energy - state.energyRemainder / 100);
            state.energyRemainder %= 100;
        }

        void Faint()
        {
            int lost = inventory.Money * difficulty.Current.faintMoneyPercent / 100;
            inventory.AddMoney(-lost);
            var item = difficulty.Current.faintLosesItem ? inventory.LoseOne() : null;
            string dropped = lost > 0 && item != null ? lost + " xu và 1 " + item.name.ToLower()
                : lost > 0 ? lost + " xu" : item != null ? "1 " + item.name.ToLower() : null;
            events.Publish(new Fainted());
            clock.StartNextDay("Bạn ngất đi. Mèo kéo bạn về gốc cây" + (dropped != null ? ", dọc đường rơi mất " + dropped + "." : "."));
        }
    }
}
