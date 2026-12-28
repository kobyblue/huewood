using UnityEngine;

namespace Huewood.Game
{
    public class SleepPanel : GamePanel
    {
        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var r = gui.Window(380f, 170f, "Ngủ đến sáng mai?");
            GUI.Label(new Rect(r.x + 24f, r.y + 52f, 332f, 48f), "Cây đã tưới sẽ lớn thêm một ngày. Game tự lưu khi bạn ngủ.", gui.Text);
            if (gui.Button(new Rect(r.x + 24f, r.y + 116f, 160f, 36f), "Ngủ")) game.Sleep();
            if (gui.Button(new Rect(r.x + 196f, r.y + 116f, 160f, 36f), "Chưa ngủ")) game.Ui.Close();
        }
    }
}
