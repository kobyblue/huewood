using System.Collections.Generic;
using UnityEngine;

namespace Huewood.Game
{
    // Màn hình chính
    public class TitlePanel : GamePanel
    {
        readonly Texture2D logo = Resources.Load<Texture2D>("huewood-logo");
        bool confirming;

        public override bool HidesHud { get { return true; } }
        public override bool HoldsMessages { get { return true; } }

        public override void Cancel(GameController game) { confirming = false; }

        public static void Background(GuiKit gui) { gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), new Color(0.08f, 0.094f, 0.122f)); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            Background(gui);
            if (logo != null)
            {
                const float w = 400f;
                GUI.DrawTexture(new Rect((GuiKit.Width - w) / 2f, 40f, w, w * logo.height / logo.width), logo);
            }
            else GUI.Label(new Rect(0f, 160f, GuiKit.Width, 40f), "HUEWOOD: KHU RỪNG VÔ SẮC", gui.Hint);

            if (confirming) DrawConfirm(game, gui);
            else DrawMenu(game, gui);
        }

        void DrawMenu(GameController game, GuiKit gui)
        {
            var labels = new List<string>();
            if (game.HasStarted) labels.Add("Chơi tiếp ngày " + game.Session.Clock.Day);
            labels.AddRange(new[] { "Chơi mới", "Cài đặt", "Thoát" });
            float y = GuiKit.Height - 28f - labels.Count * 44f;
            for (int i = 0; i < labels.Count; i++)
            {
                if (!gui.Button(new Rect(GuiKit.Width / 2f - 110f, y + i * 44f, 220f, 36f), labels[i])) continue;
                switch (i + (game.HasStarted ? 0 : 1))
                {
                    case 0: game.Ui.Close(); break;
                    case 1: if (game.HasStarted) confirming = true; else ChooseDifficulty(game); break;
                    case 2: game.Ui.Open(new SettingsPanel(this)); break;
                    case 3: game.SaveAndQuit(); break;
                }
                return;
            }
        }

        void DrawConfirm(GameController game, GuiKit gui)
        {
            GUI.Label(new Rect(GuiKit.Width / 2f - 260f, GuiKit.Height - 150f, 520f, 24f), "Chơi mới sẽ ghi đè lên bản lưu ngày " + game.Session.Clock.Day + ".", gui.PaleCenter);
            if (gui.Button(new Rect(GuiKit.Width / 2f - 190f, GuiKit.Height - 112f, 180f, 38f), "Vẫn chơi mới")) { confirming = false; ChooseDifficulty(game); }
            else if (gui.Button(new Rect(GuiKit.Width / 2f + 10f, GuiKit.Height - 112f, 180f, 38f), "Quay lại")) confirming = false;
        }

        void ChooseDifficulty(GameController game) { game.Ui.Open(new DifficultyPanel(this, Core.GameDatabase.DefaultDifficulty, game.StartNewGame)); }
    }
}
