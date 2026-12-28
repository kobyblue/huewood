using System;

namespace Huewood.Core
{
    // Những ô có vật cố định, không khai thác được
    public static class Landmarks
    {
        public const string MotherTree = "mother_tree";
        public const string Cat = "cat";
        public static bool Is(string node) { return node == MotherTree || node == Cat; }
    }

    public static class RegionGenerator
    {
        public static RegionState Create(RegionDef def, int seed)
        {
            var rng = new Random(seed);
            var region = new RegionState { id = def.id, tiles = new TileState[def.width * def.height] };
            for (int y = 0; y < def.height; y++)
            for (int x = 0; x < def.width; x++)
                region.tiles[y * def.width + x] = new TileState { node = PickNode(def, x, y, rng), crop = "" };

            for (int x = def.treeX - 1; x <= def.treeX + 1; x++)
            for (int y = def.treeY; y <= def.treeY + 1; y++)
                region.tiles[y * def.width + x].node = Landmarks.MotherTree;
            region.tiles[def.catY * def.width + def.catX].node = Landmarks.Cat;
            return region;
        }

        static string PickNode(RegionDef def, int x, int y, Random rng)
        {
            int edge = Math.Min(Math.Min(x, def.width - 1 - x), Math.Min(y, def.height - 1 - y));
            if (edge < def.borderSize) return def.borderNodeId;

            // Khoảng trống hơi lệch xuống dưới gốc cây, nơi người chơi bắt đầu
            double dx = x - def.treeX, dy = (y - (def.treeY - 2)) * 1.25;
            double outside = Math.Sqrt(dx * dx + dy * dy) - def.clearRadius;
            if (outside <= 0) return "";

            double tree = Math.Min(def.treeChanceMax, def.treeChance + outside * def.treeChancePerTile);
            double roll = rng.NextDouble();
            return roll < tree ? def.treeNodeId : roll < tree + def.rockChance ? def.rockNodeId : "";
        }
    }
}
