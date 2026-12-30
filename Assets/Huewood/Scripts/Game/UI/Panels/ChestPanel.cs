using System;
using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public class ChestPanel : GamePanel
    {
        const float ListWidth = 290f, RowHeight = 46f;

        readonly BuildingState chest;
        Vector2 bagScroll, chestScroll;

        public ChestPanel(BuildingState chest) { this.chest = chest; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(690f, 430f, "Rương");
            var mine = s.Inventory.Items.Where(i => s.Db.Item(i.id).category != ItemCategory.Keepsake).ToList();
            bagScroll = DrawList(new Rect(r.x + 24f, r.y + 56f, ListWidth, 300f), bagScroll, "Túi của bạn (" + s.Inventory.UsedSlots + "/" + s.Inventory.Slots + " ô)", mine, "Cất hết", (id, n) => s.Buildings.Store(chest, id, n), s, gui, art);
            chestScroll = DrawList(new Rect(r.x + 356f, r.y + 56f, ListWidth, 300f), chestScroll, "Trong rương (" + s.Buildings.UsedSlots(chest) + "/" + s.Db.Balance.chestSlots + " ô)", chest.items.ToList(), "Lấy hết", (id, n) => s.Buildings.Take(chest, id, n), s, gui, art);
            BuildingPanel.DrawMoveButtons(new Rect(r.x + 24f, r.y + 376f, 300f, 36f), chest, game, gui);
            if (gui.Button(new Rect(r.x + 506f, r.y + 376f, 160f, 36f), "Đóng")) game.Ui.Close();
        }

        // Một cột món đồ có nút chuyển 1 món hoặc tất cả. Tủ đồ ăn của làng cũng dùng cột này.
        public static Vector2 DrawList(Rect r, Vector2 scroll, string heading, List<ItemStack> items, string allLabel, Action<string, int> move, GameSession s, GuiKit gui, ArtLibrary art)
        {
            GUI.Label(new Rect(r.x, r.y, r.width, 22f), heading, gui.Bold);
            if (items.Count == 0) GUI.Label(new Rect(r.x, r.y + 30f, r.width, 24f), "Trống.", gui.Text);
            scroll = GUI.BeginScrollView(new Rect(r.x, r.y + 26f, r.width + 18f, r.height - 26f), scroll, new Rect(0f, 0f, r.width, items.Count * RowHeight));
            for (int i = 0; i < items.Count; i++)
            {
                var row = new Rect(0f, i * RowHeight, r.width, RowHeight - 5f);
                var item = s.Db.Item(items[i].id);
                int count = items[i].count;
                gui.Fill(row, GuiKit.PaperDark);
                gui.Icon(new Rect(row.x + 5f, row.y + 5f, 30f, 30f), art.Item(item.id));
                GUI.Label(new Rect(row.x + 42f, row.y + 2f, 130f, 20f), item.name, gui.Small);
                GUI.Label(new Rect(row.x + 42f, row.y + 20f, 80f, 20f), "x" + count, gui.Bold);
                int amount = gui.Button(new Rect(row.x + 172f, row.y + 6f, 40f, 28f), "1") ? 1 : gui.Button(new Rect(row.x + 216f, row.y + 6f, 68f, 28f), allLabel) ? count : 0;
                if (amount > 0) move(item.id, amount);
            }
            GUI.EndScrollView();
            return scroll;
        }
    }
}
