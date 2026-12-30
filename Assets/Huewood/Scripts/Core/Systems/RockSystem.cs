using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Đá mọc lại, để người chơi không bao giờ hết đá.
    // Chỉ mọc ở ô trống, không đè lên ruộng, công trình hay lối vào nhà.
    public class RockSystem
    {
        readonly WorldSystem world;
        readonly StorySystem story;
        readonly Random rng;

        public RockSystem(WorldSystem world, StorySystem story, EventBus events, Random rng)
        {
            this.world = world;
            this.story = story;
            this.rng = rng;
            events.Subscribe<DayStarted>(e =>
            {
                int every = world.Region.rockDays;
                if (every > 0 && e.Day > every && (e.Day - 1) % every == 0) Grow(world.Region.rockAmount);
            });
        }

        void Grow(int amount)
        {
            var free = new List<int>();
            int w = world.Region.width;
            for (int i = 0; i < world.RegionState.tiles.Length; i++)
            {
                int x = i % w, y = i / w;
                if (world.IsFree(x, y) && !world.Tile(x, y).tilled && !world.IsWakeSpot(x, y) && !world.IsDoorstep(x, y)) free.Add(i);
            }
            for (int n = 0; n < amount && free.Count > 0; n++)
            {
                int pick = rng.Next(free.Count), i = free[pick];
                free.RemoveAt(pick);
                world.RegionState.tiles[i].node = world.Region.rockNodeId;
                world.RegionState.tiles[i].hits = 0;
                story.Set(StoryFlags.RocksRegrown);
            }
        }
    }
}
