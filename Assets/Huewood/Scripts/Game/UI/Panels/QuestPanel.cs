using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public class QuestPanel : GamePanel
    {
        const float RowWidth = 526f;

        Vector2 scroll;
        bool showDone;

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Quests || input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var quests = game.Session.Quests;
            var r = gui.Window(600f, 440f, "Sổ nhiệm vụ");
            var list = (showDone ? quests.Finished : quests.Active).OrderBy(q => q.order).ToList();
            if (gui.Button(new Rect(r.x + 336f, r.y + 14f, 114f, 28f), "Đang làm", showDone)) showDone = false;
            if (gui.Button(new Rect(r.x + 456f, r.y + 14f, 120f, 28f), "Đã xong", !showDone)) showDone = true;
            if (list.Count == 0) GUI.Label(new Rect(r.x + 24f, r.y + 64f, 540f, 48f), showDone ? "Chưa xong nhiệm vụ nào." : "Hiện chưa có việc gì. Nghỉ một lát cũng được.", gui.Text);

            scroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 56f, RowWidth + 24f, 316f), scroll, new Rect(0f, 0f, RowWidth, list.Sum(q => HeightOf(q) + 8f)));
            float y = 0f;
            foreach (var q in list)
            {
                var row = new Rect(0f, y, RowWidth, HeightOf(q));
                y += row.height + 8f;
                gui.Fill(row, GuiKit.PaperDark);
                if (!q.side) gui.Fill(new Rect(row.x, row.y, 5f, row.height), GuiKit.Orange);
                GUI.Label(new Rect(row.x + 16f, row.y + 5f, 380f, 20f), q.name, gui.Bold);
                GUI.Label(new Rect(row.x + 396f, row.y + 6f, 118f, 18f), q.side ? "Việc phụ" : "Cốt truyện", gui.Center);
                for (int i = 0; i < q.objectives.Length; i++)
                {
                    var o = q.objectives[i];
                    bool met = showDone || quests.IsMet(o);
                    var box = new Rect(row.x + 18f, row.y + 31f + i * 22f, 13f, 13f);
                    gui.Fill(box, GuiKit.Ink);
                    gui.Fill(new Rect(box.x + 2f, box.y + 2f, 9f, 9f), met ? GuiKit.Green : GuiKit.Paper);
                    GUI.Label(new Rect(row.x + 40f, row.y + 28f + i * 22f, 470f, 20f), o.text + (o.count > 1 && !showDone ? "  " + quests.Progress(o) + "/" + o.count : ""), gui.Text);
                }
                if (!string.IsNullOrEmpty(q.rewardText)) GUI.Label(new Rect(row.x + 18f, row.y + 30f + q.objectives.Length * 22f, 490f, 18f), "Thưởng: " + q.rewardText, gui.Small);
            }
            GUI.EndScrollView();
            if (gui.Button(new Rect(r.x + 220f, r.y + 388f, 160f, 36f), "Đóng")) game.Ui.Close();
        }

        static float HeightOf(QuestDef q) { return 34f + q.objectives.Length * 22f + (string.IsNullOrEmpty(q.rewardText) ? 0f : 20f); }
    }
}
