using UnityEngine;

namespace Huewood.Game
{
    // Các phím điều khiển. Tự mở một lần khi vào rừng, sau đó xem lại trong bảng tạm dừng.
    public class HelpPanel : GamePanel
    {
        static readonly string[,] Controls =
        {
            { "WASD hoặc phím mũi tên", "Đi lại" },
            { "Phím số hoặc lăn chuột", "Chọn nông cụ, hạt giống, công trình" },
            { "Chuột trái hoặc phím cách", "Dùng lên ô được khoanh, thu hoạch" },
            { "Q", "Đổi dạng nông cụ vạn năng (mức dễ)" },
            { "E", "Nói chuyện, xem, mở rương, ngủ" },
            { "I hoặc Tab", "Túi đồ" },
            { "C", "Chế tạo" },
            { "J", "Sổ nhiệm vụ" },
            { "Esc", "Tạm dừng, cài đặt" },
        };

        readonly GamePanel back;

        public HelpPanel(GamePanel back = null) { this.back = back; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Next) Cancel(game); }

        public override void Cancel(GameController game)
        {
            if (back != null) game.Ui.Open(back);
            else game.Ui.Close();
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var r = gui.Window(560f, 413f, "Cách chơi");
            for (int i = 0; i < Controls.GetLength(0); i++)
            {
                float y = r.y + 58f + i * 27f;
                if (i % 2 == 0) gui.Fill(new Rect(r.x + 18f, y - 2f, 524f, 27f), GuiKit.PaperDark);
                GUI.Label(new Rect(r.x + 26f, y, 226f, 23f), Controls[i, 0], gui.Bold);
                GUI.Label(new Rect(r.x + 256f, y, 286f, 23f), Controls[i, 1], gui.Text);
            }
            GUI.Label(new Rect(r.x + 24f, r.y + 311f, 512f, 36f), "Cuốc đất, gieo hạt, tưới mỗi ngày. Mua hạt ở chỗ mèo, ngay cạnh gốc cây. Ngủ dưới Cây Mẹ để sang ngày mới.", gui.Small);
            if (gui.Button(new Rect(r.x + 190f, r.y + 359f, 180f, 38f), "Hiểu rồi")) Cancel(game);
        }
    }
}
