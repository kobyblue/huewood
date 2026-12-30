using System;

namespace Huewood.Game
{
    // Hình tạm của công trình, vật phẩm mới và dấu chân
    public static partial class PixelArt
    {
        const uint Wood = 0xFFB07A4A, WoodDark = 0xFF875836, WoodLight = 0xFFD09A62;
        const uint Stone = 0xFFA5A1A8, StoneDark = 0xFF85818C, StoneLight = 0xFFC9C5C6;

        static void Rect(Img im, int x, int y, int w, int h, uint c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) im[i, j] = c;
        }

        // Nông cụ cấp 2: đầu bằng đá đẽo, quấn dây
        public static Img ToolIcon(int tool, int level)
        {
            var im = ToolIcon(tool);
            if (level < 2) return im;
            for (int i = 0; i < im.Px.Length; i++)
            {
                uint c = im.Px[i];
                if (c == 0xFFE4E8EE) im.Px[i] = 0xFFD9C7E8;
                else if (c == 0xFFB4BCC9) im.Px[i] = 0xFF9C86B8;
                else if (c == 0xFF8089A0) im.Px[i] = 0xFF6D5A8C;
            }
            im[8, 7] = im[9, 7] = im[9, 6] = 0xFFFBC45C;
            return im;
        }

        // damaged: đã bị thú húc
        public static Img Building(string id, bool damaged)
        {
            if (id == "small_house") return House();
            if (id == "hall_base") return HallBase();
            if (id == "hall") return Hall();
            var decor = Decor(id);
            if (decor != null) return WithOutline(decor);
            var im = new Img(16, 20);
            if (id == "bench")
            {
                Rect(im, 1, 7, 14, 3, WoodLight); Rect(im, 1, 10, 14, 2, Wood);
                Rect(im, 2, 12, 2, 6, WoodDark); Rect(im, 12, 12, 2, 6, WoodDark); Rect(im, 4, 14, 8, 1, WoodDark);
                Rect(im, 3, 5, 4, 2, StoneDark); Rect(im, 6, 4, 1, 2, WoodDark); Rect(im, 9, 6, 4, 1, 0xFFE4E8EE);
                return WithOutline(im);
            }
            if (id == "chest")
            {
                Rect(im, 2, 7, 12, 4, WoodLight); Rect(im, 2, 11, 12, 6, Wood);
                Rect(im, 2, 10, 12, 1, WoodDark); Rect(im, 4, 7, 1, 10, WoodDark); Rect(im, 11, 7, 1, 10, WoodDark);
                Rect(im, 7, 9, 2, 4, 0xFFFBC45C); im[7, 11] = im[8, 11] = 0xFF7A5436;
                return WithOutline(im);
            }
            if (id == "stone_fence")
            {
                for (int y = 6; y < 18; y++)
                for (int x = 0; x < 16; x++)
                {
                    int row = (y - 6) / 4, gx = (x + row * 4) % 8;
                    im[x, y] = (y - 6) % 4 == 3 || gx == 7 ? StoneDark : (y - 6) % 4 == 0 ? StoneLight : Stone;
                }
            }
            else
            {
                // hàng rào và cổng: thanh ngang chạy hết ô để các đoạn nối liền nhau
                bool gate = id == "wood_gate";
                Rect(im, 0, 8, 16, 2, Wood); Rect(im, 0, 13, 16, 2, Wood); Rect(im, 0, 10, 16, 1, WoodDark); Rect(im, 0, 15, 16, 1, WoodDark);
                if (gate)
                {
                    Rect(im, 0, 3, 3, 15, WoodDark); Rect(im, 13, 3, 3, 15, WoodDark);
                    for (int i = 0; i < 6; i++) Rect(im, 4 + i, 14 - i, 2, 1, WoodLight);
                    im[11, 11] = im[12, 11] = 0xFFFBC45C;
                }
                else foreach (int x in new[] { 2, 10 }) { Rect(im, x, 5, 4, 13, WoodLight); Rect(im, x + 3, 5, 1, 13, WoodDark); im[x, 5] = im[x + 3, 5] = 0; }
            }
            if (damaged)
            {
                foreach (var c in new[] { new[] { 6, 5 }, new[] { 7, 6 }, new[] { 6, 7 }, new[] { 7, 8 }, new[] { 8, 9 }, new[] { 7, 10 }, new[] { 6, 11 }, new[] { 11, 12 }, new[] { 12, 13 }, new[] { 11, 14 } })
                    { im[c[0], c[1]] = 0xFF3A2A35; im[c[0] + 1, c[1]] = 0; }
            }
            return WithOutline(im);
        }

        static Img House()
        {
            var im = new Img(48, 50);
            Rect(im, 4, 24, 40, 24, 0xFFE9D3A4);
            for (int y = 27; y < 48; y += 5) Rect(im, 4, y, 40, 1, 0xFFD2B47F);
            Rect(im, 4, 24, 2, 24, WoodDark); Rect(im, 42, 24, 2, 24, WoodDark); Rect(im, 4, 46, 40, 2, WoodDark);
            Rect(im, 19, 32, 10, 16, WoodDark); Rect(im, 20, 33, 8, 15, Wood); im[26, 40] = im[26, 41] = 0xFFFBC45C;
            foreach (int x in new[] { 8, 33 })
            {
                Rect(im, x, 31, 8, 8, WoodDark); Rect(im, x + 1, 32, 6, 6, 0xFF9AD0E0);
                Rect(im, x + 1, 32, 3, 3, 0xFFD6F0F2); Rect(im, x, 39, 8, 2, 0xFF4C9440); im[x + 2, 39] = im[x + 5, 39] = 0xFFF08FB0;
            }
            for (int y = 2; y < 28; y++)
            {
                int half = Math.Min(23, 7 + (y - 2) * 3 / 4);
                for (int x = 24 - half; x < 24 + half; x++)
                    im[x, y] = y % 5 == 1 ? 0xFF8E3E3A : (x + y / 5 * 3) % 6 == 0 ? 0xFFA84B43 : x < 24 ? 0xFFD26B5A : 0xFFC05A4E;
            }
            Rect(im, 34, 1, 5, 10, StoneDark); Rect(im, 34, 1, 3, 10, Stone);
            return WithOutline(im);
        }

        // Khung đang dựng, to theo công trình
        public static Img Scaffold(int width)
        {
            if (width == 1) return Shrink(Scaffold(3), 16);
            if (width > 3)
            {
                var wide = new Img(width * 16, 40);
                var part = Scaffold(3);
                for (int x = 0; x < wide.W; x += 32) Paste(wide, part, Math.Min(x, wide.W - part.W), 0);
                return wide;
            }
            var im = new Img(48, 40);
            foreach (int x in new[] { 3, 17, 29, 42 }) Rect(im, x, 10, 3, 28, Wood);
            foreach (int y in new[] { 12, 24, 35 }) { Rect(im, 3, y, 42, 2, WoodLight); Rect(im, 3, y + 2, 42, 1, WoodDark); }
            for (int i = 0; i < 20; i++) { im[4 + i, 12 - i / 2] = im[5 + i, 12 - i / 2] = WoodDark; im[43 - i, 12 - i / 2] = im[42 - i, 12 - i / 2] = WoodDark; }
            return WithOutline(im);
        }

        // Thu nhỏ hình cho vừa ô vật phẩm
        public static Img Shrink(Img src, int size)
        {
            var im = new Img(size, size);
            int big = Math.Max(src.W, src.H);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                im[x, y] = src[(x * big / size) - (big - src.W) / 2, (y * big / size) - (big - src.H)];
            return im;
        }

        public static Img ThingIcon(string id)
        {
            switch (id)
            {
                case "meat": return WithOutline(Art(
                    "................", "................", "......rrrrr.....", "....rrRRRRRr....", "...rRRmmRRRRr...", "...rRmmmmRRRr...",
                    "..rRRmmmmRRRr...", "..rRRRmmRRRRr...", "..rRRRRRRRRr....", "...rRRRRRRrWW...", "....rrrrrr.WWW..", "...........WWWW.",
                    "............WW..", "................", "................", "................"));
                case "hide": return WithOutline(Art(
                    "................", "..tt........tt..", "..ttt.tttt.ttt..", "...tttttttttt...", "....tttTTttt....", "....ttTttTtt....",
                    "....tttttttt....", "...tttTttTttt...", "...tttttttttt...", "....tttttttt....", "....ttTttTtt....", "...tttttttttt...",
                    "..ttt.tttt.ttt..", "..tt...tt...tt..", "................", "................"));
                case "small_shoe": return WithOutline(Art(
                    "................", "................", "................", "................", "...RRRR.........", "...RwwR.........",
                    "...RRRRR........", "...RRRwRR.......", "...RRRRwRRR.....", "...RRRRRRRRRR...", "...rRRRRRRRRR...", "...wwwwwwwwww...",
                    "................", "................", "................", "................"));
                case "wooden_bow": return WithOutline(Art(
                    "................", "....tttt........", "....w..ttt......", "....w....tt.....", "....w.....tt....", "....w......t....",
                    "....w......tt...", "..kwwwwwwwwtTww.", "....w......tt...", "....w......t....", "....w.....tt....", "....w....tt.....",
                    "....w..ttt......", "....tttt........", "................", "................"));
                case "leather_bag": return WithOutline(Art(
                    "................", "......TTTT......", ".....T....T.....", ".....T....T.....", "....tttttttt....", "...tttttttttt...",
                    "...tTTTTTTTTt...", "...tttttttttt...", "..ttttyyyytttt..", "..ttttyTTytttt..", "..ttttyyyytttt..", "..tttttttttttt..",
                    "...tttttttttt...", "....TTTTTTTT....", "................", "................"));
                default: return VillageIcon(id);
            }
        }

        public static Img Track(bool boot)
        {
            var im = new Img(16, 16);
            const uint c = 0xB03A2A35;
            foreach (var f in new[] { new[] { 3, 8 }, new[] { 9, 2 } })
                if (boot) { Rect(im, f[0], f[1], 3, 4, c); Rect(im, f[0], f[1] + 5, 3, 2, c); }
                else { Rect(im, f[0], f[1] + 2, 4, 3, c); im[f[0], f[1]] = im[f[0] + 2, f[1]] = c; im[f[0] - 1, f[1] + 1] = im[f[0] + 4, f[1] + 1] = c; }
            return im;
        }

        public static Img ArrowShot()
        {
            var im = new Img(10, 5);
            Rect(im, 1, 2, 7, 1, WoodLight); im[8, 2] = im[7, 1] = im[7, 3] = 0xFFE4E8EE; im[0, 1] = im[0, 3] = im[1, 2] = 0xFFFFFFFF;
            return im;
        }

        // Dấu chân mèo màu cam trên bàn làm việc
        public static Img Paw()
        {
            var im = new Img(9, 9);
            Rect(im, 2, 4, 5, 4, 0xFFF09A3E); im[2, 4] = im[6, 4] = 0;
            Rect(im, 0, 2, 2, 2, 0xFFF09A3E); Rect(im, 2, 0, 2, 2, 0xFFF09A3E); Rect(im, 5, 0, 2, 2, 0xFFF09A3E); Rect(im, 7, 2, 2, 2, 0xFFF09A3E);
            return im;
        }

        // ---------- Đoạn mở đầu ----------

        // Văn phòng rộng 240 x 135 điểm ảnh. Sàn bắt đầu ở hàng 100.
        public static Img Office(bool night)
        {
            var im = new Img(240, 135);
            Rect(im, 0, 0, 240, 100, 0xFF8A9096); Rect(im, 0, 0, 240, 26, 0xFF70767D);
            Rect(im, 0, 96, 240, 4, 0xFF5E636B); Rect(im, 0, 100, 240, 35, 0xFF6C6A70);
            for (int x = 0; x < 240; x += 24) Rect(im, x, 100, 1, 35, 0xFF625F66);
            for (int i = 0; i < 3; i++)          // cửa sổ nhìn ra phố đêm
            {
                int x = 14 + i * 42;
                Rect(im, x, 30, 34, 34, 0xFF4B5058); Rect(im, x + 2, 32, 30, 30, night ? 0xFF1B2136 : 0xFFB4C2CB);
                var r = new Random(i + 3);
                for (int k = 0; k < 12; k++) Rect(im, x + 4 + r.Next(26), 38 + r.Next(20), 1, 2, !night ? 0xFF9FAEB8 : k % 3 == 0 ? 0xFFF2C46B : 0xFF5C6A92);
                Rect(im, x + 16, 32, 2, 30, 0xFF4B5058);
            }
            Rect(im, 40, 21, 40, 3, 0xFFE8EEDF); Rect(im, 130, 21, 40, 3, 0xFFE8EEDF);
            Rect(im, 78, 78, 74, 5, 0xFF9C8F7E); Rect(im, 78, 83, 74, 2, 0xFF7B7063);   // bàn
            Rect(im, 82, 85, 4, 22, 0xFF6A6056); Rect(im, 144, 85, 4, 22, 0xFF6A6056);
            Rect(im, 104, 62, 18, 13, 0xFF3A3F48); Rect(im, 106, 64, 14, 9, 0xFF7F93A6); Rect(im, 111, 75, 4, 3, 0xFF3A3F48);
            Rect(im, 128, 73, 14, 5, 0xFF565D68); Rect(im, 129, 74, 12, 3, 0xFF3A3F48); // khay giấy
            Rect(im, 186, 60, 7, 10, 0xFFD9D6CC); Rect(im, 188, 63, 3, 4, 0xFF9A978F);  // công tắc
            Rect(im, 208, 46, 26, 54, 0xFF565D68); Rect(im, 210, 48, 22, 52, 0xFF7A6A5B); Rect(im, 227, 74, 2, 3, 0xFFFBC45C); // cửa
            return im;
        }

        // Kim phút chỉ 12. Ban đêm kim giờ chỉ 9, buổi sáng chỉ 8.
        public static Img Clock(bool night)
        {
            var im = new Img(22, 22);
            for (int y = 0; y < 22; y++) for (int x = 0; x < 22; x++)
            {
                double d = Math.Sqrt((x - 10.5) * (x - 10.5) + (y - 10.5) * (y - 10.5));
                if (d < 10.5) im[x, y] = d > 9 ? 0xFF3A3F48 : 0xFFF1EFE6;
            }
            Rect(im, 10, 3, 1, 8, 0xFF2E2430);
            for (int i = 0; i < 6; i++) im[10 - i, night ? 10 : 10 + i / 2] = 0xFF2E2430;
            return im;
        }

        public static Img Street()
        {
            var im = new Img(240, 135);
            Rect(im, 0, 0, 240, 78, 0xFF161A2C);
            var r = new Random(4);
            for (int i = 0; i < 9; i++)
            {
                int x = i * 28 - 4, h = 28 + r.Next(34);
                Rect(im, x, 78 - h, 26, h, i % 2 == 0 ? 0xFF22273D : 0xFF1E2236);
                for (int k = 0; k < 7; k++) Rect(im, x + 3 + r.Next(5) * 4, 80 - h + r.Next(Math.Max(1, h / 6)) * 6, 2, 3, r.Next(4) == 0 ? 0xFFF2C46B : 0xFF3A4264);
            }
            Rect(im, 0, 78, 240, 14, 0xFF4A4E5E); Rect(im, 0, 90, 240, 3, 0xFF6A6E7E);
            Rect(im, 0, 93, 240, 42, 0xFF2B2D3A);
            for (int x = 6; x < 240; x += 30) Rect(im, x, 113, 16, 2, 0xFFB9B48F);
            for (int i = 0; i < 6; i++) Rect(im, 96 + i * 9, 95, 5, 38, 0xFF8E8F98);    // vạch kẻ đường
            Rect(im, 30, 34, 2, 46, 0xFF3A3F52); Rect(im, 30, 33, 12, 2, 0xFF3A3F52); Rect(im, 39, 35, 5, 2, 0xFFFFE7A8);
            return im;
        }

        public static Img Truck()
        {
            var im = new Img(46, 28);
            Rect(im, 14, 2, 31, 20, 0xFF6E7488); Rect(im, 14, 2, 31, 2, 0xFF8B91A6); Rect(im, 2, 8, 12, 14, 0xFF9C4A46);
            Rect(im, 3, 10, 6, 5, 0xFFBFD3DE); Rect(im, 1, 17, 2, 3, 0xFFFFF3B0); Rect(im, 2, 22, 43, 2, 0xFF33303F);
            foreach (int x in new[] { 6, 32 }) Rect(im, x, 21, 6, 6, 0xFF1C1A24);
            return WithOutline(im);
        }
    }
}
