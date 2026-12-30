using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public class ShopPanel : GamePanel
    {
        const float ListWidth = 280f, ListHeight = 224f, BuyRow = 74f, SellRow = 53f;

        Vector2 buyScroll, sellScroll;

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(676f, 424f, "Cửa hàng dị giới của mèo");
            GUI.Label(new Rect(r.x + 476f, r.y + 18f, 176f, 26f), s.Inventory.Money.ToString("N0") + " xu", gui.Count);

            GUI.Label(new Rect(r.x + 24f, r.y + 54f, ListWidth, 24f), "Mua", gui.Bold);
            var goods = s.Shop.ForSale.ToList();
            buyScroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 82f, ListWidth + 20f, ListHeight), buyScroll,
                new Rect(0f, 0f, ListWidth, goods.Count * BuyRow));
            for (int i = 0; i < goods.Count; i++) DrawBuyRow(new Rect(0f, i * BuyRow, ListWidth, BuyRow - 6f), goods[i], s, gui, art);
            GUI.EndScrollView();

            GUI.Label(new Rect(r.x + 352f, r.y + 54f, ListWidth, 24f), "Bán cho mèo", gui.Bold);
            var mine = s.Shop.Sellable.ToList();
            sellScroll = GUI.BeginScrollView(new Rect(r.x + 352f, r.y + 82f, ListWidth + 20f, ListHeight), sellScroll,
                new Rect(0f, 0f, ListWidth, mine.Count * SellRow));
            for (int i = 0; i < mine.Count; i++) DrawSellRow(new Rect(0f, i * SellRow, ListWidth, SellRow - 6f), mine[i], s, gui, art);
            GUI.EndScrollView();
            if (mine.Count == 0)
                GUI.Label(new Rect(r.x + 352f, r.y + 86f, ListWidth, 60f), "\"Chưa có gì để bán à? Trồng xong rồi quay lại nhé.\"", gui.Text);

            GUI.Label(new Rect(r.x + 24f, r.y + 322f, 620f, 40f), "Bán quá " + s.Db.Balance.fullPriceLimit +
                " món cùng loại trong ngày thì giá món đó giảm " + (100 - s.Db.Balance.overLimitPercent) + "%.", gui.Small);
            if (gui.Button(new Rect(r.x + 258f, r.y + 372f, 160f, 36f), "Đóng")) game.Ui.Close();
        }

        static void DrawBuyRow(Rect row, ItemDef item, GameSession s, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 6f, row.y + 6f, 32f, 32f), art.Item(item.id));
            GUI.Label(new Rect(row.x + 46f, row.y + 4f, 230f, 20f), item.name + ": " + item.buyPrice + " xu", gui.Bold);
            var crop = s.Db.Crops.FirstOrDefault(c => c.seedItemId == item.id);
            if (crop != null)
                GUI.Label(new Rect(row.x + 46f, row.y + 22f, 230f, 18f),
                    "Lớn " + crop.days + " ngày, thu về " + s.Db.Item(crop.produceItemId).sellPrice * crop.yield + " xu", gui.Small);
            GUI.Label(new Rect(row.x + 46f, row.y + 42f, 86f, 20f), "Đang có " + s.Inventory.Count(item.id), gui.Small);
            if (gui.Button(new Rect(row.x + 134f, row.y + 40f, 66f, 24f), "Mua 1", s.Inventory.Money >= item.buyPrice)) s.Shop.Buy(item, 1);
            if (gui.Button(new Rect(row.x + 206f, row.y + 40f, 66f, 24f), "Mua 5", s.Inventory.Money >= item.buyPrice * 5)) s.Shop.Buy(item, 5);
        }

        static void DrawSellRow(Rect row, ItemDef item, GameSession s, GuiKit gui, ArtLibrary art)
        {
            int have = s.Inventory.Count(item.id);
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 6f, row.y + 7f, 32f, 32f), art.Item(item.id));
            GUI.Label(new Rect(row.x + 46f, row.y + 4f, 110f, 20f), item.name + " x" + have, gui.Bold);
            GUI.Label(new Rect(row.x + 46f, row.y + 24f, 100f, 18f), s.Shop.NextSellPrice(item) + " xu mỗi món", gui.Small);
            if (gui.Button(new Rect(row.x + 144f, row.y + 11f, 48f, 26f), "Bán 1")) s.Shop.Sell(item, 1);
            // Ghi tổng tiền thật nhận được, vì các món vượt giới hạn trong ngày có giá thấp hơn
            string sellAll = "Bán hết\n" + s.Shop.SellValue(item, have).ToString("N0") + " xu";
            if (gui.Button(new Rect(row.x + 196f, row.y + 4f, 80f, 39f), sellAll)) s.Shop.Sell(item, have);
        }
    }
}
