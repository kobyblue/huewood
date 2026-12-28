using UnityEngine;

namespace Huewood.Game
{
    // Lời kết khi Rừng Gốc có lại toàn bộ màu
    public class EndingPanel : GamePanel
    {
        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(480f, 236f, s.World.Region.name + " đã có màu trở lại");
            gui.Icon(new Rect(r.x + 24f, r.y + 62f, 80f, 80f), art.Cat[1]);
            GUI.Label(new Rect(r.x + 122f, r.y + 58f, 334f, 104f),
                "\"Khá lắm. Bạn mất " + s.Clock.Day + " ngày và " + s.Color.Harvested + " lần thu hoạch. Nhưng khu rừng còn rộng, " +
                "và sắp có người tới xin ở nhờ đấy.\"", gui.Text);
            if (gui.Button(new Rect(r.x + 150f, r.y + 180f, 180f, 38f), "Chơi tiếp")) game.Ui.Close();
        }
    }
}
