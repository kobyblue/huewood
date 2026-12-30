using System;

namespace Huewood.Game
{
    // Vẻ ngoài của một nhân vật. Hình tạm dùng chung một dáng người, chỉ khác màu, tai và mặt.
    public struct Look
    {
        public uint Hair, Skin, Cloth, Accent;
        public uint Hat;            // 0 = không đội mũ
        public bool PointedEars, WolfEars, Faceless, PointedHat;
    }

    // Hình tạm của người và thú
    public static partial class PixelArt
    {
        public static uint Hex(string rrggbb) { return 0xFF000000u | Convert.ToUInt32(rrggbb, 16); }

        static uint Shade(uint c, double k) { return 0xFF000000u | Rgb(((c >> 16) & 255) * k, ((c >> 8) & 255) * k, (c & 255) * k); }

        public static Img Person(int dir, int frame, Look look)
        {
            var im = Body(dir, frame);
            for (int i = 0; i < im.Px.Length; i++) im.Px[i] = Dress(im.Px[i], look);
            if (look.PointedEars && dir != 1)
            {
                im[dir == 2 ? 4 : 2, 7] = look.Skin;
                im[dir == 2 ? 3 : 1, 6] = look.Skin;
                if (dir == 0) { im[13, 7] = look.Skin; im[14, 6] = look.Skin; }
            }
            if (look.PointedEars)
                for (int y = 8; y < 13; y++) { im[dir == 2 ? 4 : 3, y] = look.Hair; if (dir != 2) im[12, y] = Shade(look.Hair, 0.9); }
            if (look.WolfEars)
                foreach (int x in new[] { 4, 10 })
                {
                    im[x, 1] = im[x + 1, 1] = look.Hair;
                    im[x + (x == 4 ? 0 : 1), 0] = look.Hair;
                }
            return WithOutline(look.Hat == 0 ? im : WithHat(im, look.Hat, look.PointedHat));
        }

        const int HatRoom = 5;   // số hàng thêm phía trên đầu

        static Img WithHat(Img person, uint color, bool pointed)
        {
            var im = new Img(person.W, person.H + HatRoom);
            Paste(im, person, 0, HatRoom);
            uint dark = Shade(color, 0.72);
            if (pointed)
            {
                for (int i = 0; i < 6; i++) Rect(im, 8 - i / 2 - 1, 2 + i, 2 + i / 2 * 2, 1, color);
                im[9, 1] = im[10, 1] = im[10, 2] = color;
                Rect(im, 4, 7, 8, 1, dark);
                Rect(im, 1, 8, 14, 1, color);
            }
            else
            {
                Rect(im, 5, 3, 6, 1, color); Rect(im, 4, 4, 8, 3, color);
                Rect(im, 4, 7, 8, 1, dark);
                im[6, 4] = im[9, 5] = dark;
            }
            return im;
        }

        static uint Dress(uint c, Look look)
        {
            if (c == Pal('h')) return look.Hair;
            if (c == Pal('f')) return look.Skin;
            if (c == Pal('w')) return look.Cloth;
            if (c == Pal('u')) return Shade(look.Cloth, 0.85);
            if (c == Pal('R')) return look.Accent;
            if (c == Pal('r')) return Shade(look.Accent, 0.8);
            if (look.Faceless && (c == Pal('k') || c == Pal('m') || c == Pal('q'))) return look.Skin;
            return c;
        }

        // Finn ngồi trong bẫy: nửa người trên, thêm hàm bẫy ở dưới
        public static Img Trapped(Look look)
        {
            var person = Person(0, 0, look);
            var im = new Img(20, 20);
            for (int y = 0; y < 15; y++) for (int x = 0; x < 16; x++) if (person[x, y] != 0) im[x + 2, y + 1] = person[x, y];
            for (int x = 3; x < 17; x++)
            {
                im[x, 17] = 0xFF8089A0;
                im[x, 18] = 0xFF565D70;
                if (x % 3 == 0) { im[x, 16] = 0xFFE4E8EE; im[x, 15] = 0xFFB4BCC9; }
            }
            return WithOutline(im);
        }

        // Thú nhìn sang phải
        public static Img Animal(string id)
        {
            if (id == "deer") return WithOutline(Art(
                "................d..d....", "..............d.d.d..d..", "..............dd.dd.d...", "...............dddd.....",
                "...............tttt.....", "...............ttktt....", "...............tttttk...", "...............tttNN....",
                "...ttttttttttttttt......", "..NttNtttNttttttt.......", "..NtttttttttNtttt.......", "..ttttNttttttttTt.......",
                "...tttttttttttTT........", "...tNNNNNNNNNtT.........", "...tT..tT.tT..tT........", "...tT..tT.tT..tT........",
                "...tT..tT.tT..tT........", "...tT..tT.tT..tT........", "...xx..xx.xx..xx........", "........................"));
            if (id == "boar") return WithOutline(Art(
                "........................", "........xxxxxxx.........", ".....xxxhhhhhhhxx.......", "....hhhhhhhhhhhhhx.h....",
                "...hhhhhhhhhhhhhhhhhh...", "..hhhhhhhhhhhhhhhhhkhh..", "..hhhhhhhhhhhhhhhhhhhhm.", ".hhhhhhhhhhhhhhhhhhhhmm.",
                "..hhhhhhhhhhhhhhhhWhhh..", "..hhhhhhhhhhhhhhhhhW....", "...hhhhhhhhhhhhhhh......", "...hhh.hhh..hhh.hhh.....",
                "...hh...hh..hh...hh.....", "...xx...xx..xx...xx.....", "........................", "........................"));
            return WithOutline(Art(
                "................", "........w.w.....", "........wm.w....", "........wm.wm...",
                ".........w.wm...", ".........wwww...", ".........wwkww..", "....wwwwwwwwwm..",
                "...wwwwwwwwwww..", "..wwwwwwwwwww...", ".WwwwwuuwwwW....", ".WwwwuwwwwwW....",
                "..wwwuwwwwww....", "...wwwwu.www....", "................", "................"));
        }
    }
}
