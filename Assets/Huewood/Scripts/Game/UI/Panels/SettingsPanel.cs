using UnityEngine;

namespace Huewood.Game
{
    public class SettingsPanel : GamePanel
    {
        const float RowHeight = 42f;

        readonly GamePanel back;

        public SettingsPanel(GamePanel back) { this.back = back; }

        public override bool HidesHud { get { return back.HidesHud; } }
        public override void Cancel(GameController game) { game.Ui.Open(back); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (HidesHud) TitlePanel.Background(gui);
            bool playing = game.HasStarted;
            var r = gui.Window(440f, playing ? 372f : 330f, "Cài đặt");
            float y = r.y + 58f;

            int step = Slider(r, y, "Âm lượng", GameSettings.Volume, gui);
            if (step != 0) GameSettings.Volume += step * 0.1f;
            step = Slider(r, y += RowHeight, "Nhạc nền", GameSettings.Music, gui);
            if (step != 0) GameSettings.Music += step * 0.1f;

            step = Arrows(r, y += RowHeight, "Độ phân giải", gui);
            GUI.Label(new Rect(r.x + 216f, y + 4f, 158f, 22f), GameSettings.ScreenSize, gui.Center);
            if (step != 0) GameSettings.NextResolution(step);

            if (Choice(r, y += RowHeight, "Toàn màn hình", Screen.fullScreen ? "Đang bật" : "Đang tắt", gui)) Screen.fullScreen = !Screen.fullScreen;
            if (Choice(r, y += RowHeight, "Phím điều khiển", "Xem và đổi", gui)) game.Ui.Open(new KeysPanel(this));
            if (playing)
            {
                var now = game.Session.Difficulty.Current;
                if (Choice(r, y += RowHeight, "Độ khó", now.name, gui))
                    game.Ui.Open(new DifficultyPanel(this, now.id, id => { game.Session.SetDifficulty(id); game.Ui.Open(this); }));
            }
            if (gui.Button(new Rect(r.x + 140f, r.yMax - 52f, 160f, 36f), "Xong")) Cancel(game);
        }

        // Hai nút hai bên. Trả về -1, 0 hoặc 1.
        static int Arrows(Rect r, float y, string label, GuiKit gui, string less = "<", string more = ">")
        {
            GUI.Label(new Rect(r.x + 24f, y + 4f, 146f, 24f), label, gui.Text);
            if (gui.Button(new Rect(r.x + 176f, y, 34f, 30f), less)) return -1;
            return gui.Button(new Rect(r.x + 380f, y, 34f, 30f), more) ? 1 : 0;
        }

        static int Slider(Rect r, float y, string label, float value, GuiKit gui)
        {
            gui.Bar(new Rect(r.x + 216f, y + 4f, 158f, 22f), value, GuiKit.Green, Mathf.RoundToInt(value * 100f) + "%");
            return Arrows(r, y, label, gui, "-", "+");
        }

        static bool Choice(Rect r, float y, string label, string value, GuiKit gui)
        {
            GUI.Label(new Rect(r.x + 24f, y + 4f, 146f, 24f), label, gui.Text);
            return gui.Button(new Rect(r.x + 176f, y, 238f, 30f), value);
        }
    }
}
