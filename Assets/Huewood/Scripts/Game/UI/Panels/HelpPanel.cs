using UnityEngine;

namespace Huewood.Game
{
    // Các phím điều khiển. Tự mở một lần khi vào rừng, sau đó xem lại trong bảng tạm dừng.
    public class HelpPanel : GamePanel
    {
        static string K(GameKey key) { return KeyMap.Name(key); }

        static string[,] Controls { get { return new[,]
        {
            { K(GameKey.Up) + ", " + K(GameKey.Left) + ", " + K(GameKey.Down) + ", " + K(GameKey.Right) + " hoặc mũi tên", "Đi lại" },
            { "Phím số hoặc lăn chuột", "Chọn nông cụ, hạt giống, công trình" },
            { "Chuột trái hoặc " + K(GameKey.Use).ToLower(), "Dùng lên ô được khoanh, thu hoạch, hái" },
            { K(GameKey.Form), "Đổi dạng nông cụ vạn năng (mức dễ)" },
            { K(GameKey.Interact), "Nói chuyện, xem, mở rương, nấu ăn, ngủ" },
            { K(GameKey.Bag) + " hoặc Tab", "Túi đồ, ăn món đã nấu" },
            { K(GameKey.Craft), "Chế tạo, xem món ăn" },
            { K(GameKey.Quests), "Sổ nhiệm vụ" },
            { K(GameKey.Village), "Sổ làng: giao việc, tủ đồ ăn (từ chương 2)" },
            { "Esc", "Tạm dừng, cài đặt" },
        }; } }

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
            var r = gui.Window(620f, 440f, "Cách chơi");
            var controls = Controls;
            for (int i = 0; i < controls.GetLength(0); i++)
            {
                float y = r.y + 58f + i * 27f;
                if (i % 2 == 0) gui.Fill(new Rect(r.x + 18f, y - 2f, 584f, 27f), GuiKit.PaperDark);
                GUI.Label(new Rect(r.x + 26f, y, 226f, 23f), controls[i, 0], gui.Bold);
                GUI.Label(new Rect(r.x + 256f, y, 346f, 23f), controls[i, 1], gui.Text);
            }
            GUI.Label(new Rect(r.x + 24f, r.y + 338f, 572f, 36f), "Cuốc đất, gieo hạt, tưới mỗi ngày. Mua hạt ở chỗ mèo, ngay cạnh gốc cây. Ngủ dưới Cây Mẹ để sang ngày mới.", gui.Small);
            if (gui.Button(new Rect(r.x + 220f, r.y + 386f, 180f, 38f), "Hiểu rồi")) Cancel(game);
        }
    }
}
