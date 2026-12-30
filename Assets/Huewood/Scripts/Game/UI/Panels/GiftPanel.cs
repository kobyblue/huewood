using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Chọn một món để đưa cho ai đó: quà cho dân làng, hoặc món ăn cho lữ khách đói (who = null)
    public class GiftPanel : GamePanel
    {
        const int Columns = 3;
        const float CellWidth = 178f, CellHeight = 48f;

        readonly VillagerDef who;
        readonly bool insideHall;
        Vector2 scroll;

        public GiftPanel(VillagerDef who, bool insideHall = false)
        {
            this.who = who;
            this.insideHall = insideHall;
        }

        public override void Cancel(GameController game)
        {
            if (who == null) game.Ui.Close();
            else game.Ui.Open(new VillagerPanel(who, insideHall));
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(600f, 370f, who == null ? "Mời lữ khách ăn" : "Tặng quà cho " + who.name);
            var items = s.Db.Items.Where(i => s.Inventory.Count(i.id) > 0 && (who == null ? s.Director.WantsDish(i) : s.Villagers.CanGift(i))).ToList();
            GUI.Label(new Rect(r.x + 24f, r.y + 46f, 552f, 20f), who == null ? "Ba món khác nhau, món nào cũng được. Đã ăn " + s.Story.Count(StoryCounters.TravelerDish) + "/3."
                : "Mỗi ngày một món. Tặng đúng món thích thì thân nhanh hơn nhiều.", gui.Small);
            if (items.Count == 0) GUI.Label(new Rect(r.x + 24f, r.y + 80f, 552f, 60f), who == null ? "Trong túi chưa có món nào mới. Nấu ở bếp lửa rồi mang lại đây." : "Trong túi chưa có gì để tặng. Nông sản, món ăn, đồ nhặt trong rừng và quà mua ở chỗ mèo đều được.", gui.Text);

            int rows = (items.Count + Columns - 1) / Columns;
            scroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 74f, Columns * CellWidth + 18f, 230f), scroll, new Rect(0f, 0f, Columns * CellWidth, rows * CellHeight));
            for (int i = 0; i < items.Count; i++)
            {
                var cell = new Rect(i % Columns * CellWidth, i / Columns * CellHeight, CellWidth - 6f, CellHeight - 6f);
                gui.Fill(cell, GuiKit.PaperDark);
                gui.Icon(new Rect(cell.x + 6f, cell.y + 5f, 32f, 32f), art.Item(items[i].id));
                GUI.Label(new Rect(cell.x + 44f, cell.y + 4f, 126f, 18f), items[i].name, gui.Small);
                GUI.Label(new Rect(cell.x + 44f, cell.y + 21f, 60f, 18f), "x" + s.Inventory.Count(items[i].id), gui.Small);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) { Give(items[i], game); break; }
            }
            GUI.EndScrollView();
            if (gui.Button(new Rect(r.x + 220f, r.y + 318f, 160f, 36f), "Để sau")) Cancel(game);
        }

        void Give(ItemDef item, GameController game)
        {
            var s = game.Session;
            if (who == null) { if (s.Director.ServeDish(item)) game.Ui.Close(); return; }
            bool liked = s.Villagers.Likes(who.id, item);
            if (s.Villagers.Gift(who.id, item)) game.Ui.Open(new VillagerPanel(who, insideHall, liked && !string.IsNullOrEmpty(who.likedLine) ? who.likedLine : "Cho tôi à? Cảm ơn bạn."));
        }
    }
}
