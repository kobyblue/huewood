using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Phần giao diện luôn hiện: ngày giờ, tiền, năng lượng, tiến độ màu, nhiệm vụ, thanh công cụ, lời nhắn
    public class Hud
    {
        const float MaxSlotSize = 50f, MarkSize = 16f;
        const int MaxMessages = 5, MaxQuests = 3;

        class Message { public string Text; public float Left; }

        readonly GameController game;
        readonly GuiKit gui;
        readonly ArtLibrary art;
        readonly List<Message> messages = new List<Message>();
        string hint;           // câu nhắc của mèo
        float hintLeft;

        public Hud(GameController game, GuiKit gui, ArtLibrary art)
        {
            this.game = game;
            this.gui = gui;
            this.art = art;
        }

        // ---------- Lời nhắn ----------

        static float ReadingTime(string text) { return Mathf.Clamp(text.Length * 0.06f, 1.6f, 6f); }

        // Nhiều lời nhắn tới cùng lúc thì xếp chồng, câu sau ở lại lâu hơn câu trước một chút
        public void ShowMessage(string text)
        {
            messages.RemoveAll(m => m.Text == text);
            messages.Add(new Message { Text = text, Left = ReadingTime(text) + messages.Count * 1.2f });
            if (messages.Count > MaxMessages) messages.RemoveAt(0);
        }

        public bool HasHint { get { return hint != null; } }

        public void ShowHint(string text)
        {
            hint = text;
            hintLeft = ReadingTime(text) + 2f;
        }

        public void Clear()
        {
            messages.Clear();
            hint = null;
        }

        public void Tick(float dt)
        {
            foreach (var m in messages) m.Left -= dt;
            messages.RemoveAll(m => m.Left <= 0f);
            if (hint != null && !game.Ui.IsOpen && (hintLeft -= dt) <= 0f) hint = null;
        }

        // Có bảng mở thì lời nhắn dời lên mép trên, và chỉ giữ hai câu mới nhất để không che bảng
        public void DrawMessages(bool panelOpen)
        {
            float w = Mathf.Max(340f, GuiKit.Width - 470f), y = panelOpen ? 6f : 12f;
            foreach (var m in panelOpen ? messages.Skip(messages.Count - 2).ToList() : messages)
            {
                float fit = Mathf.Min(w, gui.Toast.CalcSize(new GUIContent(m.Text)).x + 36f);
                float h = Mathf.Max(30f, gui.Toast.CalcHeight(new GUIContent(m.Text), fit - 24f) + 12f);
                var r = new Rect((GuiKit.Width - fit) / 2f, y, fit, h);
                gui.Box(r);
                GUI.Label(new Rect(r.x + 12f, r.y + 4f, r.width - 24f, r.height - 8f), m.Text, gui.Toast);
                y += h + 4f;
            }
        }

        // ---------- Vị trí ----------

        // mouse: tọa độ màn hình của Unity, gốc ở góc dưới bên trái
        public bool IsOverHud(Vector2 mouse)
        {
            var p = new Vector2(mouse.x, Screen.height - mouse.y) / GuiKit.Scale;
            return ToolbarRect().Contains(p) || MenuRect.Contains(p);
        }

        static Rect MenuRect { get { return new Rect(12f, 100f, 196f, 26f); } }

        float SlotSize { get { return Mathf.Min(MaxSlotSize, (GuiKit.Width - 30f) / game.Session.Toolbar.Count); } }

        Rect ToolbarRect()
        {
            float w = game.Session.Toolbar.Count * SlotSize + 10f;
            return new Rect((GuiKit.Width - w) / 2f, GuiKit.Height - SlotSize - 16f, w, SlotSize + 8f);
        }

        // ---------- Vẽ ----------

        public void Draw()
        {
            if (!game.Ui.IsOpen) DrawMarks();
            DrawStatus();
            DrawMenu();
            DrawColorProgress();
            DrawQuests();
            DrawToolbar();
            if (game.Ui.IsOpen) return;
            DrawAction();
            DrawHint();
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

        void DrawMenu()
        {
            var r = MenuRect;
            string[] labels = { "Túi (I)", "Làm (C)", "Việc (J)" };
            for (int i = 0; i < 3; i++)
            {
                if (!gui.Button(new Rect(r.x + i * 66f, r.y, 64f, r.height), labels[i]) || game.Ui.IsOpen) continue;
                game.Open(i == 0 ? new BagPanel() : i == 1 ? (GamePanel)new CraftPanel() : new QuestPanel());
            }
        }

        void DrawColorProgress()
        {
            var r = new Rect(GuiKit.Width - 222f, 12f, 210f, 54f);
            gui.Box(r);
            GUI.Label(new Rect(r.x + 12f, r.y + 5f, 190f, 20f), "Màu của " + game.Session.World.Region.name, gui.Small);
            float p = game.Session.Color.Progress;
            gui.Bar(new Rect(r.x + 12f, r.y + 27f, 186f, 18f), p, GuiKit.Orange, Mathf.FloorToInt(p * 100f) + "%");
        }

        // Mỗi nhiệm vụ hiện một việc đang cần làm
        void DrawQuests()
        {
            var quests = game.Session.Quests;
            float y = 74f;
            foreach (var q in quests.Active.OrderBy(q => q.order).Take(MaxQuests))
            {
                var next = q.objectives.FirstOrDefault(o => !quests.IsMet(o)) ?? q.objectives[q.objectives.Length - 1];
                string text = next.text + (next.count > 1 ? " " + quests.Progress(next) + "/" + next.count : "");
                float h = gui.Small.CalcHeight(new GUIContent(text), 186f);
                var r = new Rect(GuiKit.Width - 222f, y, 210f, 30f + h);
                gui.Fill(r, new Color(GuiKit.Paper.r, GuiKit.Paper.g, GuiKit.Paper.b, 0.88f));
                gui.Fill(new Rect(r.x, r.y, 4f, r.height), q.side ? GuiKit.Green : GuiKit.Orange);
                GUI.Label(new Rect(r.x + 14f, r.y + 3f, 190f, 20f), q.name, gui.Bold);
                GUI.Label(new Rect(r.x + 14f, r.y + 23f, 190f, h + 4f), text, gui.Small);
                y += r.height + 5f;
            }
        }

        void DrawToolbar()
        {
            var bar = ToolbarRect();
            gui.Box(bar);
            var s = game.Session;
            var slots = s.Toolbar;
            float size = SlotSize, k = size / MaxSlotSize;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var r = new Rect(bar.x + 7f + i * size, bar.y + 6f, 46f * k, 46f * k);
                gui.Fill(r, game.SelectedSlot == i ? GuiKit.Orange : GuiKit.PaperDark);
                gui.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), GuiKit.Paper);
                gui.Icon(new Rect(r.x + 7f * k, r.y + 7f * k, 32f * k, 32f * k), art.Slot(slot));
                if (i < 9) GUI.Label(new Rect(r.x + 5f, r.y + 1f, 20f, 16f), (i + 1).ToString(), gui.Small);
                string itemId = slot.Crop != null ? slot.Crop.seedItemId : slot.Item != null && !slot.Item.isBow ? slot.Item.id : null;
                if (itemId != null) GUI.Label(new Rect(r.x + 3f, r.yMax - 20f, r.width - 7f, 18f), s.Inventory.Count(itemId).ToString(), gui.Count);
                if (slot.Tool != null && s.Tools.Condition(slot.Tool) < 1f)
                {
                    float left = s.Tools.Condition(slot.Tool);
                    gui.Fill(new Rect(r.x + 5f, r.yMax - 7f, (r.width - 10f) * left, 3f), left > 0.25f ? GuiKit.Green : GuiKit.Orange);
                }
                if (!game.Ui.IsOpen && GUI.Button(r, GUIContent.none, GUIStyle.none)) game.SelectedSlot = i;
            }
        }

        void DrawAction()
        {
            string text = game.ActionText;
            float w = gui.Hint.CalcSize(new GUIContent(text)).x + 24f;
            var r = new Rect((GuiKit.Width - w) / 2f, ToolbarRect().y - 28f, w, 24f);
            gui.Fill(r, new Color(0.10f, 0.08f, 0.14f, 0.55f));
            GUI.Label(r, text, gui.Hint);
        }

        void DrawHint()
        {
            if (hint == null) return;
            var r = new Rect(12f, 134f, 230f, 0f);
            float h = Mathf.Max(48f, gui.Small.CalcHeight(new GUIContent(hint), 164f) + 4f);
            r.height = h + 16f;
            gui.Box(r);
            gui.Portrait(new Rect(r.x + 8f, r.y + 8f, 44f, 44f), art.Cat[0]);
            GUI.Label(new Rect(r.x + 56f, r.y + 8f, 166f, h), hint, gui.Small);
        }

        // ---------- Dấu chỉ chỗ có chuyện ----------

        void DrawMarks()
        {
            foreach (var spot in game.StorySpots())
            {
                var screen = game.ToScreen(spot.x, spot.y);
                float x = screen.x / GuiKit.Scale, y = GuiKit.Height - screen.y / GuiKit.Scale;
                const float edge = 26f;
                bool outside = x < edge || x > GuiKit.Width - edge || y < edge || y > GuiKit.Height - 100f;
                // Ngoài màn hình thì ghim ở mép, tránh các ô giao diện ở góc
                x = Mathf.Clamp(x, edge, GuiKit.Width - edge);
                y = Mathf.Clamp(y, outside ? 220f : edge, GuiKit.Height - 100f) + (outside ? 0f : Mathf.Sin(Time.time * 4f) * 3f);
                gui.Fill(new Rect(x - MarkSize / 2f - 2f, y - MarkSize / 2f - 2f, MarkSize + 4f, MarkSize + 4f), GuiKit.Ink);
                gui.Fill(new Rect(x - MarkSize / 2f, y - MarkSize / 2f, MarkSize, MarkSize), GuiKit.Orange);
                GUI.Label(new Rect(x - MarkSize / 2f, y - MarkSize / 2f, MarkSize, MarkSize), outside ? (x < GuiKit.Width / 2f ? "<" : ">") : "!", gui.Center);
            }
        }
    }
}
