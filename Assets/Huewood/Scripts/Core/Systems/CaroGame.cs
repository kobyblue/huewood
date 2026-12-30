using System;

namespace Huewood.Core
{
    // Cờ ca rô: ai có từ 5 quân liền nhau trước thì thắng. Người chơi đi trước.
    public class CaroGame
    {
        public const int Size = 13, Need = 5;
        public const int Empty = 0, Player = 1, Villager = 2;

        static readonly int[,] Lines = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };

        readonly int[] cells = new int[Size * Size];
        readonly Random rng;

        public int Turn { get; private set; }
        public int Winner { get; private set; }       // Empty = chưa ai thắng
        public int Moves { get; private set; }
        public int LastX { get; private set; }
        public int LastY { get; private set; }
        public bool Over { get { return Winner != Empty || Moves == cells.Length; } }

        public CaroGame(Random rng)
        {
            this.rng = rng;
            Turn = Player;
            LastX = LastY = -1;
        }

        static bool Inside(int x, int y) { return x >= 0 && y >= 0 && x < Size && y < Size; }

        public int At(int x, int y) { return Inside(x, y) ? cells[y * Size + x] : -1; }

        // false = nước đi không hợp lệ
        public bool Play(int x, int y)
        {
            if (Over || At(x, y) != Empty) return false;
            cells[y * Size + x] = Turn;
            LastX = x;
            LastY = y;
            Moves++;
            if (BestLine(x, y, Turn) >= Need) Winner = Turn;
            Turn = Player + Villager - Turn;
            return true;
        }

        // Ô này có nằm trong hàng thắng không, để tô màu
        public bool IsWinning(int x, int y) { return Winner != Empty && At(x, y) == Winner && BestLine(x, y, Winner) >= Need; }

        int Run(int x, int y, int dx, int dy, int who)
        {
            int n = 0;
            while (At(x + dx * (n + 1), y + dy * (n + 1)) == who) n++;
            return n;
        }

        // Hàng dài nhất đi qua ô (x, y) nếu ô đó là quân của who
        int BestLine(int x, int y, int who)
        {
            int best = 0;
            for (int d = 0; d < 4; d++) best = Math.Max(best, 1 + Run(x, y, Lines[d, 0], Lines[d, 1], who) + Run(x, y, -Lines[d, 0], -Lines[d, 1], who));
            return best;
        }

        // ---------- Máy đi ----------

        // Đi một nước cho dân làng. Biết chặn và biết thắng, nhưng không tính trước nhiều nước.
        public bool VillagerMove()
        {
            if (Over || Turn != Villager) return false;
            int bestX = Size / 2, bestY = Size / 2;
            double best = -1;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                if (At(x, y) != Empty) continue;
                double score = Value(x, y, Villager) * 1.1 + Value(x, y, Player) + rng.NextDouble() * 6;
                score -= (Math.Abs(x - Size / 2) + Math.Abs(y - Size / 2)) * 0.1;
                if (score <= best) continue;
                best = score;
                bestX = x;
                bestY = y;
            }
            return Play(bestX, bestY);
        }

        // Giá trị của ô này đối với who: hàng dài hơn và còn trống hai đầu thì đáng hơn nhiều
        double Value(int x, int y, int who)
        {
            double sum = 0;
            for (int d = 0; d < 4; d++)
            {
                int dx = Lines[d, 0], dy = Lines[d, 1];
                int a = Run(x, y, dx, dy, who), b = Run(x, y, -dx, -dy, who), length = 1 + a + b;
                int open = (At(x + dx * (a + 1), y + dy * (a + 1)) == Empty ? 1 : 0) + (At(x - dx * (b + 1), y - dy * (b + 1)) == Empty ? 1 : 0);
                if (length >= Need) sum += 100000;
                else if (open > 0) sum += length == 4 ? (open == 2 ? 8000 : 900) : length == 3 ? (open == 2 ? 700 : 60) : length == 2 ? (open == 2 ? 40 : 8) : open;
            }
            return sum;
        }
    }
}
