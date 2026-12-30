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
        // Những hình đổi theo mùa
        class SeasonArt
        {
            public ArtPair[] Grass, Details;
            public ArtPair MotherTree;
            public readonly Dictionary<string, ArtPair[]> Nodes = new Dictionary<string, ArtPair[]>();
        }

        public readonly ArtPair[] Cat;
        public readonly ArtPair[,] Player;   // [hướng, bước chân]
        public readonly ArtPair SoilDry, SoilWet;
        public readonly ArtPair BootTrack, BeastTrack, FinnTrap, HazelCamp, ClosedBell, Arrow, Child, Colleague, Faceless;
        public readonly Sprite Shadow, BigShadow, White, Frame;

        readonly Dictionary<string, ArtPair> items = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair> tools = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair[]> crops = new Dictionary<string, ArtPair[]>();
        readonly SeasonArt[] seasons = new SeasonArt[Seasons.Count];   // vẽ khi tới mùa đó
        readonly ContentCatalog content;

        readonly Dictionary<string, ArtPair[]> buildings = new Dictionary<string, ArtPair[]>();   // [nguyên vẹn, bị hỏng]
        readonly Dictionary<string, ArtPair> grayCorners = new Dictionary<string, ArtPair>();
        readonly Dictionary<int, ArtPair> scaffolds = new Dictionary<int, ArtPair>();
        readonly Dictionary<string, ArtPair[,]> villagers = new Dictionary<string, ArtPair[,]>();   // id, hoặc id trang phục
        readonly Sprite[] hallInside = new Sprite[2];   // [đủ màu, còn góc xám]
        Sprite longTable;
        readonly Dictionary<string, ArtPair> animals = new Dictionary<string, ArtPair>();
        readonly Dictionary<string, ArtPair> portraits = new Dictionary<string, ArtPair>();

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Foot = new Vector2(0.5f, 0f);

        public ArtLibrary(ContentCatalog content)
        {
            this.content = content;
            Cat = Many(2, i => PixelArt.Cat(i), Foot);
            Player = Poses((d, f) => PixelArt.Player(d, f));
            SoilDry = ArtPair.FromImg(PixelArt.Soil(false), Center);
            SoilWet = ArtPair.FromImg(PixelArt.Soil(true), Center);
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
                    : Many(4, stage => PixelArt.Crop(a.def.id, stage), Foot);
            foreach (var a in content.Buildings)
                buildings[a.def.id] = a.sprite != null ? new[] { ArtPair.FromSprite(a.sprite), ArtPair.FromSprite(a.sprite) }
                    : Many(2, i => PixelArt.Building(a.def.id, i == 1), Foot);
            foreach (var a in content.Animals)
                animals[a.def.id] = a.sprite != null ? ArtPair.FromSprite(a.sprite) : ArtPair.FromImg(PixelArt.Animal(a.def.id), Foot);

            ClosedBell = ArtPair.FromImg(PixelArt.ThingIcon("night_bell_closed"), Center);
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
                    Accent = PixelArt.Hex(a.def.accentColor), Hat = Hat(a.def.hatColor), PointedHat = a.def.pointedHat, PointedEars = a.def.pointedEars, WolfEars = a.def.wolfEars,
                };
                villagers[a.def.id] = a.sprite != null ? Poses(ArtPair.FromSprite(a.sprite)) : Person(look);
                portraits[a.def.name] = villagers[a.def.id][0, 0];
                if (a.def.id == "finn") FinnTrap = ArtPair.FromImg(PixelArt.Trapped(look), Foot);
                if (a.def.id == "hazel") HazelCamp = ArtPair.FromImg(PixelArt.Camp(PixelArt.Person(0, 0, look)), Foot);
                if (a.def.id == "rosie") portraits["Lữ khách"] = villagers[a.def.id][0, 0];
                foreach (var c in content.Database.Costumes)
                {
                    if (c.villagerId != a.def.id) continue;
                    var dressed = look;
                    dressed.Cloth = PixelArt.Hex(c.clothColor);
                    dressed.Accent = PixelArt.Hex(c.accentColor);
                    dressed.Hat = Hat(c.hatColor);
                    villagers[c.id] = Person(dressed);
                }
            }
        }

        static uint Hat(string color) { return string.IsNullOrEmpty(color) ? 0 : PixelArt.Hex(color); }

        // ---------- Mùa ----------

        public Season Season { get; set; }

        SeasonArt Now { get { return seasons[(int)Season] ?? (seasons[(int)Season] = Draw(Season)); } }

        public ArtPair[] Grass { get { return Now.Grass; } }
        public ArtPair[] GroundDetails { get { return Now.Details; } }   // hoa, lá rụng hoặc tuyết
        public ArtPair MotherTree { get { return Now.MotherTree; } }

        SeasonArt Draw(Season season)
        {
            var art = new SeasonArt
            {
                Grass = Many(4, i => PixelArt.InSeason(PixelArt.Grass(i), season, false), Center),
                Details = Many(4, i => PixelArt.GroundDetail(i, season), Center),
                MotherTree = ArtPair.FromImg(PixelArt.InSeason(PixelArt.MotherTree(), season, true), Foot),
            };
            foreach (var a in content.Nodes)
                art.Nodes[a.def.id] = HasSprites(a.variants, 1) ? a.variants.Select(ArtPair.FromSprite).ToArray()
                    : a.def.tool == ToolKind.Axe ? Many(3, i => PixelArt.InSeason(PixelArt.Tree(i, a.def.requiredLevel > 1), season, true), Foot)
                    : Many(1, i => PixelArt.Rock(), Foot);
            return art;
        }

        // ---------- Lấy hình ----------

        public ArtPair Item(string id) { return items[id]; }
        public ArtPair[] Crop(string id) { return crops[id]; }
        public ArtPair Slot(ToolbarSlot slot) { return slot.Tool != null ? tools[slot.Tool.id] : slot.Crop != null ? items[slot.Crop.seedItemId] : items[slot.Item.id]; }
        public ArtPair Tool(string id) { return tools[id]; }
        public ArtPair Building(string id, bool damaged = false) { return buildings[id][damaged ? 1 : 0]; }

        // Khung đang dựng, theo bề rộng tính bằng ô
        public ArtPair Scaffold(int width)
        {
            ArtPair art;
            if (!scaffolds.TryGetValue(width, out art)) scaffolds[width] = art = ArtPair.FromImg(PixelArt.Scaffold(width), Foot);
            return art;
        }

        // Nhà và sảnh còn một góc xám. Công trình đã có hình thật thì giữ nguyên hình đó.
        public ArtPair GrayCorner(string id)
        {
            ArtPair art;
            if (grayCorners.TryGetValue(id, out art)) return art;
            bool real = content.Buildings.First(b => b.def.id == id).sprite != null;
            return grayCorners[id] = real ? Building(id) : ArtPair.FromImg(PixelArt.GrayCorner(PixelArt.Building(id, false), id == "hall"), Foot);
        }

        public Sprite HallInside(bool grayCorner)
        {
            int i = grayCorner ? 1 : 0;
            return hallInside[i] ?? (hallInside[i] = ArtPair.ToSprite(PixelArt.HallInside(grayCorner), Center));
        }

        public Sprite LongTable { get { return longTable ?? (longTable = ArtPair.ToSprite(PixelArt.LongTable(), Center)); } }

        // costumeId: null = quần áo thường ngày
        public ArtPair[,] Villager(string id, string costumeId = null) { return villagers[costumeId != null && villagers.ContainsKey(costumeId) ? costumeId : id]; }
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
            var list = Now.Nodes[id];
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
                if (c.def.seedItemId == item.id) return PixelArt.SeedBag(c.def.id);
                if (c.def.produceItemId == item.id) return PixelArt.Produce(c.def.id);
            }
            if (content.Buildings.Any(b => b.def.id == item.id)) return PixelArt.Shrink(PixelArt.Building(item.id, false), 16);
            var icon = PixelArt.ThingIcon(item.id);
            if (icon != null) return icon;
            return item.id == "wood" ? PixelArt.WoodIcon() : PixelArt.Rock();
        }
    }
}
