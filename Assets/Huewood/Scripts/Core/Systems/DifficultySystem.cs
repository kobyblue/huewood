namespace Huewood.Core
{
    // Độ khó đang chơi. Đổi lúc nào cũng được, luật áp dụng ngay.
    public class DifficultySystem
    {
        readonly GameState state;
        readonly GameDatabase db;
        readonly EventBus events;

        public DifficultyDef Current { get; private set; }

        public DifficultySystem(GameState state, GameDatabase db, EventBus events)
        {
            this.state = state;
            this.db = db;
            this.events = events;
            Current = db.Difficulty(state.difficulty);
        }

        public void Set(string id)
        {
            var next = db.Difficulty(id);
            if (next == Current) return;
            Current = next;
            state.difficulty = next.id;
            events.Publish(new DifficultyChanged { Difficulty = next });
        }
    }
}
