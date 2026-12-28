using UnityEngine;

namespace Huewood.Game
{
    // Lời chào của mèo và cách chơi. Chương 1 sẽ thay bằng đoạn mở đầu 21 giờ.
    public class IntroPanel : GamePanel
    {
        static readonly string[,] Controls =
        {
            { "WASD hoặc phím mũi tên", "Đi lại" },
            { "Phím số hoặc lăn chuột", "Chọn nông cụ, hạt giống" },
            { "Chuột trái hoặc phím cách", "Dùng lên ô được khoanh, thu hoạch" },
            { "E", "Nói chuyện với mèo, ngủ dưới Cây Mẹ" },
            { "Esc", "Tạm dừng, chơi lại từ đầu" },
        };

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var r = gui.Window(560f, 400f, "Bạn tỉnh dậy dưới gốc Cây Mẹ");
            gui.Icon(new Rect(r.x + 24f, r.y + 62f, 80f, 80f), art.Cat[0]);
            GUI.Label(new Rect(r.x + 122f, r.y + 58f, 414f, 92f),
                "\"Chào người mới. Khu rừng này mất màu lâu rồi. Trồng cây đi, mỗi lần thu hoạch là một chút màu trở lại. " +
                "Có gì muốn bán thì tìm ta.\"", gui.Text);
            for (int i = 0; i < Controls.GetLength(0); i++)
            {
                float y = r.y + 166f + i * 27f;
                if (i % 2 == 0) gui.Fill(new Rect(r.x + 18f, y - 2f, 524f, 27f), GuiKit.PaperDark);
                GUI.Label(new Rect(r.x + 26f, y, 226f, 23f), Controls[i, 0], gui.Bold);
                GUI.Label(new Rect(r.x + 256f, y, 286f, 23f), Controls[i, 1], gui.Text);
            }
            GUI.Label(new Rect(r.x + 24f, r.y + 312f, 512f, 24f), "Cuốc đất, gieo hạt, tưới mỗi ngày. Mua hạt ở chỗ mèo, ngay cạnh gốc cây.", gui.Small);
            if (gui.Button(new Rect(r.x + 190f, r.y + 344f, 180f, 38f), "Bắt đầu")) game.FinishIntro();
        }

        public override void Cancel(GameController game) { game.FinishIntro(); }
    }
}
