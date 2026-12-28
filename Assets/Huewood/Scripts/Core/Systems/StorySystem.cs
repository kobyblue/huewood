namespace Huewood.Core
{
    public static class StoryFlags
    {
        public const string IntroSeen = "intro_seen";
        public const string FirstForestEndingSeen = "first_forest_ending_seen";
    }

    // Ghi nhớ các mốc cốt truyện. Hội thoại và nhiệm vụ của chương 1 sẽ dựa vào đây.
    public class StorySystem
    {
        readonly StoryState state;

        public StorySystem(StoryState state) { this.state = state; }

        public bool Has(string flag) { return state.flags.Contains(flag); }
        public void Set(string flag) { if (!Has(flag)) state.flags.Add(flag); }
    }
}
