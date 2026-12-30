using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Nói chuyện với một dân làng: câu trong ngày và kỹ năng
    public class VillagerPanel : GamePanel
    {
        const float Noon = 12f;

        readonly VillagerDef who;

        public VillagerPanel(VillagerDef who) { this.who = who; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            bool home = s.Villagers.HasHome(who.id);
            var r = gui.Window(520f, home ? 336f : 220f, who.name);
            GUI.Label(new Rect(r.x + 296f, r.y + 22f, 200f, 20f), who.title, gui.Count);
            gui.Fill(new Rect(r.x + 24f, r.y + 56f, 96f, 104f), GuiKit.PaperDark);
            gui.Portrait(new Rect(r.x + 30f, r.y + 60f, 84f, 96f), art.Villager(who.id)[0, 0]);
            GUI.Label(new Rect(r.x + 138f, r.y + 62f, 358f, 44f), "\"" + (s.Clock.Hour < Noon ? who.morningLine : who.dayLine) + "\"", gui.Text);
            if (home)
            {
                GUI.Label(new Rect(r.x + 138f, r.y + 112f, 358f, 40f), who.passiveText, gui.Small);
                gui.Fill(new Rect(r.x + 24f, r.y + 176f, 472f, 88f), GuiKit.PaperDark);
                int left = s.Villagers.UsesLeft(who.id);
                GUI.Label(new Rect(r.x + 36f, r.y + 184f, 300f, 20f), who.activeName, gui.Bold);
                GUI.Label(new Rect(r.x + 36f, r.y + 206f, 300f, 36f), who.activeText, gui.Small);
                GUI.Label(new Rect(r.x + 36f, r.y + 242f, 300f, 18f), left > 0 ? "Còn " + left + " lần hôm nay" : "Sáng mai dùng lại được", gui.Small);
                if (gui.Button(new Rect(r.x + 356f, r.y + 202f, 126f, 36f), "Nhờ giúp", left > 0)) game.AskForSkill(who);
            }
            else GUI.Label(new Rect(r.x + 138f, r.y + 112f, 358f, 40f), "Đang đợi một căn nhà. Công thức nhà nhỏ có ở bàn chế tạo.", gui.Small);
            if (gui.Button(new Rect(r.x + 180f, r.y + r.height - 54f, 160f, 36f), "Tạm biệt")) game.Ui.Close();
        }
    }
}
