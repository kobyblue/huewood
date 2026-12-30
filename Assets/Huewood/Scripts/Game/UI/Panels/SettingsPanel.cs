using UnityEngine;

namespace Huewood.Game
{
    public class SettingsPanel : GamePanel
    {
        readonly GamePanel back;

        public SettingsPanel(GamePanel back) { this.back = back; }

        public override bool HidesHud { get { return back.HidesHud; } }
        public override void Cancel(GameController game) { game.Ui.Open(back); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (HidesHud) TitlePanel.Background(gui);
            bool playing = game.HasStarted;
            var r = gui.Window(420f, playing ? 270f : 224f, "Cài đặt");

            GUI.Label(new Rect(r.x + 24f, r.y + 66f, 120f, 24f), "Âm lượng", gui.Text);
            if (gui.Button(new Rect(r.x + 176f, r.y + 62f, 34f, 30f), "-")) GameSettings.Volume -= 0.1f;
            gui.Bar(new Rect(r.x + 216f, r.y + 66f, 138f, 22f), GameSettings.Volume, GuiKit.Green, Mathf.RoundToInt(GameSettings.Volume * 100f) + "%");
            if (gui.Button(new Rect(r.x + 360f, r.y + 62f, 34f, 30f), "+")) GameSettings.Volume += 0.1f;

            GUI.Label(new Rect(r.x + 24f, r.y + 112f, 140f, 24f), "Toàn màn hình", gui.Text);
            if (gui.Button(new Rect(r.x + 176f, r.y + 108f, 218f, 30f), Screen.fullScreen ? "Đang bật" : "Đang tắt")) Screen.fullScreen = !Screen.fullScreen;

            if (playing)
            {
                var now = game.Session.Difficulty.Current;
                GUI.Label(new Rect(r.x + 24f, r.y + 158f, 140f, 24f), "Độ khó", gui.Text);
                if (gui.Button(new Rect(r.x + 176f, r.y + 154f, 218f, 30f), now.name))
                    game.Ui.Open(new DifficultyPanel(this, now.id, id => { game.Session.SetDifficulty(id); game.Ui.Open(this); }));
            }
            if (gui.Button(new Rect(r.x + 130f, r.y + r.height - 54f, 160f, 36f), "Xong")) Cancel(game);
        }
    }
}
