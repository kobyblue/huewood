using System;

namespace Huewood.Core
{
    // Thu hoạch trả lại màu cho vùng đang đứng, màu lan ra từ Cây Mẹ
    public class ColorSystem
    {
        readonly WorldSystem world;

        public ColorSystem(WorldSystem world, EventBus events)
        {
            this.world = world;
            events.Subscribe<CropHarvested>(e =>
            {
                bool before = Progress >= 1f;
                world.RegionState.harvested++;
                world.RegionState.colorPoints += e.Crop.colorPoints;
                if (!before && Progress >= 1f) events.Publish(new RegionRestored { Region = world.Region });
            });
        }

        public int Harvested { get { return world.RegionState.harvested; } }

        // 0..1
        public float Progress { get { return Math.Min(1f, world.RegionState.colorPoints / (float)world.Region.colorGoal); } }

        public float Radius
        {
            get
            {
                // Căn bậc hai để những vụ đầu tiên đã thấy màu lan rõ
                var r = world.Region;
                return r.colorStartRadius + (r.colorEndRadius - r.colorStartRadius) * (float)Math.Sqrt(Progress);
            }
        }

        // Mức màu 0..1 tại một điểm, khi vùng màu có bán kính radius
        public float LevelAt(float x, float y, float radius)
        {
            float dx = x - (world.Region.treeX + 0.5f), dy = y - (world.Region.treeY + 0.5f);
            float level = (radius - (float)Math.Sqrt(dx * dx + dy * dy)) / 1.5f + 0.5f;
            return level < 0f ? 0f : level > 1f ? 1f : level;
        }
    }
}
