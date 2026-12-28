using System;
using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Nơi duy nhất cấp hình cho game. File dữ liệu có gắn hình thật thì dùng hình đó, không thì vẽ hình tạm.
    public class ArtLibrary
    {
        public readonly ArtPair[] Grass, Flowers, Cat;
        public readonly ArtPair[,] Player = new ArtPair[3, 3];   // [hướng, bước chân]
        public readonly ArtPair SoilDry, SoilWet, MotherTree;
        public readonly Sprite Shadow, BigShadow, White, Frame;

        readonly Dictionary<string, ArtPair> items = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair> tools = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair[]> crops = new Dictionary<string, ArtPair[]>();
        readonly Dictionary<string, ArtPair[]> nodes = new Dictionary<string, ArtPair[]>();

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Foot = new Vector2(0.5f, 0f);

        public ArtLibrary(ContentCatalog content)
        {
            Grass = Many(4, i => PixelArt.Grass(i), Center);
            Flowers = Many(4, i => PixelArt.Flower(i), Center);
            Cat = Many(2, i => PixelArt.Cat(i), Foot);
            for (int d = 0; d < 3; d++)
            for (int f = 0; f < 3; f++)
                Player[d, f] = ArtPair.FromImg(PixelArt.Player(d, f), Foot);
            SoilDry = ArtPair.FromImg(PixelArt.Soil(false), Center);
            SoilWet = ArtPair.FromImg(PixelArt.Soil(true), Center);
            MotherTree = ArtPair.FromImg(PixelArt.MotherTree(), Foot);
            Shadow = ArtPair.ToSprite(PixelArt.Shadow(14, 5), Center);
            BigShadow = ArtPair.ToSprite(PixelArt.Shadow(84, 22), Center);

            var white = new Img(1, 1);
            white[0, 0] = 0xFFFFFFFF;
            White = ArtPair.ToSprite(white, Center, 1f);

            var frame = new Img(16, 16);
            for (int i = 0; i < 16; i++)
                if (i < 5 || i > 10)
                    frame[i, 0] = frame[i, 15] = frame[0, i] = frame[15, i] = 0xFFFFFFFF;
            Frame = ArtPair.ToSprite(frame, Center);

            foreach (var a in content.Items)
                items[a.def.id] = a.icon != null ? ArtPair.FromSprite(a.icon) : ArtPair.FromImg(PlaceholderItem(a.def, content), Center);
            foreach (var a in content.Tools)
                tools[a.def.id] = a.icon != null ? ArtPair.FromSprite(a.icon) : ArtPair.FromImg(PixelArt.ToolIcon((int)a.def.kind), Center);
            foreach (var a in content.Crops)
                crops[a.def.id] = HasSprites(a.stages, 4) ? a.stages.Select(ArtPair.FromSprite).ToArray()
                    : Many(4, stage => PixelArt.Crop(PlaceholderCrop(a.def.id), stage), Foot);
            foreach (var a in content.Nodes)
                nodes[a.def.id] = HasSprites(a.variants, 1) ? a.variants.Select(ArtPair.FromSprite).ToArray()
                    : a.def.tool == ToolKind.Axe ? Many(3, i => PixelArt.Tree(i, a.def.requiredLevel > 1), Foot)
                    : Many(1, i => PixelArt.Rock(), Foot);
        }

        public ArtPair Item(string id) { return items[id]; }
        public ArtPair[] Crop(string id) { return crops[id]; }
        public ArtPair Slot(ToolbarSlot slot) { return slot.Tool != null ? tools[slot.Tool.id] : items[slot.Crop.seedItemId]; }

        // variant: số bất kỳ, dùng để chọn một trong các kiểu hình
        public ArtPair Node(string id, int variant)
        {
            var list = nodes[id];
            return list[variant % list.Length];
        }

        static bool HasSprites(Sprite[] sprites, int needed)
        {
            return sprites != null && sprites.Length >= needed && sprites.All(s => s != null);
        }

        static ArtPair[] Many(int count, Func<int, Img> draw, Vector2 pivot)
        {
            var list = new ArtPair[count];
            for (int i = 0; i < count; i++) list[i] = ArtPair.FromImg(draw(i), pivot);
            return list;
        }

        // ---------- Hình tạm ----------

        static Img PlaceholderItem(ItemDef item, ContentCatalog content)
        {
            foreach (var c in content.Crops)
            {
                if (c.def.seedItemId == item.id) return PixelArt.SeedBag(PlaceholderCrop(c.def.id));
                if (c.def.produceItemId == item.id) return PixelArt.Produce(PlaceholderCrop(c.def.id));
            }
            return item.id == "wood" ? PixelArt.WoodIcon() : PixelArt.Rock();
        }

        // Hình tạm mới có 3 loại cây, nên cây mới sẽ mượn tạm một trong ba hình này
        static int PlaceholderCrop(string id)
        {
            if (id == "spring_onion") return 0;
            if (id == "carrot") return 1;
            if (id == "potato") return 2;
            return id.Sum(ch => ch) % 3;
        }
    }
}
