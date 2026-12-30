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
        public readonly ArtPair[,] Player;   // [hướng, bước chân]
        public readonly ArtPair SoilDry, SoilWet, MotherTree;
        public readonly ArtPair Scaffold, BootTrack, BeastTrack, FinnTrap, Arrow, Child, Colleague, Faceless;
        public readonly Sprite Shadow, BigShadow, White, Frame;

        readonly Dictionary<string, ArtPair> items = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair> tools = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair[]> crops = new Dictionary<string, ArtPair[]>();
        readonly Dictionary<string, ArtPair[]> nodes = new Dictionary<string, ArtPair[]>();

        readonly Dictionary<string, ArtPair[]> buildings = new Dictionary<string, ArtPair[]>();   // [nguyên vẹn, bị hỏng]
        readonly Dictionary<string, ArtPair[,]> villagers = new Dictionary<string, ArtPair[,]>();
        readonly Dictionary<string, ArtPair> animals = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair> portraits = new Dictionary<string, ArtPair>();

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Foot = new Vector2(0.5f, 0f);

        public ArtLibrary(ContentCatalog content)
        {
            Grass = Many(4, i => PixelArt.Grass(i), Center);
            Flowers = Many(4, i => PixelArt.Flower(i), Center);
            Cat = Many(2, i => PixelArt.Cat(i), Foot);
            Player = Poses((d, f) => PixelArt.Player(d, f));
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
                tools[a.def.id] = a.icon != null ? ArtPair.FromSprite(a.icon) : ArtPair.FromImg(PixelArt.ToolIcon((int)a.def.kind, a.def.level), Center);
            foreach (var a in content.Crops)
                crops[a.def.id] = HasSprites(a.stages, 4) ? a.stages.Select(ArtPair.FromSprite).ToArray()
                    : Many(4, stage => PixelArt.Crop(PlaceholderCrop(a.def.id), stage), Foot);
            foreach (var a in content.Nodes)
                nodes[a.def.id] = HasSprites(a.variants, 1) ? a.variants.Select(ArtPair.FromSprite).ToArray()
                    : a.def.tool == ToolKind.Axe ? Many(3, i => PixelArt.Tree(i, a.def.requiredLevel > 1), Foot)
                    : Many(1, i => PixelArt.Rock(), Foot);
            foreach (var a in content.Buildings)
                buildings[a.def.id] = a.sprite != null ? new[] { ArtPair.FromSprite(a.sprite), ArtPair.FromSprite(a.sprite) }
                    : Many(2, i => PixelArt.Building(a.def.id, i == 1), Foot);
            foreach (var a in content.Animals)
                animals[a.def.id] = a.sprite != null ? ArtPair.FromSprite(a.sprite) : ArtPair.FromImg(PixelArt.Animal(a.def.id), Foot);

            Scaffold = ArtPair.FromImg(PixelArt.Scaffold(), Foot);
            BootTrack = ArtPair.FromImg(PixelArt.Track(true), Center);
            BeastTrack = ArtPair.FromImg(PixelArt.Track(false), Center);
            Arrow = ArtPair.FromImg(PixelArt.ArrowShot(), Center);
            Child = Person(new Look { Hair = 0xFF3A2E2A, Skin = 0xFFF6CDA6, Cloth = 0xFFFBC45C, Accent = 0xFFD9534F })[0, 0];
            var office = new Look { Hair = 0xFF5A5F6B, Skin = 0xFFE2C3A6, Cloth = 0xFFB9BEC7, Accent = 0xFF5C6A92 };
            Colleague = Person(office)[0, 0];
            office.Faceless = true;
            Faceless = Person(office)[0, 0];

            portraits["Bạn"] = Player[0, 0];
            portraits["Mèo"] = Cat[0];
            portraits["Đứa trẻ"] = Child;
            portraits["Đồng nghiệp"] = Colleague;
            portraits["Đồng nghiệp không mặt"] = Faceless;
            foreach (var a in content.Villagers)
            {
                var look = new Look
                {
                    Hair = PixelArt.Hex(a.def.hairColor), Skin = PixelArt.Hex(a.def.skinColor), Cloth = PixelArt.Hex(a.def.clothColor),
                    Accent = PixelArt.Hex(a.def.accentColor), PointedEars = a.def.pointedEars, WolfEars = a.def.wolfEars,
                };
                villagers[a.def.id] = a.sprite != null ? Poses(ArtPair.FromSprite(a.sprite)) : Person(look);
                portraits[a.def.name] = villagers[a.def.id][0, 0];
                if (a.def.id == "finn") FinnTrap = ArtPair.FromImg(PixelArt.Trapped(look), Foot);
            }
        }

        public ArtPair Item(string id) { return items[id]; }
        public ArtPair[] Crop(string id) { return crops[id]; }
        public ArtPair Slot(ToolbarSlot slot) { return slot.Universal ? tools["hoe"] : slot.Tool != null ? tools[slot.Tool.id] : slot.Crop != null ? items[slot.Crop.seedItemId] : items[slot.Item.id]; }
        public ArtPair Tool(string id) { return tools[id]; }
        public ArtPair Building(string id, bool damaged = false) { return buildings[id][damaged ? 1 : 0]; }
        public ArtPair[,] Villager(string id) { return villagers[id]; }
        public ArtPair Animal(string id) { return animals[id]; }

        // Hình người đang nói. null = lời dẫn, không có hình.
        public ArtPair Portrait(string speaker)
        {
            ArtPair art;
            return portraits.TryGetValue(speaker, out art) ? art : null;
        }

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

        // [hướng, bước chân]
        static ArtPair[,] Poses(Func<int, int, Img> draw)
        {
            var list = new ArtPair[3, 3];
            for (int d = 0; d < 3; d++)
            for (int f = 0; f < 3; f++)
                list[d, f] = ArtPair.FromImg(draw(d, f), Foot);
            return list;
        }

        // Hình thật mới có một dáng thì dùng dáng đó cho mọi hướng
        static ArtPair[,] Poses(ArtPair one)
        {
            var list = new ArtPair[3, 3];
            for (int d = 0; d < 3; d++) for (int f = 0; f < 3; f++) list[d, f] = one;
            return list;
        }

        static ArtPair[,] Person(Look look) { return Poses((d, f) => PixelArt.Person(d, f, look)); }

        // ---------- Hình tạm ----------

        static Img PlaceholderItem(ItemDef item, ContentCatalog content)
        {
            foreach (var c in content.Crops)
            {
                if (c.def.seedItemId == item.id) return PixelArt.SeedBag(PlaceholderCrop(c.def.id));
                if (c.def.produceItemId == item.id) return PixelArt.Produce(PlaceholderCrop(c.def.id));
            }
            if (content.Buildings.Any(b => b.def.id == item.id)) return PixelArt.Shrink(PixelArt.Building(item.id, false), 16);
            var icon = PixelArt.ThingIcon(item.id);
            if (icon != null) return icon;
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
