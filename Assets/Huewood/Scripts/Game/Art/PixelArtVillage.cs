using System;
using Huewood.Core;

namespace Huewood.Game
{
    // Hình tạm của Chương 2: bốn mùa, cây trồng mới, món ăn, đồ trang trí, sảnh chung
    public static partial class PixelArt
    {
        // ---------- Bốn mùa ----------

        // Đổi màu lá theo mùa. leaves: tán cây đổi màu mạnh hơn cỏ.
        public static Img InSeason(Img src, Season season, bool leaves)
        {
            if (season == Season.Spring) return src;
            var im = new Img(src.W, src.H);
            for (int i = 0; i < src.Px.Length; i++)
            {
                uint c = src.Px[i];
                double r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                im.Px[i] = c;
                if (c == 0) continue;
                bool blossom = leaves && r > 200 && b > 150;     // hoa trên Cây Mẹ
                if (g <= r && !blossom) continue;                // thân, đất
                if (season == Season.Summer) im.Px[i] = 0xFF000000u | (blossom ? Rgb(255, 214, 92) : Rgb(r * 0.88, g * 0.97, b * 0.82));
                else if (season == Season.Autumn) im.Px[i] = 0xFF000000u | (blossom ? Rgb(214, 74, 48) : leaves ? Rgb(g * 1.22, g * 0.68, b * 0.55) : Rgb(r * 1.52, g * 0.93, b * 0.78));
                else if (leaves) im.Px[i] = 0xFF000000u | (blossom || g > 150 ? Rgb(240, 247, 252) : Rgb(r * 0.7 + 40, g * 0.72 + 42, b * 0.8 + 62));
                else im.Px[i] = 0xFF000000u | Rgb(g * 1.05 + 28, g * 1.05 + 36, g * 1.05 + 48);
            }
            return im;
        }

        // Mùa Xuân và Hạ có hoa, mùa Thu có lá rụng, mùa Đông có vệt tuyết
        public static Img GroundDetail(int variant, Season season)
        {
            if (season == Season.Spring || season == Season.Summer) return Flower(season == Season.Spring ? variant : variant + 2);
            var im = new Img(16, 16);
            var r = new Random(60 + variant);
            uint[] leaf = { 0xFFD9772E, 0xFFB8443F, 0xFFE3B341, 0xFFA8562C };
            for (int i = 0; i < (season == Season.Autumn ? 4 : 3); i++)
            {
                int x = 2 + r.Next(11), y = 2 + r.Next(11);
                if (season == Season.Autumn) { im[x, y] = im[x + 1, y] = im[x + 1, y + 1] = leaf[(variant + i) % 4]; im[x, y + 1] = 0xFF7A4B2E; }
                else { Rect(im, x, y, 3, 1, 0xFFFFFFFF); Rect(im, x + 1, y + 1, 3, 1, 0xFFC4D6E6); }
            }
            return im;
        }

        // ---------- Cây trồng ----------

        // Cây mùa nào cũng trồng được mượn hình của loại thường, thêm chút tuyết
        static string PlantOf(string id) { return id == "snow_strawberry" ? "strawberry" : id == "snow_tomato" ? "tomato" : id; }

        public static Img Crop(string id, int stage)
        {
            if (stage < 2) return Crop(0, stage);
            int first = Array.IndexOf(FirstCrops, id);
            if (first >= 0) return Crop(first, stage);
            var rows = RipeCrop(PlantOf(id));
            if (rows == null) return Crop(2, stage);
            var im = Art(stage == 3 ? rows : Array.ConvertAll(rows, Unripe));
            if (id != PlantOf(id)) for (int i = 0; i < im.Px.Length; i++) if (im.Px[i] == Pal('l')) im.Px[i] = 0xFFFFFFFF; else if (im.Px[i] == Pal('g')) im.Px[i] = 0xFF7DB6A6;
            return im;
        }

        static readonly string[] FirstCrops = { "spring_onion", "carrot", "potato" };

        // Quả chưa chín thì còn xanh
        static string Unripe(string row)
        {
            foreach (char c in "rRGyoOV") row = row.Replace(c, 'l');
            return row.Replace('e', 'g').Replace('z', 'l').Replace('w', 'e').Replace('W', 'e');
        }

        static string[] RipeCrop(string id)
        {
            switch (id)
            {
                case "cabbage": return new[] {
                    "................", "................", "................", "................", ".....llllll.....", "...llleeeelll...",
                    "..gleeeleeeelg..", ".ggleeleeleelgg.", ".glleleeeelellg.", ".gglleeleeellgg.", "..ggllleelllgg..", "...gggllllggg...",
                    "....gggggggg....", ".....nnnnnn.....", "................", "................" };
                case "napa_cabbage": return new[] {
                    "................", ".....l..l.......", "....lellel.l....", "....leeleell....", "...lleeeeell....", "...gleeleelg....",
                    "...gleewweeg....", "...gleewwleg....", "...ggewwweg.....", "...ggewwwgg.....", "....gwwwwgg.....", "....gwwwgg......",
                    ".....wwwg.......", "....nnnnnnn.....", "................", "................" };
                case "strawberry": return new[] {
                    "................", "................", "................", "......l..l......", "...lggllggl.....", "..lgglggglggl...",
                    "..ggglgggglgg...", ".lggrRggglggrR..", "..gRRRrggggRRR..", "..grRRggrRggRr..", "...gRgglRRRgg...", "....ggggrRrg....",
                    "......gg.R......", ".....nnnnnn.....", "................", "................" };
                case "tomato": return new[] {
                    "......l...n.....", "....lgg.lgn.....", "...ggglgggn.....", "...lgRRggggl....", "..ggRRRrgggg....", "...gRRrggRRg....",
                    "....ggggRRRr....", "...lgggnRRrg....", "..gRRggngggl....", "..RRRrgngRRg....", "..gRrggnRRRr....", "....gggngRrg....",
                    "......ggn.......", ".....nnnnnn.....", "................", "................" };
                case "corn": return new[] {
                    "......G.G.......", ".......G........", "......lgl.......", "...l..lgg..l....", "...gl.ggg.lg....", "....gGGgglg.....",
                    "....GGGggg......", "..l.GGGglGG.....", "..ggGGGggGGG....", "...glGgggGGG....", "....gggggGGg....", "......gggGg.....",
                    "......ggg.......", ".....nnnnnn.....", "................", "................" };
                case "rice": return new[] {
                    "................", "...GG....GG.....", "..G.GG..G.GG.G..", "..GG.G.GG..GGGG.", "..G..GG.GG.G..G.", ".....GG.G.GG..G.",
                    "..l...Gl.GlG....", "..gl..gl.gg..l..", "...gl.gg.g..lg..", "....g.lg.g.lg...", "....gg.ggg.g....", ".....gggggg.....",
                    "......gggg......", ".....nnnnnn.....", "................", "................" };
                case "pumpkin": return new[] {
                    "................", "................", "................", "..lgg.....gl....", ".lgggg.i.gggl...", "..ggl..ii.lgg...",
                    "......oOo..gg...", "...oooyoOooo....", "..ooyoyoOoOoo...", "..oyoyyoOoOoO...", ".ooyoyyoOoOoOO..", ".ooyoyooOoOoOO..",
                    "..ooyooOoOoOO...", "...oooOOoOOO....", ".....nnnnnn.....", "................" };
                case "rainbow_flower": return new[] {
                    "................", ".....RR..oo.....", "....RRRR.ooo....", "....RRRyyooo....", "...VVRyyyyoyy...", "..VVVVyWWyyyyy..",
                    "..VVVVyWWylllly.", "...VVzyyyyllll..", "....zzzzllll....", "....zzz..ll.....", ".......g........", "....lg.g.gl.....",
                    ".....gggg.......", ".....nnnnn......", "................", "................" };
                default: return null;
            }
        }

        public static Img Produce(string id)
        {
            int first = Array.IndexOf(FirstCrops, id);
            if (first >= 0) return Produce(first);
            switch (PlantOf(id))
            {
                case "cabbage": return WithOutline(Art(
                    "................", "................", "......llll......", "....lleeeell....", "...lleeleeell...", "..lleelleeleel..",
                    "..leeleeelleel..", ".gleeleleeeleeg.", ".gleeeleeleeelg.", ".gglleeleeleegg.", "..gglleeeellgg..", "...ggglllllgg...",
                    ".....ggggggg....", "................", "................", "................"));
                case "napa_cabbage": return WithOutline(Art(
                    "................", "..........ll....", "........llell...", ".......leeleel..", "......leeeleel..", ".....lleeeeell..",
                    ".....leewweel...", "....leewwweel...", "....lewwwwel....", "...lewwwwwl.....", "...lwwwwwl......", "...wwwwww.......",
                    "...wwwww........", "....www.........", "................", "................"));
                case "strawberry": return WithOutline(Art(
                    "................", ".......g........", ".....l.g.l......", "....lggggggl....", "...RRgggggRR....", "...RRRRgRRRRr...",
                    "..RRyRRRRyRRRr..", "..RRRRyRRRRRRr..", "..RyRRRRRyRRrr..", "...RRRRyRRRRr...", "...RRyRRRRyrr...", "....RRRRyRrr....",
                    ".....RRRRrr.....", "......RRr.......", "................", "................"));
                case "tomato": return WithOutline(Art(
                    "................", "................", ".......gg.......", "....lg.g..gl....", ".....gggggg.....", "...RRRgggRRRR...",
                    "..RRERRgRRRRRr..", "..REERRRRRRRRr..", ".RREERRRRRRRRrr.", ".RRRRRRRRRRRRrr.", "..RRRRRRRRRRrr..", "..RRRRRRRRRRrr..",
                    "...RRRRRRRrrr...", ".....rrrrrr.....", "................", "................"));
                case "corn": return WithOutline(Art(
                    "................", "..........GG....", "........GGyGG...", ".......GyGGyG...", "......GGyGGyG...", ".....gyGGyGGg...",
                    "....lgGGyGGyg...", "....lgyGGyGgg...", "...llggGyGggg...", "...llgggGggg....", "...lllgggggg....", "....llggggg.....",
                    "...gg.gggg......", "..gg............", "................", "................"));
                case "rice": return WithOutline(Art(
                    "................", "..GG..GG..GG....", ".GGyG.GyGGyGG...", ".GyGGGGyGGGyG...", "..GGyGGGyGyGG...", "...GGyGyGyGG....",
                    "....GGyGyGG.....", ".....GGyGG......", "....RRRRRRR.....", ".....GyGyG......", "....GyGyGyG.....", "...GyGyGyGyG....",
                    "...Gy.Gy.GyG....", "................", "................", "................"));
                case "pumpkin": return WithOutline(Art(
                    "................", ".........ii.....", "........ii......", ".......iii......", "....oooOoOooo...", "..oooyooOooOooo.",
                    ".ooyoyooOoOoOoO.", ".oyooyooOooOoOO.", ".oyooyooOooOoOO.", ".oyooyooOooOoOO.", ".ooyoyooOoOoOOO.", "..oooyooOoOoOO..",
                    "...ooooOoOOOO...", "................", "................", "................"));
                case "rainbow_flower": return WithOutline(Art(RipeCrop("rainbow_flower")));
                default: return Produce(2);
            }
        }

        // Túi hạt có chấm màu của nông sản
        public static Img SeedBag(string id)
        {
            int first = Array.IndexOf(FirstCrops, id);
            var bag = SeedBag(Math.Max(0, first));
            if (first >= 0) return bag;
            uint dot;
            switch (PlantOf(id))
            {
                case "cabbage": dot = 0xFFA8DC86; break;
                case "napa_cabbage": dot = 0xFFDDEFC0; break;
                case "strawberry": dot = 0xFFD9534F; break;
                case "tomato": dot = 0xFFE0563A; break;
                case "corn": dot = 0xFFF2CB52; break;
                case "rice": dot = 0xFFDDB04A; break;
                case "pumpkin": dot = 0xFFE58A32; break;
                default: dot = 0xFF8A6BC9; break;
            }
            for (int y = 7; y < 11; y++) for (int x = 6; x < 10; x++) if (bag[x, y] == 0xFF6DB34C) bag[x, y] = dot;
            if (id == "rainbow_flower") { bag[7, 7] = 0xFFD9534F; bag[8, 8] = 0xFFFBC45C; bag[7, 9] = 0xFF6DB34C; }
            if (id != PlantOf(id)) for (int i = 0; i < bag.Px.Length; i++) if (bag.Px[i] == 0xFFEBD3A0) bag.Px[i] = 0xFFDCEBF4;
            return bag;
        }

        // ---------- Vật phẩm ----------

        static void Disc(Img im, double cx, double cy, double rx, double ry, uint c)
        {
            for (int y = 0; y < im.H; y++)
            for (int x = 0; x < im.W; x++)
            {
                double nx = (x + 0.5 - cx) / rx, ny = (y + 0.5 - cy) / ry;
                if (nx * nx + ny * ny <= 1) im[x, y] = c;
            }
        }

        static Img Plate()
        {
            var im = new Img(16, 16);
            Disc(im, 8, 11, 7, 3.4, 0xFFF1EFE6);
            Disc(im, 8, 10.6, 5.4, 2.2, 0xFFD9D6CC);
            return im;
        }

        static Img Bowl(uint soup, uint a, uint b)
        {
            var im = new Img(16, 16);
            Disc(im, 8, 8, 6.5, 6, 0xFF74B3DC);
            Rect(im, 0, 0, 16, 7, 0);
            Rect(im, 5, 13, 6, 1, 0xFF3F74A8);
            Disc(im, 8, 7, 6.5, 2.4, 0xFFF1EFE6);
            Disc(im, 8, 7, 5.3, 1.7, soup);
            Rect(im, 5, 6, 2, 1, a); Rect(im, 9, 7, 2, 1, a); Rect(im, 7, 7, 1, 1, b); Rect(im, 10, 6, 1, 1, b); Rect(im, 4, 7, 1, 1, b);
            im[6, 3] = im[7, 2] = im[10, 3] = im[11, 2] = 0xB0FFFFFF;    // khói
            return im;
        }

        static Img VillageIcon(string id)
        {
            Img im;
            if (id.StartsWith("blueprint_"))
            {
                im = new Img(16, 16);
                Rect(im, 3, 3, 10, 10, 0xFF4F7CA8); Rect(im, 2, 2, 12, 2, 0xFF8FB4D4); Rect(im, 2, 12, 12, 2, 0xFF8FB4D4);
                Rect(im, 5, 6, 6, 1, 0xFFE4F0FA); Rect(im, 5, 6, 1, 5, 0xFFE4F0FA); Rect(im, 10, 6, 1, 5, 0xFFE4F0FA); Rect(im, 5, 10, 6, 1, 0xFFE4F0FA); im[8, 8] = 0xFFE4F0FA;
                return WithOutline(im);
            }
            switch (id)
            {
                case "mushroom": return WithOutline(Art(
                    "................", "................", ".....MMMM.......", "...MMwMMMMM.....", "..MMMMMMwMMM....", "..MwMMMMMMMM....",
                    "..MMMMwMMMwM....", "...NNNNNNNN.....", ".....wwN...MM...", ".....wwN..MwMM..", ".....wwN..MMMM..", ".....wwN...wN...",
                    "....wwwN...wN...", "................", "................", "................"));
                case "herb": return WithOutline(Art(
                    "................", ".......l........", "......lgl..l....", "..l...lgl.lgl...", ".lgl..lg..lg....", "..lgl.gg.lgg....",
                    "...lgg.g.gg.....", "....lggggg..l...", "..l..ggig..lgl..", ".lggl.gi.llgg...", "..lgggiiggg.....", "....gggig.......",
                    "......gi........", "......gi........", "................", "................"));
                case "night_bell": return WithOutline(Art(
                    "................", "......ggg.......", ".....g...gg.....", "....g......g....", "...VVV.....VVV..", "..VVzVV...VVzVV.",
                    "..VzzVV...VzzVV.", "..VzzzV...VzzzV.", "..VyyzV...VyyzV.", "...yy......yy...", "......g.........", "......g..l......",
                    "...lg.g.lg......", "....gggg........", "................", "................"));
                case "night_bell_closed": return WithOutline(Art(
                    "................", "......ggg.......", ".....g...gg.....", "....g......g....", "....V......V....", "...VVV....VVV...",
                    "...VVV....VVV...", "...VVV....VVV...", "....V......V....", "................", "......g.........", "......g..l......",
                    "...lg.g.lg......", "....gggg........", "................", "................"));
                case "fever_potion":
                    im = new Img(16, 16);
                    Rect(im, 6, 2, 4, 2, WoodDark); Rect(im, 6, 4, 4, 3, 0xFFD6F0F2);
                    Disc(im, 8, 10, 5, 4.5, 0xFFD6F0F2); Disc(im, 8, 10.6, 4, 3.4, 0xFF8A6BC9); Rect(im, 5, 8, 2, 2, 0xFFFFFFFF); im[9, 11] = im[7, 12] = 0xFFBFA6EE;
                    return WithOutline(im);
                case "warm_coat":
                    im = new Img(16, 16);
                    Rect(im, 4, 4, 8, 10, 0xFFB07A4A); Rect(im, 1, 5, 3, 7, 0xFF9A6840); Rect(im, 12, 5, 3, 7, 0xFF9A6840);
                    Rect(im, 5, 2, 6, 3, 0xFFF1E6D2); Rect(im, 4, 13, 8, 1, 0xFFF1E6D2); Rect(im, 1, 11, 3, 1, 0xFFF1E6D2); Rect(im, 12, 11, 3, 1, 0xFFF1E6D2);
                    Rect(im, 7, 5, 1, 8, 0xFF875836); im[9, 7] = im[9, 10] = 0xFFFBC45C;
                    return WithOutline(im);
                case "dried_bouquet":
                    im = Art(
                        "................", "...E..y..V......", "..EEEyyyVVV.....", "...EyyGyyV.E....", "..VV.yyGE.EEE...", ".VVVVgyEEEgE....",
                        "..VVgggEEgg.....", "....ggggggg.....", ".....ggggg......", ".....NNNNN......", "....NRRRRRN.....", "....NNNNNNN.....",
                        ".....NNNNN......", "......NNN.......", "................", "................");
                    return WithOutline(im);
                case "gift_box":
                    im = new Img(16, 16);
                    Rect(im, 2, 5, 12, 3, 0xFFF08FB0); Rect(im, 3, 8, 10, 6, 0xFFE8798A); Rect(im, 7, 5, 2, 9, 0xFFFBC45C);
                    Rect(im, 4, 2, 3, 3, 0xFFFBC45C); Rect(im, 9, 2, 3, 3, 0xFFFBC45C); im[5, 3] = im[10, 3] = 0xFFE59A35;
                    return WithOutline(im);

                case "grilled_mushroom":
                    im = Plate();
                    Rect(im, 2, 8, 12, 1, WoodLight);
                    foreach (int x in new[] { 3, 7, 11 }) { Disc(im, x + 0.5, 7, 2, 2, 0xFFB5623F); Rect(im, x, 8, 1, 2, 0xFFE8D29A); im[x, 6] = 0xFFD98A5C; }
                    return WithOutline(im);
                case "herb_tea":
                    im = new Img(16, 16);
                    Rect(im, 3, 6, 8, 7, 0xFFF1EFE6); Rect(im, 11, 7, 3, 1, 0xFFF1EFE6); Rect(im, 13, 8, 1, 3, 0xFFF1EFE6); Rect(im, 11, 11, 3, 1, 0xFFF1EFE6);
                    Rect(im, 4, 6, 6, 2, 0xFF9CB84A); im[6, 6] = im[7, 6] = 0xFF4C9440; Rect(im, 2, 13, 10, 1, 0xFFD9D6CC);
                    im[5, 3] = im[6, 2] = im[8, 4] = im[9, 3] = 0xB0FFFFFF;
                    return WithOutline(im);
                case "roast_potato":
                    im = Plate();
                    Disc(im, 5.5, 8.5, 3.2, 2.6, 0xFFB07A4A); Disc(im, 10.5, 9, 3.2, 2.6, 0xFF9A6840); Rect(im, 4, 7, 3, 2, 0xFFF6E2A0); Rect(im, 9, 8, 3, 2, 0xFFF6E2A0);
                    return WithOutline(im);
                case "fried_napa":
                    im = Plate();
                    Disc(im, 8, 8.5, 5, 2.8, 0xFF92CF5C); Disc(im, 6.5, 8, 2, 1.4, 0xFFF1EFDA); Disc(im, 10, 9, 2, 1.2, 0xFFF1EFDA); im[5, 9] = im[8, 7] = im[11, 8] = 0xFFD9534F;
                    return WithOutline(im);
                case "grilled_corn":
                    im = Plate();
                    for (int x = 3; x < 13; x++) for (int y = 6; y < 11; y++) if (!((x == 3 || x == 12) && (y == 6 || y == 10))) im[x, y] = (x * 3 + y * 5) % 7 == 0 ? 0xFF8A5A2E : (x + y) % 2 == 0 ? 0xFFF2CB52 : 0xFFE0AE3A;
                    Rect(im, 1, 8, 2, 1, WoodLight); Rect(im, 13, 8, 2, 1, WoodLight);
                    return WithOutline(im);
                case "plain_rice":
                    im = Bowl(0xFFFFFFFF, 0xFFFFFFFF, 0xFFE8E4D8);
                    Disc(im, 8, 5.8, 4.6, 2.6, 0xFFFFFFFF); im[6, 5] = im[9, 4] = im[8, 6] = im[10, 6] = 0xFFDEDACD;
                    return WithOutline(im);
                case "onion_meat":
                    im = Plate();
                    Disc(im, 8, 8.4, 5, 2.8, 0xFFA8562C); Rect(im, 5, 7, 5, 1, 0xFFD98A5C); foreach (int x in new[] { 4, 7, 10 }) Rect(im, x, 8, 2, 1, 0xFF92CF5C);
                    return WithOutline(im);
                case "potato_carrot_soup": return WithOutline(Bowl(0xFFE8B45C, 0xFFF08A35, 0xFFF6E2A0));
                case "pumpkin_cake":
                    im = Plate();
                    for (int i = 0; i < 9; i++) Rect(im, 3 + i, 9 - i / 3 * 1, 1, 3 + i / 3, 0xFFE58A32);
                    Rect(im, 3, 5, 10, 2, 0xFFFFF3D6); Rect(im, 3, 7, 10, 4, 0xFFE58A32); Rect(im, 3, 9, 10, 1, 0xFFFFF3D6); Rect(im, 7, 3, 2, 2, 0xFFD9534F);
                    return WithOutline(im);
                default: return null;
            }
        }

        // ---------- Đồ trang trí và bếp, một ô ----------

        static Img Decor(string id)
        {
            var im = new Img(16, 20);
            switch (id)
            {
                case "stove":
                    Rect(im, 1, 8, 14, 10, Stone); for (int y = 8; y < 18; y += 3) Rect(im, 1, y, 14, 1, StoneDark);
                    Rect(im, 1, 7, 14, 2, StoneLight); Rect(im, 5, 11, 6, 7, 0xFF3A2A35); Rect(im, 6, 14, 4, 4, 0xFFF08A35); Rect(im, 7, 13, 2, 4, 0xFFFBC45C);
                    Rect(im, 4, 3, 8, 4, 0xFF565D68); Rect(im, 3, 3, 10, 1, 0xFF7A8290); im[6, 1] = im[7, 0] = im[9, 1] = im[10, 0] = 0xB0FFFFFF;
                    return im;
                case "flower_pot":
                    Rect(im, 4, 12, 8, 2, 0xFFC9652A); Rect(im, 5, 14, 6, 4, 0xFFB0562A);
                    foreach (var f in new[] { new[] { 4, 7 }, new[] { 8, 5 }, new[] { 11, 8 } })
                        { Rect(im, f[0], f[1], 1, 12 - f[1], 0xFF4C9440); Rect(im, f[0] - 1, f[1], 3, 1, 0xFFF08FB0); Rect(im, f[0], f[1] - 1, 1, 3, 0xFFF08FB0); im[f[0], f[1]] = 0xFFFBC45C; }
                    return im;
                case "paper_lantern":
                    Rect(im, 3, 2, 2, 16, WoodDark); Rect(im, 3, 2, 8, 2, WoodDark); Rect(im, 9, 4, 1, 2, 0xFF3A2A35);
                    Disc(im, 9.5, 9.5, 3.6, 4, 0xFFFFE3A0); Rect(im, 8, 6, 3, 1, 0xFFD9534F); Rect(im, 8, 13, 3, 1, 0xFFD9534F); Rect(im, 9, 8, 1, 4, 0xFFFFFFFF);
                    return im;
                case "garden_seat":
                    Rect(im, 1, 7, 14, 2, WoodLight); Rect(im, 1, 10, 14, 1, Wood); Rect(im, 1, 12, 14, 3, WoodLight); Rect(im, 1, 14, 14, 1, WoodDark);
                    Rect(im, 2, 7, 1, 11, WoodDark); Rect(im, 13, 7, 1, 11, WoodDark);
                    return im;
                case "flower_arch":
                    Rect(im, 1, 5, 2, 13, WoodLight); Rect(im, 13, 5, 2, 13, WoodLight); Rect(im, 1, 3, 14, 2, Wood);
                    for (int i = 0; i < 9; i++)
                    {
                        int x = i < 3 ? 1 : i > 5 ? 13 : 3 + (i - 3) * 3, y = i < 3 ? 14 - i * 4 : i > 5 ? 6 + (i - 6) * 4 : 2;
                        Rect(im, x, y, 3, 2, 0xFF4C9440); im[x + 1, y] = i % 2 == 0 ? 0xFFF08FB0 : 0xFFFFFFFF;
                    }
                    return im;
                case "stone_lantern":
                    Rect(im, 5, 16, 6, 2, StoneDark); Rect(im, 7, 11, 2, 5, Stone); Rect(im, 4, 10, 8, 1, StoneLight); Rect(im, 5, 6, 6, 4, Stone);
                    Rect(im, 6, 7, 4, 2, 0xFFFFE3A0); Rect(im, 3, 4, 10, 2, StoneDark); Rect(im, 5, 3, 6, 1, Stone); im[7, 2] = im[8, 2] = StoneLight;
                    return im;
                case "scarecrow":
                    Rect(im, 7, 8, 2, 11, WoodDark); Rect(im, 1, 9, 14, 1, WoodLight); Rect(im, 4, 9, 8, 6, 0xFF4F7CA8); im[6, 11] = im[9, 13] = 0xFFFBC45C;
                    Disc(im, 8, 6, 3, 3, 0xFFEBD3A0); im[7, 6] = im[9, 6] = 0xFF2E2430; Rect(im, 3, 4, 10, 1, 0xFFDDB04A); Rect(im, 5, 1, 6, 3, 0xFFDDB04A);
                    Rect(im, 0, 10, 1, 2, 0xFFDDB04A); Rect(im, 15, 10, 1, 2, 0xFFDDB04A);
                    return im;
                case "wind_chime":
                    Rect(im, 2, 2, 2, 16, WoodDark); Rect(im, 2, 2, 11, 2, WoodDark); Rect(im, 6, 5, 7, 1, WoodLight);
                    foreach (var t in new[] { new[] { 6, 6 }, new[] { 8, 8 }, new[] { 10, 5 }, new[] { 12, 7 } }) Rect(im, t[0], 6, 1, t[1], 0xFF9AD0E0);
                    im[9, 15] = im[9, 16] = 0xFFFBC45C;
                    return im;
                case "stone_frog":
                    Disc(im, 8, 14, 6, 4.4, Stone); Disc(im, 5, 9, 2.2, 2.2, Stone); Disc(im, 11, 9, 2.2, 2.2, Stone); Rect(im, 4, 8, 2, 2, 0xFF2E2430); Rect(im, 10, 8, 2, 2, 0xFF2E2430);
                    Rect(im, 4, 13, 8, 1, StoneDark); Disc(im, 8, 16, 3, 1.6, StoneLight); im[3, 11] = im[12, 12] = im[6, 11] = 0xFF7DB954;
                    return im;
                case "star_lamp":
                    Rect(im, 7, 10, 2, 8, 0xFF565D68); Rect(im, 5, 17, 6, 1, 0xFF3A3F48);
                    Rect(im, 7, 1, 2, 9, 0xFFFFE07A); Rect(im, 3, 4, 10, 2, 0xFFFFE07A); Rect(im, 5, 3, 6, 5, 0xFFFFE07A); im[4, 8] = im[5, 8] = im[10, 8] = im[11, 8] = 0xFFFFE07A; Rect(im, 7, 4, 2, 2, 0xFFFFFFFF);
                    return im;
                case "little_fountain":
                    Disc(im, 8, 15, 7.4, 3.4, StoneLight); Disc(im, 8, 14.6, 6, 2.2, 0xFF74B3DC); Rect(im, 7, 8, 2, 7, Stone); Disc(im, 8, 8, 4, 1.6, StoneLight); Rect(im, 5, 7, 6, 1, 0xFF9AD0E0);
                    Rect(im, 7, 3, 2, 4, 0xFFD6F0F2); im[5, 4] = im[10, 4] = im[4, 6] = im[11, 6] = 0xFFD6F0F2; Rect(im, 4, 9, 1, 5, 0xFFBFE3F2); Rect(im, 11, 9, 1, 5, 0xFFBFE3F2);
                    return im;
                case "moon_lamp":
                    Rect(im, 7, 11, 2, 7, 0xFF4A3568); Rect(im, 5, 17, 6, 1, 0xFF35264C); Disc(im, 8, 6, 5, 5, 0xFFF6E7A1); Disc(im, 10.4, 4.8, 3.6, 3.8, 0);
                    im[12, 3] = im[13, 8] = 0xFFFFFFFF;
                    return im;
                default: return null;
            }
        }

        // ---------- Sảnh chung ----------

        static Img HallBase()
        {
            var im = new Img(80, 50);
            for (int y = 4; y < 48; y++)
            for (int x = 1; x < 79; x++)
            {
                int row = (y - 4) / 8, gx = (x + row % 2 * 8) % 16;
                im[x, y] = (y - 4) % 8 == 7 || gx == 15 ? StoneDark : (y - 4) % 8 == 0 || gx == 0 ? StoneLight : Stone;
            }
            foreach (int x in new[] { 3, 38, 73 }) foreach (int y in new[] { 1, 40 }) { Rect(im, x, y, 4, 7, Wood); Rect(im, x, y, 4, 1, WoodLight); Rect(im, x + 3, y, 1, 7, WoodDark); }
            return WithOutline(im);
        }

        static Img Hall()
        {
            var im = new Img(80, 78);
            Rect(im, 4, 36, 72, 36, 0xFFE3C48F);
            for (int y = 40; y < 72; y += 6) Rect(im, 4, y, 72, 1, 0xFFC9A56B);
            Rect(im, 2, 72, 76, 4, Stone); for (int x = 2; x < 78; x += 8) Rect(im, x, 72, 1, 4, StoneDark);
            foreach (int x in new[] { 4, 26, 51, 73 }) { Rect(im, x, 36, 3, 36, WoodDark); Rect(im, x, 36, 1, 36, Wood); }
            // cửa đôi
            Rect(im, 31, 46, 18, 26, WoodDark); Rect(im, 32, 47, 7, 25, Wood); Rect(im, 41, 47, 7, 25, Wood); im[37, 60] = im[42, 60] = 0xFFFBC45C;
            Rect(im, 33, 49, 5, 6, 0xFFFFE3A0); Rect(im, 42, 49, 5, 6, 0xFFFFE3A0); Rect(im, 29, 74, 22, 2, StoneLight);
            foreach (int x in new[] { 10, 57 })
            {
                Rect(im, x, 46, 13, 12, WoodDark); Rect(im, x + 1, 47, 11, 10, 0xFFFFE3A0); Rect(im, x + 6, 47, 1, 10, WoodDark); Rect(im, x + 1, 51, 11, 1, WoodDark);
                Rect(im, x - 1, 58, 15, 3, 0xFF875836); for (int i = 0; i < 6; i++) { im[x + i * 2 + 1, 57] = i % 2 == 0 ? 0xFFF08FB0 : 0xFFFBC45C; im[x + i * 2, 58] = 0xFF4C9440; }
            }
            // mái lợp xanh rêu
            for (int y = 6; y < 42; y++)
            {
                int half = Math.Min(39, 20 + (y - 6) * 4 / 5);
                for (int x = 40 - half; x < 40 + half; x++)
                    im[x, y] = y % 6 == 5 ? 0xFF2E5A56 : (x + y / 6 * 4) % 8 == 0 ? 0xFF3A6E68 : x < 40 ? 0xFF5B9A8C : 0xFF4C877B;
            }
            Rect(im, 19, 5, 42, 2, WoodDark);
            Rect(im, 58, 0, 7, 14, StoneDark); Rect(im, 58, 0, 4, 14, Stone);
            Disc(im, 40, 26, 6, 6, WoodDark); Disc(im, 40, 26, 4.6, 4.6, 0xFFFFE3A0); Rect(im, 40, 21, 1, 10, WoodDark); Rect(im, 35, 26, 10, 1, WoodDark);
            return WithOutline(im);
        }

        // Một góc còn xám: chỗ của người chưa kể ra được chuyện của mình
        public static Img GrayCorner(Img src, bool right)
        {
            var gray = src.Gray();
            var im = new Img(src.W, src.H);
            for (int y = 0; y < src.H; y++)
            for (int x = 0; x < src.W; x++)
            {
                int side = right ? src.W - 1 - x : x;
                bool faded = side < src.W / 3 - (src.H - 1 - y) / 6 + (x * 7 + y * 3) % 3;
                im[x, y] = faded ? gray[x, y] : src[x, y];
            }
            return im;
        }

        // Bên trong sảnh, rộng 240 x 135. Sàn bắt đầu ở hàng 84.
        public static Img HallInside(bool grayCorner)
        {
            var im = new Img(240, 135);
            Rect(im, 0, 0, 240, 84, 0xFFC99A62);
            for (int y = 8; y < 84; y += 10) Rect(im, 0, y, 240, 1, 0xFFAE8150);
            Rect(im, 0, 84, 240, 51, 0xFF8E5F3A);
            for (int y = 84; y < 135; y += 8) for (int x = y % 16 * 3; x < 240; x += 48) { Rect(im, x, y, 1, 8, 0xFF7A4F30); Rect(im, 0, y, 240, 1, 0xFF7A4F30); }
            Rect(im, 0, 82, 240, 3, WoodDark);
            foreach (int x in new[] { 0, 76, 158, 234 }) { Rect(im, x, 0, 6, 84, WoodDark); Rect(im, x, 0, 2, 84, Wood); }
            Rect(im, 0, 0, 240, 6, WoodDark);
            foreach (int x in new[] { 22, 182 })          // cửa sổ nhìn ra đêm
            {
                Rect(im, x, 20, 36, 30, WoodDark); Rect(im, x + 2, 22, 32, 26, 0xFF27315A); Rect(im, x + 17, 22, 2, 26, WoodDark); Rect(im, x + 2, 34, 32, 1, WoodDark);
                im[x + 6, 26] = im[x + 12, 30] = im[x + 24, 25] = im[x + 29, 38] = im[x + 9, 41] = 0xFFFFF3C9;
            }
            // lò sưởi
            Rect(im, 98, 34, 44, 50, StoneDark); for (int y = 34; y < 80; y += 7) for (int x = 98 + y % 2 * 5; x < 142; x += 11) Rect(im, x, y + 1, Math.Min(9, 142 - x), 5, Stone);
            Rect(im, 94, 30, 52, 5, Wood); Rect(im, 108, 54, 24, 30, 0xFF2E2430);
            Disc(im, 120, 78, 9, 8, 0xFFF08A35); Disc(im, 120, 76, 5, 9, 0xFFFBC45C); Disc(im, 120, 79, 3, 5, 0xFFFFF3C9); Rect(im, 110, 81, 20, 3, WoodDark);
            foreach (int x in new[] { 60, 176 }) { Rect(im, x, 6, 1, 8, 0xFF3A2A35); Disc(im, x + 0.5, 18, 5, 5, 0xFFFFE3A0); }
            Disc(im, 120, 108, 62, 13, 0xFFB8443F); Disc(im, 120, 108, 57, 11, 0xFFD9714F);
            if (!grayCorner) return im;
            var gray = im.Gray();
            for (int y = 0; y < 135; y++)
            for (int x = 178 + y / 5 + (y * 7) % 4; x < 240; x++) im[x, y] = gray[x, y];
            return im;
        }

        // Bàn dài đặt trước mặt mọi người
        public static Img LongTable()
        {
            var im = new Img(132, 26);
            Rect(im, 1, 6, 130, 8, WoodLight); Rect(im, 1, 13, 130, 4, Wood); Rect(im, 8, 17, 5, 8, WoodDark); Rect(im, 119, 17, 5, 8, WoodDark);
            for (int i = 0; i < 6; i++) { Disc(im, 14 + i * 21, 8, 5, 2.4, 0xFFF1EFE6); Disc(im, 14 + i * 21, 7.6, 3.4, 1.4, i % 2 == 0 ? 0xFFE8B45C : 0xFF92CF5C); }
            Rect(im, 63, 0, 6, 7, 0xFF565D68); Rect(im, 61, 0, 10, 1, 0xFF7A8290);
            return WithOutline(im);
        }

        // Người hái thuốc ngồi cạnh nồi ở bìa rừng
        public static Img Camp(Img person)
        {
            var im = new Img(30, Math.Max(person.H, 24));
            Paste(im, person, 0, im.H - person.H);
            int y = im.H - 13;
            Disc(im, 22, y + 6, 6.5, 5.5, 0xFF3A3F48); Rect(im, 15, 0, 15, y + 3, 0); Rect(im, 15, y + 2, 14, 2, 0xFF565D68);
            Rect(im, 17, y + 2, 10, 1, 0xFFA7D36A); Rect(im, 18, y + 11, 8, 2, 0xFFF08A35); im[20, y - 1] = im[21, y - 3] = im[24, y - 2] = 0xC0D8F0B0;
            AddOutline(im, Outline);
            return im;
        }
    }
}
