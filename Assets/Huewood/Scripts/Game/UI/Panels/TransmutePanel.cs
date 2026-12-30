using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Hazel đổi 10 món thường lấy 1 món hiếm
    public class TransmutePanel : GamePanel
    {
        readonly VillagerDef who;
        string from, to;

        public TransmutePanel(VillagerDef who) { this.who = who; }

        public override void Cancel(GameController game) { game.Ui.Open(new VillagerPanel(who)); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(560f, 330f, who.activeName);
            from = Column(new Rect(r.x + 24f, r.y + 56f, 246f, 200f), "Đưa vào " + VillagerSystem.TransmuteCost, from, true, s, gui, art);
            to = Column(new Rect(r.x + 290f, r.y + 56f, 246f, 200f), "Lấy ra 1", to, false, s, gui, art);
            bool ready = from != null && to != null && s.Inventory.Count(from) >= VillagerSystem.TransmuteCost;
            if (gui.Button(new Rect(r.x + 110f, r.y + 276f, 160f, 36f), "Đổi", ready) && s.Villagers.Transmute(who.id, s.Db.Item(from), s.Db.Item(to))) { game.Ui.Close(); return; }
            if (gui.Button(new Rect(r.x + 290f, r.y + 276f, 160f, 36f), "Thôi")) Cancel(game);
        }

        static string Column(Rect r, string heading, string chosen, bool common, GameSession s, GuiKit gui, ArtLibrary art)
        {
            GUI.Label(new Rect(r.x, r.y, r.width, 20f), heading, gui.Bold);
            float y = r.y + 26f;
            foreach (var item in s.Db.Items.Where(i => common ? i.commonResource : i.rareResource))
            {
                var row = new Rect(r.x, y, r.width, 40f);
                gui.Fill(row, item.id == chosen ? GuiKit.Orange : GuiKit.PaperDark);
                gui.Icon(new Rect(row.x + 6f, row.y + 4f, 32f, 32f), art.Item(item.id));
                GUI.Label(new Rect(row.x + 46f, row.y + 10f, 194f, 20f), item.name + " (có " + s.Inventory.Count(item.id) + ")", gui.Text);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) chosen = item.id;
                y += 44f;
            }
            return chosen;
        }
    }
}
