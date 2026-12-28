using UnityEngine;

namespace Huewood.Game
{
    public class PausePanel : GamePanel
    {
        bool confirmingNewGame;

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var r = gui.Window(340f, confirmingNewGame ? 224f : 208f, "Tạm dừng");
            if (confirmingNewGame)
            {
                GUI.Label(new Rect(r.x + 24f, r.y + 56f, 292f, 50f), "Chơi lại từ đầu sẽ xóa bản lưu hiện tại.", gui.Text);
                if (gui.Button(new Rect(r.x + 24f, r.y + 120f, 292f, 36f), "Xóa và chơi lại")) game.StartNewGame();
                if (gui.Button(new Rect(r.x + 24f, r.y + 164f, 292f, 36f), "Quay lại")) confirmingNewGame = false;
                return;
            }
            if (gui.Button(new Rect(r.x + 24f, r.y + 60f, 292f, 36f), "Chơi tiếp")) game.Ui.Close();
            if (gui.Button(new Rect(r.x + 24f, r.y + 104f, 292f, 36f), "Chơi lại từ đầu")) confirmingNewGame = true;
            if (gui.Button(new Rect(r.x + 24f, r.y + 148f, 292f, 36f), "Lưu và thoát")) game.SaveAndQuit();
        }
    }
}
