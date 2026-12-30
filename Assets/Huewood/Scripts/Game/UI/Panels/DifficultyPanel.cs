using System;
using UnityEngine;

namespace Huewood.Game
{
    // Chọn độ khó, lúc bắt đầu chơi hoặc giữa chừng trong phần cài đặt
    public class DifficultyPanel : GamePanel
    {
        readonly GamePanel back;
        readonly Action<string> chosen;
        readonly string current;

        public DifficultyPanel(GamePanel back, string current, Action<string> chosen)
        {
            this.back = back;
            this.current = current;
            this.chosen = chosen;
        }

        public override bool HidesHud { get { return back.HidesHud; } }
        public override void Cancel(GameController game) { game.Ui.Open(back); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (HidesHud) TitlePanel.Background(gui);
            var r = gui.Window(560f, 370f, "Chọn độ khó");
            GUI.Label(new Rect(r.x + 24f, r.y + 46f, 512f, 20f), "Đổi lại lúc nào cũng được, trong phần Cài đặt.", gui.Small);
            var list = game.Session.Db.Difficulties;
            for (int i = 0; i < list.Count; i++)
            {
                var row = new Rect(r.x + 24f, r.y + 76f + i * 76f, 512f, 68f);
                gui.Fill(row, list[i].id == current ? GuiKit.Orange : GuiKit.PaperDark);
                GUI.Label(new Rect(row.x + 14f, row.y + 6f, 350f, 20f), list[i].name, gui.Bold);
                GUI.Label(new Rect(row.x + 14f, row.y + 27f, 366f, 36f), list[i].description, gui.Small);
                if (gui.Button(new Rect(row.x + 394f, row.y + 17f, 106f, 34f), "Chọn " + (i + 1))) { chosen(list[i].id); return; }
            }
            if (gui.Button(new Rect(r.x + 200f, r.y + 314f, 160f, 36f), "Quay lại")) Cancel(game);
        }
    }
}
