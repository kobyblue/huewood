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
        readonly EventBus events;

        public EnergySystem(PlayerState state, BalanceDef balance, InventorySystem inventory, ClockSystem clock, EventBus events)
        {
            this.state = state;
            this.balance = balance;
            this.inventory = inventory;
            this.clock = clock;
            this.events = events;
            events.Subscribe<DayStarted>(_ => { state.energy = balance.maxEnergy; state.warnedExhausted = false; });
        }

        public int Current { get { return state.energy; } }
        public int Max { get { return balance.maxEnergy; } }

        // Việc nhẹ: thiếu năng lượng thì không làm được, nhưng không ngất
        public bool SpendLight(int cost)
        {
            if (state.energy < cost) return events.Fail("Bạn hết năng lượng rồi. Về gốc Cây Mẹ ngủ một giấc nhé.");
            state.energy -= cost;
            return true;
        }

        // Việc nặng: được làm tới khi cạn. Cạn rồi thì nhắc một lần, cố thêm sẽ ngất.
        public bool SpendHeavy(int cost)
        {
            if (state.energy > 0)
            {
                state.energy = Math.Max(0, state.energy - cost);
                return true;
            }
            if (!state.warnedExhausted)
            {
                state.warnedExhausted = true;
                return events.Fail("Bạn kiệt sức rồi. Cố thêm nữa sẽ ngất đấy.");
            }
            int lost = inventory.Money * balance.faintMoneyPercent / 100;
            inventory.AddMoney(-lost);
            clock.StartNextDay("Bạn ngất đi. Mèo kéo bạn về gốc cây" + (lost > 0 ? ", dọc đường rơi mất " + lost + " xu." : "."));
            return false;
        }
    }
}
