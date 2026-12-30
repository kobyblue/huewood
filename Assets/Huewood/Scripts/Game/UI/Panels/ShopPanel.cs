using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Cửa hàng của mèo: mua bán, đơn hằng tuần và vé may mắn
    public class ShopPanel : GamePanel
    {
        const float ListWidth = 280f, ListHeight = 224f, BuyRow = 74f, SellRow = 53f;

        static readonly Color[] TierColors = { new Color(0.62f, 0.60f, 0.62f), new Color(0.36f, 0.60f, 0.86f), new Color(0.72f, 0.45f, 0.86f) };

        int tab;                  // 0 mua bán, 1 đơn tuần, 2 vé may mắn
        Vector2 buyScroll, sellScroll, shardScroll;
        GachaResult drawn;        // món vừa quay được

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            bool tabs = s.Story.Has(StoryFlags.ChapterOneDone);
            var r = gui.Window(676f, tabs ? 456f : 424f, "Cửa hàng dị giới của mèo");
            GUI.Label(new Rect(r.x + 476f, r.y + 18f, 176f, 26f), s.Inventory.Money.ToString("N0") + " xu", gui.Count);
            if (tabs)
            {
                if (gui.Button(new Rect(r.x + 24f, r.y + 50f, 150f, 28f), "Mua bán", tab != 0)) tab = 0;
                if (gui.Button(new Rect(r.x + 180f, r.y + 50f, 150f, 28f), "Đơn hằng tuần", tab != 1)) tab = 1;
                if (s.Gacha.IsOpen && gui.Button(new Rect(r.x + 336f, r.y + 50f, 190f, 28f), "Vé may mắn (" + s.Gacha.Tickets + " vé)", tab != 2)) tab = 2;
            }
            var body = new Rect(r.x, r.y + (tabs ? 32f : 0f), r.width, 424f);
            if (tab == 1) DrawOrders(body, s, gui, art);
            else if (tab == 2) DrawTickets(body, s, gui, art);
            else DrawTrade(body, s, gui, art);
            if (gui.Button(new Rect(r.x + 258f, r.yMax - 50f, 160f, 36f), "Đóng")) game.Ui.Close();
        }

        // ---------- Mua bán ----------

        void DrawTrade(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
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
                " món cùng loại trong ngày thì giá món đó giảm " + (100 - s.Db.Balance.overLimitPercent) + "%. Hạt giống đổi theo mùa.", gui.Small);
        }

        static void DrawBuyRow(Rect row, ItemDef item, GameSession s, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 6f, row.y + 6f, 32f, 32f), art.Item(item.id));
            GUI.Label(new Rect(row.x + 46f, row.y + 4f, 230f, 20f), item.name + ": " + item.buyPrice + " xu", gui.Bold);
            var crop = s.Db.Crops.FirstOrDefault(c => c.seedItemId == item.id);
            string note = "";
            if (crop != null)
                note = "Lớn " + crop.days + " ngày, " + (crop.regrowDays > 0 ? "rồi " + crop.regrowDays + " ngày/lần, " : "") + "thu " + s.Db.Item(crop.produceItemId).sellPrice * crop.yield + " xu";
            else if (item.category == ItemCategory.Blueprint) note = "Mở công thức mới ở bàn chế tạo";
            else if (item.category == ItemCategory.Building) note = "Đồ trang trí";
            else if (item.category == ItemCategory.Gift) note = "Quà tặng dân làng";
            GUI.Label(new Rect(row.x + 46f, row.y + 22f, 232f, 18f), note, gui.Small);
            if (item.category == ItemCategory.Blueprint)
            {
                if (gui.Button(new Rect(row.x + 134f, row.y + 40f, 138f, 24f), "Mua bản vẽ", s.Inventory.Money >= item.buyPrice)) s.Shop.Buy(item, 1);
                return;
            }
            GUI.Label(new Rect(row.x + 46f, row.y + 42f, 86f, 20f), "Đang có " + s.Inventory.Count(item.id), gui.Small);
            if (gui.Button(new Rect(row.x + 134f, row.y + 40f, 66f, 24f), "Mua 1", s.Inventory.Money >= item.buyPrice)) s.Shop.Buy(item, 1);
            if (gui.Button(new Rect(row.x + 206f, row.y + 40f, 66f, 24f), "Mua 5", s.Inventory.Money >= item.buyPrice * 5)) s.Shop.Buy(item, 5);
        }

        static void DrawSellRow(Rect row, ItemDef item, GameSession s, GuiKit gui, ArtLibrary art)
        {
            int have = s.Inventory.Count(item.id);
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 6f, row.y + 7f, 32f, 32f), art.Item(item.id));
            GUI.Label(new Rect(row.x + 46f, row.y + 4f, 98f, 20f), item.name, gui.Small);
            GUI.Label(new Rect(row.x + 46f, row.y + 24f, 98f, 18f), "x" + have + ",  " + s.Shop.NextSellPrice(item) + " xu", gui.Small);
            if (gui.Button(new Rect(row.x + 144f, row.y + 11f, 48f, 26f), "Bán 1")) s.Shop.Sell(item, 1);
            // Ghi tổng tiền thật nhận được, vì các món vượt giới hạn trong ngày có giá thấp hơn
            string sellAll = "Bán hết\n" + s.Shop.SellValue(item, have).ToString("N0") + " xu";
            if (gui.Button(new Rect(row.x + 196f, row.y + 4f, 80f, 39f), sellAll)) s.Shop.Sell(item, have);
        }

        // ---------- Đơn hằng tuần ----------

        static void DrawOrders(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
            var lines = s.Orders.Current;
            GUI.Label(new Rect(r.x + 24f, r.y + 58f, 620f, 24f), lines.Count == 0 ? "\"Đầu tuần tới ta sẽ có đơn. Đừng đứng đây đợi, đi trồng gì đó đi.\""
                : "Trả gấp đôi giá thường. Còn " + s.Orders.DaysLeft + " ngày, bỏ qua cũng không sao.", gui.Text);
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var item = s.Db.Item(line.id);
                int have = s.Inventory.Count(line.id);
                var row = new Rect(r.x + 24f, r.y + 92f + i * 78f, 628f, 70f);
                gui.Fill(row, GuiKit.PaperDark);
                gui.Icon(new Rect(row.x + 12f, row.y + 11f, 48f, 48f), art.Item(line.id));
                GUI.Label(new Rect(row.x + 76f, row.y + 12f, 300f, 22f), line.count + " " + item.name.ToLower(), gui.Bold);
                GUI.Label(new Rect(row.x + 76f, row.y + 37f, 330f, 20f), "Đang có " + have + ". Trả " + s.Orders.Pay(line).ToString("N0") + " xu.", gui.Small);
                if (line.done) GUI.Label(new Rect(row.x + 486f, row.y + 17f, 130f, 36f), "Đã giao", gui.Center);
                else if (gui.Button(new Rect(row.x + 486f, row.y + 17f, 130f, 36f), "Giao hàng", have >= line.count)) s.Orders.Deliver(line);
            }
        }

        // ---------- Vé may mắn ----------

        void DrawTickets(Rect r, GameSession s, GuiKit gui, ArtLibrary art)
        {
            var b = s.Db.Balance;
            var left = new Rect(r.x + 24f, r.y + 58f, 300f, 300f);
            GUI.Label(new Rect(left.x, left.y, left.width, 22f), "Rút một vé", gui.Bold);
            var show = new Rect(left.x, left.y + 26f, left.width, 128f);
            gui.Fill(show, drawn == null ? GuiKit.PaperDark : TierColors[(int)drawn.Reward.tier]);
            gui.Fill(new Rect(show.x + 5f, show.y + 5f, show.width - 10f, show.height - 10f), GuiKit.Paper);
            if (drawn == null) GUI.Label(new Rect(show.x + 16f, show.y + 40f, show.width - 32f, 50f), "\"Rút đi. Ta không nhìn đâu. Ta nhìn đấy.\"", gui.Toast);
            else
            {
                var costume = s.Db.Costume(drawn.Reward.costumeId);
                var icon = new Rect(show.x + show.width / 2f - 32f, show.y + 12f, 64f, 64f);
                if (costume != null) gui.Portrait(icon, art.Villager(costume.villagerId, costume.id)[0, 0]);
                else gui.Icon(icon, art.Item(drawn.ItemId ?? drawn.Reward.itemId));
                GUI.Label(new Rect(show.x + 10f, show.y + 80f, show.width - 20f, 42f), TierName(drawn.Reward.tier) + ": " + drawn.Text, gui.Toast);
            }
            if (gui.Button(new Rect(left.x, left.y + 162f, 146f, 34f), "Rút 1 vé", s.Gacha.Tickets > 0)) drawn = s.Gacha.Draw();
            if (gui.Button(new Rect(left.x + 154f, left.y + 162f, 146f, 34f), "Mua vé, " + b.ticketPrice + " xu", s.Inventory.Money >= b.ticketPrice)) s.Gacha.BuyTicket();
            GUI.Label(new Rect(left.x, left.y + 204f, left.width, 84f), "Tỉ lệ: thường " + (100 - b.rarePercent - b.epicPercent) + "%, hiếm " + b.rarePercent + "%, sử thi " + b.epicPercent + "%.\nChắc chắn có sử thi trong " + s.Gacha.EpicIn +
                " lượt tới.\nVé chỉ mua bằng xu trong game.\nĐồ trang trí, trang phục trùng đổi thành mảnh sao.", gui.Small);

            GUI.Label(new Rect(r.x + 352f, r.y + 58f, 300f, 22f), "Đổi mảnh sao (có " + s.Gacha.Shards + ")", gui.Bold);
            var list = s.Gacha.Exchangeable.ToList();
            shardScroll = GUI.BeginScrollView(new Rect(r.x + 352f, r.y + 84f, 300f, 270f), shardScroll, new Rect(0f, 0f, ListWidth, list.Count * 48f));
            for (int i = 0; i < list.Count; i++)
            {
                var row = new Rect(0f, i * 48f, ListWidth, 42f);
                var costume = s.Db.Costume(list[i].costumeId);
                gui.Fill(row, GuiKit.PaperDark);
                gui.Fill(new Rect(row.x, row.y, 4f, row.height), TierColors[(int)list[i].tier]);
                if (costume != null) gui.Portrait(new Rect(row.x + 8f, row.y + 3f, 34f, 36f), art.Villager(costume.villagerId, costume.id)[0, 0]);
                else gui.Icon(new Rect(row.x + 9f, row.y + 5f, 32f, 32f), art.Item(list[i].itemId));
                GUI.Label(new Rect(row.x + 48f, row.y + 5f, 138f, 34f), s.Gacha.NameOf(list[i]), gui.Small);
                if (s.Gacha.IsOwned(list[i])) GUI.Label(new Rect(row.x + 188f, row.y + 7f, 86f, 28f), "Đã có", gui.Center);
                else if (gui.Button(new Rect(row.x + 188f, row.y + 7f, 86f, 28f), b.shardsPerPick + " mảnh", s.Gacha.Shards >= b.shardsPerPick)) s.Gacha.Exchange(list[i]);
            }
            GUI.EndScrollView();
        }

        static string TierName(GachaTier tier) { return tier == GachaTier.Epic ? "Sử thi" : tier == GachaTier.Rare ? "Hiếm" : "Thường"; }
    }
}
