using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Phần giao diện luôn hiện: ngày giờ, tiền, năng lượng, tiến độ màu, thanh công cụ, lời nhắn
    public class Hud
    {
        const float SlotSize = 50f;

        readonly GameController game;
        readonly GuiKit gui;
        readonly ArtLibrary art;
        string message = "";
        float messageUntil;

        public Hud(GameController game, GuiKit gui, ArtLibrary art)
        {
            this.game = game;
            this.gui = gui;
            this.art = art;
        }

        public void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.time + Mathf.Clamp(text.Length * 0.06f, 1.4f, 4.5f);
        }

        // mouse: tọa độ màn hình của Unity, gốc ở góc dưới bên trái
        public bool IsOverToolbar(Vector2 mouse)
        {
            return ToolbarRect().Contains(new Vector2(mouse.x, Screen.height - mouse.y) / GuiKit.Scale);
        }

        Rect ToolbarRect()
        {
            float w = game.Session.Toolbar.Count * SlotSize + 10f;
            return new Rect((GuiKit.Width - w) / 2f, GuiKit.Height - 66f, w, 58f);
        }

        public void Draw()
        {
            DrawStatus();
            DrawColorProgress();
            DrawToolbar();
            if (!game.Ui.IsOpen) DrawHint();
            DrawMessage();
        }

        void DrawStatus()
        {
            var s = game.Session;
            var r = new Rect(12f, 12f, 196f, 84f);
            gui.Box(r);
            int minutes = (int)s.Clock.Minutes / 10 * 10;
            GUI.Label(new Rect(r.x + 12f, r.y + 7f, 100f, 22f), "Ngày " + s.Clock.Day, gui.Bold);
            GUI.Label(new Rect(r.x + 112f, r.y + 7f, 72f, 22f), (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00"), gui.Bold);
            GUI.Label(new Rect(r.x + 12f, r.y + 29f, 172f, 22f), s.Inventory.Money.ToString("N0") + " xu", gui.Text);
            gui.Bar(new Rect(r.x + 12f, r.y + 55f, 172f, 18f), s.Energy.Current / (float)s.Energy.Max,
                s.Energy.Current * 5 > s.Energy.Max ? GuiKit.Green : GuiKit.Orange, "Năng lượng " + s.Energy.Current);
        }

        void DrawColorProgress()
        {
            var r = new Rect(GuiKit.Width - 222f, 12f, 210f, 54f);
            gui.Box(r);
            GUI.Label(new Rect(r.x + 12f, r.y + 5f, 190f, 20f), "Màu của " + game.Session.World.Region.name, gui.Small);
            float p = game.Session.Color.Progress;
            gui.Bar(new Rect(r.x + 12f, r.y + 27f, 186f, 18f), p, GuiKit.Orange, Mathf.FloorToInt(p * 100f) + "%");
        }

        void DrawToolbar()
        {
            var bar = ToolbarRect();
            gui.Box(bar);
            var slots = game.Session.Toolbar;
            for (int i = 0; i < slots.Count; i++)
            {
                var r = new Rect(bar.x + 7f + i * SlotSize, bar.y + 6f, 46f, 46f);
                gui.Fill(r, game.SelectedSlot == i ? GuiKit.Orange : GuiKit.PaperDark);
                gui.Fill(new Rect(r.x + 3f, r.y + 3f, 40f, 40f), GuiKit.Paper);
                gui.Icon(new Rect(r.x + 7f, r.y + 7f, 32f, 32f), art.Slot(slots[i]));
                if (i < 9) GUI.Label(new Rect(r.x + 5f, r.y + 1f, 20f, 16f), (i + 1).ToString(), gui.Small);
                if (slots[i].Crop != null)
                    GUI.Label(new Rect(r.x + 3f, r.y + 26f, 39f, 18f), game.Session.Inventory.Count(slots[i].Crop.seedItemId).ToString(), gui.Count);
                if (!game.Ui.IsOpen && GUI.Button(r, GUIContent.none, GUIStyle.none)) game.SelectedSlot = i;
            }
        }

        void DrawHint()
        {
            var player = game.Session.Player;
            string hint = player.NearCat ? "[E] Nói chuyện với mèo"
                : player.NearMotherTree ? "[E] Ngủ đến sáng mai"
                : NameOf(game.Session.Toolbar[game.SelectedSlot]);
            GUI.Label(new Rect(0f, GuiKit.Height - 94f, GuiKit.Width, 24f), hint, gui.Hint);
        }

        string NameOf(ToolbarSlot slot)
        {
            return slot.Tool != null ? slot.Tool.name : game.Session.Db.Item(slot.Crop.seedItemId).name;
        }

        void DrawMessage()
        {
            if (Time.time > messageUntil) return;
            float w = Mathf.Min(GuiKit.Width - 40f, Mathf.Max(150f, message.Length * 8.6f + 40f));
            var r = new Rect((GuiKit.Width - w) / 2f, 76f, w, 34f);
            gui.Box(r);
            GUI.Label(r, message, gui.Toast);
        }
    }
}
