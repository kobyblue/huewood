using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Túi đồ: xem, sắp xếp, và ngăn riêng cho đồ kỷ niệm
    public class BagPanel : GamePanel
    {
        const int Columns = 6;
        const float Cell = 56f;

        string selected;
        Vector2 scroll;

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Bag || input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(640f, 420f, "Túi đồ");
            GUI.Label(new Rect(r.x + 380f, r.y + 20f, 236f, 22f), s.Inventory.UsedSlots + "/" + s.Inventory.Slots + " ô     " + s.Inventory.Money.ToString("N0") + " xu", gui.Count);

            // Món nhiều hơn một chồng thì chiếm nhiều ô
            int stack = s.Db.Balance.stackSize, cell = 0;
            int rows = (Mathf.Max(s.Inventory.Slots, s.Inventory.UsedSlots) + Columns - 1) / Columns;
            var grid = new Rect(0f, 0f, Columns * Cell, rows * Cell);
            scroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 56f, grid.width + 18f, 3f * Cell + 6f), scroll, grid);
            foreach (var i in s.Inventory.Items.Where(i => s.Db.Item(i.id).category != ItemCategory.Keepsake).ToList())
                for (int left = i.count; left > 0; left -= stack) DrawCell(grid, cell++, i.id, Mathf.Min(left, stack), gui, art);
            for (; cell < s.Inventory.Slots; cell++) DrawCell(grid, cell, null, 0, gui, art);
            GUI.EndScrollView();

            GUI.Label(new Rect(r.x + 24f, r.y + 236f, 340f, 20f), "Đồ kỷ niệm (không chiếm ô, không rơi mất)", gui.Small);
            var kept = s.Inventory.Items.Where(i => s.Db.Item(i.id).category == ItemCategory.Keepsake).ToList();
            for (int i = 0; i < Mathf.Max(kept.Count, Columns); i++)
                DrawCell(new Rect(r.x + 24f + i * Cell, r.y + 258f, Cell - 6f, Cell - 6f), i < kept.Count ? kept[i].id : null, 0, gui, art);

            GUI.Label(new Rect(r.x + 24f, r.y + 326f, 90f, 24f), "Sắp xếp theo", gui.Small);
            if (gui.Button(new Rect(r.x + 112f, r.y + 322f, 74f, 26f), "Loại")) s.Inventory.Sort(BagSort.Kind);
            if (gui.Button(new Rect(r.x + 192f, r.y + 322f, 74f, 26f), "Tên")) s.Inventory.Sort(BagSort.Name);
            if (gui.Button(new Rect(r.x + 272f, r.y + 322f, 74f, 26f), "Số lượng")) s.Inventory.Sort(BagSort.Count);

            DrawDetails(new Rect(r.x + 384f, r.y + 56f, 232f, 296f), s, gui, art);
            if (gui.Button(new Rect(r.x + 240f, r.y + 368f, 160f, 36f), "Đóng")) game.Ui.Close();
        }

        void DrawCell(Rect grid, int index, string id, int count, GuiKit gui, ArtLibrary art)
        {
            DrawCell(new Rect(grid.x + index % Columns * Cell, grid.y + index / Columns * Cell, Cell - 6f, Cell - 6f), id, count, gui, art);
        }

        void DrawCell(Rect r, string id, int count, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(r, id != null && id == selected ? GuiKit.Orange : GuiKit.PaperDark);
            if (id == null) return;
            gui.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), GuiKit.Paper);
            gui.Icon(new Rect(r.x + 9f, r.y + 7f, 32f, 32f), art.Item(id));
            if (count > 0) GUI.Label(new Rect(r.x + 3f, r.y + 30f, r.width - 7f, 18f), count.ToString(), gui.Count);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) selected = id;
        }

        void DrawDetails(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(r, GuiKit.PaperDark);
            if (selected == null || s.Inventory.Count(selected) == 0)
            {
                GUI.Label(new Rect(r.x + 14f, r.y + 12f, r.width - 28f, 60f), "Bấm vào một món để xem.", gui.Text);
                return;
            }
            var item = s.Db.Item(selected);
            gui.Icon(new Rect(r.x + 14f, r.y + 14f, 64f, 64f), art.Item(selected));
            GUI.Label(new Rect(r.x + 14f, r.y + 86f, r.width - 28f, 22f), item.name, gui.Bold);
            GUI.Label(new Rect(r.x + 14f, r.y + 110f, r.width - 28f, 94f), item.description, gui.Text);
            GUI.Label(new Rect(r.x + 14f, r.y + 206f, r.width - 28f, 20f), "Đang có: " + s.Inventory.Count(selected), gui.Small);
            if (item.sellPrice > 0) GUI.Label(new Rect(r.x + 14f, r.y + 224f, r.width - 28f, 20f), "Mèo mua: " + s.Shop.NextSellPrice(item) + " xu", gui.Small);
            if (item.energy > 0 && gui.Button(new Rect(r.x + 14f, r.y + 252f, r.width - 28f, 32f), "Ăn (+" + s.Meals.EnergyOf(item) + " năng lượng)")) s.Meals.Eat(item);
        }
    }
}
