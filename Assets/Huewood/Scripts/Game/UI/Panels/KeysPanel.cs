using UnityEngine;

namespace Huewood.Game
{
    // Đổi phím: bấm vào một việc rồi bấm phím mới
    public class KeysPanel : GamePanel
    {
        const float RowHeight = 38f;

        readonly GamePanel back;
        GameKey? waiting;
        string problem;

        public KeysPanel(GamePanel back) { this.back = back; }

        public override bool HidesHud { get { return back.HidesHud; } }

        public override void Cancel(GameController game)
        {
            if (waiting != null) waiting = null;
            else game.Ui.Open(back);
        }

        public override void Update(GameController game, PlayerInput input, float dt)
        {
            if (waiting == null) return;
            var key = input.AnyKey;
            if (key == KeyCode.None) return;
            problem = KeyMap.Set(waiting.Value, key) ? null : "Phím này đã có việc cố định, chọn phím khác nhé.";
            if (problem == null) waiting = null;
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (HidesHud) TitlePanel.Background(gui);
            var r = gui.Window(640f, 390f, "Phím điều khiển");
            string note = problem ?? (waiting != null ? "Bấm phím mới cho \"" + KeyMap.ActionName(waiting.Value) + "\". Esc để thôi." : "Bấm vào một phím để đổi. Trùng phím thì hai việc đổi chỗ cho nhau.");
            GUI.Label(new Rect(r.x + 24f, r.y + 46f, 592f, 20f), note, problem != null ? gui.Warning : gui.Small);
            for (int i = 0; i < KeyMap.All.Length; i++)
            {
                var key = KeyMap.All[i];
                float x = r.x + 24f + i % 2 * 300f, y = r.y + 74f + i / 2 * RowHeight;
                GUI.Label(new Rect(x, y + 6f, 150f, 22f), KeyMap.ActionName(key), gui.Text);
                if (gui.Button(new Rect(x + 154f, y, 130f, 32f), waiting == key ? "..." : KeyMap.Name(key))) { waiting = key; problem = null; }
            }
            GUI.Label(new Rect(r.x + 24f, r.y + 306f, 592f, 20f), "Mũi tên, phím số, Tab, Enter và Esc giữ nguyên.", gui.Small);
            if (gui.Button(new Rect(r.x + 24f, r.y + 336f, 180f, 36f), "Về mặc định")) { KeyMap.Reset(); waiting = null; problem = null; }
            if (gui.Button(new Rect(r.x + 456f, r.y + 336f, 160f, 36f), "Xong")) game.Ui.Open(back);
        }
    }
}
