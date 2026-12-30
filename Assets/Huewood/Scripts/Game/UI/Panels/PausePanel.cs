using UnityEngine;

namespace Huewood.Game
{
    public class PausePanel : GamePanel
    {
        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var r = gui.Window(340f, 338f, "Tạm dừng");
            string[] labels = { "Chơi tiếp", "Sổ nhiệm vụ", "Cách chơi", "Cài đặt", "Về màn hình chính", "Lưu và thoát" };
            for (int i = 0; i < labels.Length; i++)
            {
                if (!gui.Button(new Rect(r.x + 24f, r.y + 58f + i * 44f, 292f, 36f), labels[i])) continue;
                switch (i)
                {
                    case 0: game.Ui.Close(); break;
                    case 1: game.Ui.Open(new QuestPanel()); break;
                    case 2: game.Ui.Open(new HelpPanel(this)); break;
                    case 3: game.Ui.Open(new SettingsPanel(this)); break;
                    case 4: game.Save(); game.Ui.Open(new TitlePanel()); break;
                    case 5: game.SaveAndQuit(); break;
                }
                return;
            }
        }
    }
}
