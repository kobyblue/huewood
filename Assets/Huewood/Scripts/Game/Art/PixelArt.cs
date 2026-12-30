using System;

namespace Huewood.Game
{
    // Ảnh nhỏ, gốc tọa độ ở góc trên bên trái. Màu dạng 0xAARRGGBB.
    public class Img
    {
        public readonly int W, H;
        public readonly uint[] Px;
        public Img(int w, int h) { W = w; H = h; Px = new uint[w * h]; }
        public uint this[int x, int y]
        {
            get { return x < 0 || y < 0 || x >= W || y >= H ? 0u : Px[y * W + x]; }
            set { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = value; }
        }

        // Bản xám của ảnh: thế giới khi chưa có màu
        public Img Gray()
        {
            var g = new Img(W, H);
            for (int i = 0; i < Px.Length; i++)
            {
                uint c = Px[i];
                double l = ((c >> 16) & 255) * 0.30 + ((c >> 8) & 255) * 0.59 + (c & 255) * 0.11;
                l = 38 + l * 0.68; // kéo gần nhau lại cho cảm giác u ám
                g.Px[i] = (c & 0xFF000000u) | PixelArt.Rgb(l * 0.96, l * 0.98, l * 1.05);
            }
            return g;
        }

        public Img FlipX()
        {
            var f = new Img(W, H);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) f[W - 1 - x, y] = this[x, y];
            return f;
        }
    }

    // Toàn bộ hình tạm được vẽ bằng code.
    // Khi có hình thật, thay từng hình trong ArtLibrary.cs.
    public static partial class PixelArt
    {
        const uint Outline = 0xFF3A2A35;

        public static uint Rgb(double r, double g, double b)
        {
            return ((uint)Clamp(r) << 16) | ((uint)Clamp(g) << 8) | (uint)Clamp(b);
        }
        static int Clamp(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }

        // ---------- Mặt đất ----------

        public static Img Grass(int variant)
        {
            var im = new Img(16, 16);
            var r = new Random(100 + variant);
            Fill(im, 0xFF7DB954);
            for (int i = 0; i < 7; i++) im[r.Next(16), r.Next(16)] = 0xFF74AF4D;
            int tufts = variant == 0 ? 0 : variant == 3 ? 3 : 1;
            for (int i = 0; i < tufts; i++)
            {
                int x = 2 + r.Next(11), y = 4 + r.Next(10);
                im[x, y] = 0xFF5E9A40; im[x, y - 1] = 0xFF5E9A40; im[x + 1, y] = 0xFF5E9A40;
                im[x + 2, y] = 0xFF5E9A40; im[x + 2, y - 1] = 0xFF9BD069; im[x + 1, y - 1] = 0xFF9BD069;
            }
            return im;
        }

        public static Img Flower(int variant)
        {
            uint[] petals = { 0xFFF5D75A, 0xFFF08FB0, 0xFFFFFFFF, 0xFF9AA5F2 };
            uint p = petals[variant % 4];
            var im = new Img(16, 16);
            var r = new Random(7 + variant * 31);
            for (int i = 0; i < 2; i++)
            {
                int x = 3 + r.Next(5) + i * 5, y = 4 + r.Next(8);
                im[x, y + 2] = 0xFF4E8A3A; im[x, y + 1] = 0xFF4E8A3A;
                im[x - 1, y] = p; im[x + 1, y] = p; im[x, y - 1] = p; im[x, y + 1] = p;
                im[x, y] = 0xFFE59A35;
            }
            return im;
        }

        public static Img Soil(bool wet)
        {
            uint b = wet ? 0xFF6E4A35 : 0xFFA9764A, d = wet ? 0xFF573828 : 0xFF8E5F3A, l = wet ? 0xFF7F5840 : 0xFFBD8A5B;
            var im = new Img(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool corner = (x == 0 || x == 15) && (y == 0 || y == 15);
                if (corner) continue;
                int m = y % 5;
                uint c = m == 0 ? l : m == 3 ? d : b;
                if (x == 0 || y == 0 || x == 15 || y == 15) c = d;
                im[x, y] = c;
            }
            var r = new Random(wet ? 5 : 6);
            for (int i = 0; i < 8; i++) im[2 + r.Next(12), 2 + r.Next(12)] = r.Next(2) == 0 ? l : d;
            return im;
        }

        // ---------- Cây cối ----------

        // Vẽ một khối gồm nhiều quả cầu, sáng từ trên bên trái
        static void Blobs(Img im, double[][] c, uint[] shades, int seed, double noise)
        {
            var r = new Random(seed);
            for (int y = 0; y < im.H; y++)
            for (int x = 0; x < im.W; x++)
            {
                double best = -1, light = 0;
                foreach (var b in c)
                {
                    double nx = (x + 0.5 - b[0]) / b[2], ny = (y + 0.5 - b[1]) / b[2];
                    double q = nx * nx + ny * ny;
                    if (q > 1) continue;
                    double nz = Math.Sqrt(1 - q);
                    double depth = nz * b[2] + b[1] * 0.35;
                    if (depth <= best) continue;
                    best = depth;
                    light = -nx * 0.42 - ny * 0.66 + nz * 0.45;
                }
                double n = (r.NextDouble() - 0.5) * noise;
                if (best < 0) continue;
                double v = (light + n + 0.55) / 1.45 * shades.Length;
                int k = Math.Max(0, Math.Min(shades.Length - 1, (int)v));
                im[x, y] = shades[k];
            }
        }

        static void AddOutline(Img im, uint col)
        {
            var src = (uint[])im.Px.Clone();
            for (int y = 0; y < im.H; y++)
            for (int x = 0; x < im.W; x++)
            {
                if (src[y * im.W + x] != 0) continue;
                bool near = (x > 0 && src[y * im.W + x - 1] != 0) || (x < im.W - 1 && src[y * im.W + x + 1] != 0)
                         || (y > 0 && src[(y - 1) * im.W + x] != 0) || (y < im.H - 1 && src[(y + 1) * im.W + x] != 0);
                if (near) im[x, y] = col;
            }
        }

        static readonly uint[] LeafGreen = { 0xFF2C5E3F, 0xFF3B7A47, 0xFF55984C, 0xFF7DB954, 0xFFA8D66A };
        static readonly uint[] LeafDeep = { 0xFF1F4A3D, 0xFF2A6048, 0xFF3B7A4C, 0xFF559653, 0xFF77B05C };

        public static Img Tree(int variant, bool deep)
        {
            var im = new Img(24, 34);
            for (int y = 20; y < 32; y++)
            for (int x = 10; x < 14; x++)
                im[x, y] = x == 10 ? 0xFF8F6240 : x == 13 ? 0xFF5A3B2E : 0xFF754D36;
            im[9, 31] = 0xFF754D36; im[14, 31] = 0xFF5A3B2E;
            var leaves = new Img(24, 34);
            double j = variant - 1;
            Blobs(leaves, new[]
            {
                new[] { 12.0, 9, 7.2 }, new[] { 7.2, 15 + j * 0.6, 5.8 }, new[] { 16.8, 15 - j * 0.6, 5.8 }, new[] { 12.0, 18, 6.2 }
            }, deep ? LeafDeep : LeafGreen, 40 + variant, 0.28);
            Paste(im, leaves, 0, 0);
            AddOutline(im, deep ? 0xFF16332F : 0xFF24423A);
            return im;
        }

        public static Img MotherTree()
        {
            var im = new Img(144, 150);
            // thân và rễ
            for (int y = 70; y < 146; y++)
            {
                double t = (y - 70) / 76.0;
                double half = 13 + 3 * Math.Sin(t * 5) + (t > 0.72 ? Math.Pow((t - 0.72) / 0.28, 2) * 15 : 0);
                double cx = 72 + 2 * Math.Sin(t * 4);
                for (int x = 0; x < 144; x++)
                {
                    double q = (x + 0.5 - cx) / half;
                    if (Math.Abs(q) > 1) continue;
                    // các khe giữa rễ
                    if (t > 0.9 && Math.Abs(Math.Sin(q * 5.5)) < (t - 0.9) * 5) continue;
                    double bark = Math.Sin(x * 0.9 + Math.Sin(y * 0.16) * 2.2) * 0.22;
                    double v = 0.55 - q * 0.42 + bark;
                    im[x, y] = v > 0.85 ? 0xFFB98A5C : v > 0.6 ? 0xFF9A6C48 : v > 0.32 ? 0xFF7A5239 : 0xFF573A2E;
                }
            }
            // hốc cây: chỗ ngủ
            for (int y = 112; y < 141; y++)
            for (int x = 60; x < 85; x++)
            {
                double nx = (x + 0.5 - 72.5) / 9.5, ny = y < 122 ? (y + 0.5 - 122) / 9.5 : 0;
                double q = nx * nx + ny * ny;
                if (q > 1) continue;
                im[x, y] = q > 0.72 ? 0xFF4A3029 : (y > 132 ? 0xFFF2B75B : y > 125 ? 0xFFC9803F : 0xFF7A4632);
            }
            var leaves = new Img(144, 150);
            var c = new[]
            {
                new[] { 72.0, 34, 31 }, new[] { 40.0, 42, 25 }, new[] { 104.0, 42, 25 }, new[] { 22.0, 60, 19 },
                new[] { 122.0, 60, 19 }, new[] { 50.0, 64, 21 }, new[] { 94.0, 64, 21 }, new[] { 72.0, 60, 24 },
                new[] { 34.0, 76, 13 }, new[] { 110.0, 76, 13 }, new[] { 56.0, 22, 18 }, new[] { 90.0, 22, 18 }
            };
            Blobs(leaves, c, LeafGreen, 9, 0.30);
            // cụm lá nhỏ cho tán đỡ phẳng, và hoa
            var r = new Random(12);
            for (int i = 0; i < 260; i++)
            {
                int x = r.Next(144), y = r.Next(95);
                if (leaves[x, y] == 0 || leaves[x + 2, y + 2] == 0 || leaves[x - 2, y - 2] == 0) continue;
                uint cur = leaves[x, y];
                int k = Array.IndexOf(LeafGreen, cur);
                if (k < 0) continue;
                uint up = LeafGreen[Math.Min(4, k + 1)], dn = LeafGreen[Math.Max(0, k - 1)];
                leaves[x, y] = up; leaves[x + 1, y] = up; leaves[x - 1, y + 1] = up;
                leaves[x, y + 1] = dn; leaves[x + 1, y + 1] = dn; leaves[x + 2, y + 1] = dn;
            }
            for (int i = 0; i < 60; i++)
            {
                int x = r.Next(4, 140), y = r.Next(4, 88);
                if (leaves[x - 1, y] == 0 || leaves[x + 1, y] == 0 || leaves[x, y - 1] == 0 || leaves[x, y + 1] == 0) continue;
                leaves[x, y] = 0xFFFFF3C9; leaves[x + 1, y] = 0xFFF7B9C8; leaves[x, y + 1] = 0xFFE98FA9;
            }
            Paste(im, leaves, 0, 0);
            AddOutline(im, 0xFF24423A);
            return im;
        }

        public static Img Rock()
        {
            var im = new Img(16, 16);
            Blobs(im, new[] { new[] { 6.0, 10, 4.6 }, new[] { 10.0, 9.2, 4.4 }, new[] { 8.0, 7.4, 4 } },
                new uint[] { 0xFF6A6672, 0xFF85818C, 0xFFA5A1A8, 0xFFC9C5C6 }, 3, 0.2);
            for (int x = 0; x < 16; x++) { im[x, 14] = 0; im[x, 15] = 0; }
            AddOutline(im, 0xFF45404F);
            return im;
        }

        public static Img Shadow(int w, int h)
        {
            var im = new Img(w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double nx = (x + 0.5 - w / 2.0) / (w / 2.0), ny = (y + 0.5 - h / 2.0) / (h / 2.0);
                if (nx * nx + ny * ny <= 1) im[x, y] = 0x40182030;
            }
            return im;
        }

        // ---------- Nông sản ----------

        // stage: 0 hạt, 1 nảy mầm, 2 gần chín, 3 chín
        public static Img Crop(int crop, int stage)
        {
            if (stage == 0) return Art(
                "................", "................", "................", "................",
                "................", "................", "...n.......n....", "..nNn.....nNn...",
                "................", "................", "................", ".......n........",
                "......nNn.......", "................", "................", "................");
            if (stage == 1) return Art(
                "................", "................", "................", "................",
                "................", "................", "................", ".....l...l......",
                "....glg.lgg.....", ".....gg.gg......", "......ggg.......", ".......g........",
                ".......g........", "......nnn.......", "................", "................");
            if (crop == 0)
                return stage == 2
                ? Art(
                "................", "................", "................", "................",
                "....l...l.......", "....g...g..l....", "....g.l.g..g....", ".....gg.g.g.....",
                ".....gg.gg......", "......g.g.......", "......ggg.......", "......wgw.......",
                "......www.......", ".....nnnnn......", "................", "................")
                : Art(
                "................", "...l.......l....", "...g..l....g....", "...gl.g..l.g....",
                "....g.g..g.g....", "....gg.g.gg.l...", ".l...g.g.g.g....", "..g..gg.gg.g....",
                "...g..g.g.g.....", "....gggggg......", ".....ggggg......", ".....wgwgw......",
                ".....wwwww......", "......www.......", "....nnnnnnn.....", "................");
            if (crop == 1)
                return stage == 2
                ? Art(
                "................", "................", "................", "................",
                ".......l........", "...l...g...l....", "....g.lgl.g.....", "....lg.g.gl.....",
                ".....gggg.......", "......ggg.......", ".......g........", "......ooo.......",
                ".....nnnnn......", "................", "................", "................")
                : Art(
                "................", ".......l........", "..l...lgl...l...", "...g...g...g....",
                "..lgl.lgl.lgl...", "....g..g..g.....", "....lg.g.gl.....", ".....ggggg......",
                "......ggg.......", ".....yooor......", ".....yooor......", ".....oooor......",
                "......oor.......", "....nnnnnnn.....", "................", "................");
            return stage == 2
                ? Art(
                "................", "................", "................", "................",
                "................", "......ll........", "...ll.gg.ll.....", "..lggg.ggggl....",
                "...gg.gg.gg.....", "....ggggggg.....", "...lg.gg.ggl....", ".....ggggg......",
                "......nnn.......", "................", "................", "................")
                : Art(
                "................", "................", ".....v....v.....", "....vyv..vyv....",
                "..ll.v.ll.v.ll..", "..lggggggggggl..", "...ggg.gg.ggg...", "..lgggggggggl...",
                "...gg.gggg.gg...", "....gggggggg....", "..pp.gg.gg.pp...", ".pPPp..g..pPPp..",
                ".pPPp.pp..pPPp..", "..pp.pPPp..pp...", ".....nppn.......", "................");
        }

        public static Img Produce(int crop)
        {
            if (crop == 0) return WithOutline(Art(
                "................", "..l....l....l...", "...g...g...g....", "...gl..g..lg....",
                "....g..g..g.....", "....gg.g.gg.....", ".....ggggg......", ".....glggg......",
                "......ggg.......", "......rrr.......", "......gwg.......", "......www.......",
                "......wWw.......", ".....wwwWw......", "......w.w.......", "................"));
            if (crop == 1) return WithOutline(Art(
                "................", "..........l.l...", ".........lg.gl..", "..........ggl...",
                ".........gggg...", ".......yoog.....", "......yoooo.....", ".....yooroo.....",
                "....yooooo......", "....ooroor......", "...yooooo.......", "...oooor........",
                "..yooor.........", "..oor...........", "................", "................"));
            return WithOutline(Art(
                "................", "................", "................", "......pppp......",
                "....ppPPPpp.....", "...pPPPPPPpp....", "...pPPnPPPPp....", "..pPPPPPPPPpq...",
                "..pPPPPPnPPpq...", "..pPPPPPPPppq...", "..ppPnPPPPpq....", "...ppPPPppqq....",
                "....qppppqq.....", ".....qqqq.......", "................", "................"));
        }

        public static Img SeedBag(int crop)
        {
            var bag = Art(
                "................", "................", "....bbbbbbbb....", "....bBbbbbBb....",
                ".....dddddd.....", "....bBBBBBBb....", "...bBBBBBBBBb...", "...bBBBBBBBBb...",
                "...bBBBBBBBBb...", "...bBBBBBBBBb...", "...bBBBBBBBBb...", "...bBBBBBBBBb...",
                "....bBBBBBBb....", "....dddddddd....", "................", "................");
            uint[] dot = { 0xFF6DB34C, 0xFFF08A35, 0xFFC99A5B };
            for (int y = 7; y < 11; y++) for (int x = 6; x < 10; x++) bag[x, y] = dot[crop];
            bag[6, 7] = bag[9, 7] = bag[6, 10] = bag[9, 10] = 0xFFEBD3A0;
            return WithOutline(bag);
        }

        // ---------- Đồ vật ----------

        public static Img ToolIcon(int tool)
        {
            var im = new Img(16, 16);
            uint w1 = 0xFFB07A4A, w2 = 0xFF875836, s1 = 0xFFE4E8EE, s2 = 0xFFB4BCC9, s3 = 0xFF8089A0;
            if (tool == 1)
            {
                return WithOutline(Art(
                    "................", "................", "......cccc......", ".....c....c.....",
                    ".....c....c.....", "..C.cccccccc....", ".CC.cCCCCCCc....", "..CccCCCCCCcc...",
                    "...CcCCCCCCc.c..", "....cCCCCCCc.c..", "....cCCCCCCc.c..", "....cCCCCCCcc...",
                    "....cccccccc....", "................", "................", "................"));
            }
            // cán chéo
            for (int i = 0; i < 10; i++) { im[3 + i, 13 - i] = w1; im[4 + i, 13 - i] = w2; }
            if (tool == 0)
            {
                for (int i = 0; i < 6; i++) { im[13 - i, 3] = s2; im[13 - i, 2] = s1; }
                im[8, 4] = s2; im[8, 5] = s2; im[9, 4] = s3; im[7, 4] = s1; im[7, 5] = s1; im[7, 6] = s3; im[8, 6] = s3;
            }
            else if (tool == 2)
            {
                // Lưỡi xòe về phía trên bên trái cán, to hẳn ra để không lẫn với cuốc
                for (int y = 0; y < 12; y++)
                for (int x = 0; x < 14; x++)
                {
                    float along = (x - y - 5) / 2f, away = (15 - x - y) / 2f;
                    if (away < 0.5f || away > 4f || Math.Abs(along) > 1f + away * 0.6f) continue;
                    im[x, y] = away >= 3.5f ? s1 : along < -1f ? s3 : s2;
                }
            }
            else
            {
                int[,] p = { { 4, 3 }, { 5, 2 }, { 6, 2 }, { 7, 1 }, { 8, 1 }, { 9, 2 }, { 10, 2 }, { 11, 3 }, { 12, 4 }, { 13, 5 }, { 13, 6 }, { 14, 7 }, { 14, 8 }, { 13, 9 }, { 13, 10 } };
                for (int i = 0; i < p.GetLength(0); i++)
                {
                    im[p[i, 0], p[i, 1]] = i % 5 == 0 ? s1 : s2;
                    if (i > 1 && i < 13) im[p[i, 0] - (i > 8 ? 1 : 0), p[i, 1] + (i <= 8 ? 1 : 0)] = s3;
                }
            }
            return WithOutline(im);
        }

        public static Img WoodIcon()
        {
            return WithOutline(Art(
                "................", "................", "................", ".........tttt...",
                ".......ttttyyt..", ".....tttttyTTy..", "...tttttttyTTy..", "..tttttttttyyT..",
                "..tTtttttttTT...", "..tttTtttTT.....", "..TtttttTT......", "...TTTTT........",
                "................", "................", "................", "................"));
        }

        // ---------- Nhân vật ----------

        public static Img Cat(int frame)
        {
            return WithOutline(frame == 0
                ? Art(
                "................", "................", "...a....a.......", "...aA..Aa.......",
                "...aaaaaa.......", "..aakaakaa......", "..aaaaaaaa...a..", "..aWWmWWaa...aA.",
                "...aWWWWa.....a.", "...aaaaaaa....a.", "...aWWaaaaa..aa.", "...WWWaaAaaaaa..",
                "...WWWaaaAaaa...", "...aWaaaaaaa....", "...WW.WWaaa.....", "................")
                : Art(
                "................", "................", "...a....a.......", "...aA..Aa.......",
                "...aaaaaa.......", "..aaaaaaaa......", "..akkaakka...a..", "..aWWmWWaa..aA..",
                "...aWWWWa...a...", "...aaaaaaa..a...", "...aWWaaaaa.aa..", "...WWWaaAaaaaa..",
                "...WWWaaaAaaa...", "...aWaaaaaaa....", "...WW.WWaaa.....", "................"));
        }

        // dir: 0 xuống, 1 lên, 2 ngang (nhìn sang phải). frame: 0 đứng, 1 và 2 bước chân
        public static Img Player(int dir, int frame) { return WithOutline(Body(dir, frame)); }

        static Img Body(int dir, int frame)
        {
            string[] body;
            if (dir == 0) body = new[]
            {
                "................", ".....hhhhhh.....", "....hhhhhhhh....", "...hhhhhhhhhh...",
                "...hhhfffhhhh...", "...hffffffffh...", "...hfkffffkfh...", "...ffkffffkff...",
                "....fqffffqf....", ".....ffmmff.....", "....wwuRRuww....", "...wwwwRRwwww...",
                "...wwwwRRwwww...", "...ffwwRrwwff...", "...ffwwrrwwff...", "....jjjjjjjj...."
            };
            else if (dir == 1) body = new[]
            {
                "................", ".....hhhhhh.....", "....hhhhhhhh....", "...hhhhhhhhhh...",
                "...hhhhhhhhhh...", "...hhhhhhhhhh...", "...hhhhhhhhhh...", "...hhhhhhhhhh...",
                "....hhhhhhhh....", ".....hhhhhh.....", "....wwwwwwww....", "...wwwwuuwwww...",
                "...wwwwwwwwww...", "...ffwwwwwwff...", "...ffwwwwwwff...", "....jjjjjjjj...."
            };
            else body = new[]
            {
                "................", ".....hhhhhh.....", "....hhhhhhhh....", "...hhhhhhhhhh...",
                "...hhhhhhffff...", "...hhhhhfffff...", "...hhhffffkff...", "...hhffffkkff...",
                "....hfffffqf....", ".....hfffff.....", ".....wwwwuR.....", "....wwwwwwRw....",
                "....wwwwwwRw....", "....wwffwwrw....", "....wwffwwww....", ".....jjjjjj....."
            };
            string[] legs;
            if (dir != 2)
                legs = frame == 0 ? new[] { "....jjj..jjj....", "....jjj..jjj....", "....bbb..bbb....", "................" }
                     : frame == 1 ? new[] { "....jjj..jjj....", "....jjj..bbb....", "....bbb.........", "................" }
                                  : new[] { "....jjj..jjj....", "....bbb..jjj....", ".........bbb....", "................" };
            else
                legs = frame == 0 ? new[] { ".....jjjjj......", "......jjjj......", "......bbbbb.....", "................" }
                     : frame == 1 ? new[] { ".....jjjjjjj....", "....jjj..jjj....", "....bb...bbbb...", "................" }
                                  : new[] { "......jjjj......", "......jjjj......", ".......bbbb.....", "................" };
            for (int i = 0; i < legs.Length; i++) legs[i] = legs[i].Replace('b', 'x');
            var all = new string[body.Length + legs.Length];
            body.CopyTo(all, 0); legs.CopyTo(all, body.Length);
            return Art(all);
        }

        // ---------- Tiện ích ----------

        static void Fill(Img im, uint c) { for (int i = 0; i < im.Px.Length; i++) im.Px[i] = c; }

        static void Paste(Img dst, Img src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++) for (int x = 0; x < src.W; x++)
                if (src[x, y] != 0) dst[x + ox, y + oy] = src[x, y];
        }

        static Img WithOutline(Img im) { AddOutline(im, Outline); return im; }

        static Img Art(params string[] rows)
        {
            var im = new Img(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                im[x, y] = Pal(rows[y][x]);
            return im;
        }

        static uint Pal(char c)
        {
            switch (c)
            {
                case 'n': return 0xFF6B4630; case 'N': return 0xFFE8D29A;
                case 'g': return 0xFF4C9440; case 'l': return 0xFF92CF5C;
                case 'w': return 0xFFF6F3EA; case 'W': return 0xFFFFFFFF;
                case 'o': return 0xFFF08A35; case 'y': return 0xFFFBC45C; case 'r': return 0xFFB8443F;
                case 'v': return 0xFFFFFFFF; case 'p': return 0xFFB8854C; case 'P': return 0xFFDDB273; case 'q': return 0xFF8F6338;
                case 'b': return 0xFF9A7048; case 'B': return 0xFFEBD3A0; case 'd': return 0xFF7A5436;
                case 'c': return 0xFF3F74A8; case 'C': return 0xFF74B3DC;
                case 't': return 0xFFB07A4A; case 'T': return 0xFF875836;
                case 'a': return 0xFFF09A3E; case 'A': return 0xFFC96F28; case 'k': return 0xFF2E2430; case 'm': return 0xFFE8798A;
                case 'h': return 0xFF53382F; case 'x': return 0xFF33303F; case 'f': return 0xFFF6CDA6; case 'u': return 0xFFD5D0C8;
                case 'R': return 0xFFD9534F; case 'j': return 0xFF4A5478;
                case 'e': return 0xFFCBE8A0; case 'i': return 0xFF2F6B3C; case 'G': return 0xFFDDB04A; case 'O': return 0xFFC9652A;
                case 'V': return 0xFF8A6BC9; case 'z': return 0xFFBFE3F2; case 'M': return 0xFFB5623F; case 'E': return 0xFFF2B8C6;
                case 'S': return Stone; case 'D': return StoneDark; case 'L': return StoneLight;
                default: return 0;
            }
        }
    }
}
