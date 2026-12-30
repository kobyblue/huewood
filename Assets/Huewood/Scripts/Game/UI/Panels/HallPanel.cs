using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Buổi tối trong sảnh chung: ngồi cùng mọi người, nói chuyện hoặc rủ chơi cờ
    public class HallPanel : GamePanel
    {
        public override bool HidesHud { get { return true; } }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        // Căn phòng phủ kín màn hình. Góc tường còn xám cho tới khi ai cũng kể xong chuyện của mình.
        public static void DrawRoom(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            float k = Mathf.Max(GuiKit.Width / 240f, GuiKit.Height / 135f), left = (GuiKit.Width - 240f * k) / 2f, top = GuiKit.Height - 135f * k;
            gui.Picture(new Rect(left, top, 240f * k, 135f * k), art.HallInside(!s.Villagers.AllHealed));
            var people = s.Villagers.AtHall.ToList();
            for (int i = 0; i < people.Count; i++) gui.Portrait(SeatOf(i, people.Count), art.Villager(people[i].id, s.Villagers.Wearing(people[i].id))[0, 0]);
            gui.Portrait(new Rect(GuiKit.Width / 2f + 214f, 296f, 52f, 52f), art.Cat[Time.time % 3.4f > 3.2f ? 1 : 0]);
            gui.Picture(new Rect(GuiKit.Width / 2f - 264f, 296f, 528f, 104f), art.LongTable);
        }

        static Rect SeatOf(int i, int count) { return new Rect(GuiKit.Width / 2f - count * 48f + i * 96f + 8f, 196f, 80f, 116f); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            DrawRoom(game, gui, art);
            var people = s.Villagers.AtHall.ToList();
            var bar = new Rect((GuiKit.Width - 620f) / 2f, GuiKit.Height - 122f, 620f, 108f);
            gui.Box(bar);
            GUI.Label(new Rect(bar.x + 18f, bar.y + 10f, 460f, 20f), "Sảnh chung. Ai cũng ở đây.", gui.Bold);
            if (people.Count == 0) GUI.Label(new Rect(bar.x + 18f, bar.y + 42f, 460f, 20f), "Tối nay chưa ai tới.", gui.Text);
            for (int i = 0; i < people.Count; i++)
            {
                float w = 584f / people.Count, x = bar.x + 18f + i * w;
                if (gui.Button(new Rect(x, bar.y + 36f, w - 6f, 28f), people[i].name)) { game.TalkTo(people[i], true); return; }
                if (gui.Button(new Rect(x, bar.y + 68f, w - 6f, 28f), "Chơi cờ")) { game.Ui.Open(new CaroPanel(people[i])); return; }
            }
            if (gui.Button(new Rect(bar.xMax - 122f, bar.y + 6f, 104f, 26f), "Ra ngoài")) game.Ui.Close();
        }
    }
}
