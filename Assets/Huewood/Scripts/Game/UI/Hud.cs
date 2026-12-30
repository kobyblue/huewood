using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Phần giao diện luôn hiện: ngày giờ, tiền, năng lượng, tiến độ màu, nhiệm vụ, thanh công cụ, lời nhắn
    public class Hud
    {
        const float MaxSlotSize = 50f, MarkSize = 16f, FormWidth = 82f;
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

        // Có bảng mở thì lời nhắn dời lên mép trên, và chỉ hiện câu mới nhất để không che bảng
        public void DrawMessages(bool panelOpen)
        {
            float w = Mathf.Max(340f, GuiKit.Width - 470f), y = panelOpen ? 6f : 12f;
            foreach (var m in panelOpen ? messages.Skip(messages.Count - 1).ToList() : messages)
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
            return ToolbarRect().Contains(p) || MenuRect.Contains(p) || (game.HasUniversal && UniversalRect().Contains(p)) || (game.ChoosingForm && FormsRect().Contains(p));
        }

        // Có làng rồi thì thêm một hàng nút
        Rect MenuRect { get { return new Rect(12f, 100f, 196f, game.Session.Work.IsOpen ? 56f : 26f); } }

        // Nông cụ vạn năng nằm ở ô riêng bên trái, không tính vào hàng ô
        int First { get { return game.HasUniversal ? 1 : 0; } }

        float SlotSize { get { return Mathf.Min(MaxSlotSize, (GuiKit.Width - 60f) / game.Session.Toolbar.Count); } }

        Rect UniversalRect()
        {
            var bar = ToolbarRect();
            return new Rect(bar.x - SlotSize - 18f, bar.y, SlotSize + 10f, bar.height);
        }

        Rect FormsRect()
        {
            var box = UniversalRect();
            const float w = FormWidth * 5f + 14f, h = 74f;
            return new Rect(Mathf.Clamp(box.x + box.width / 2f - w / 2f, 12f, GuiKit.Width - w - 12f), box.y - h - 8f, w, h);
        }

        Rect ToolbarRect()
        {
            float w = (game.Session.Toolbar.Count - First) * SlotSize + 10f;
            return new Rect((GuiKit.Width - w) / 2f, GuiKit.Height - SlotSize - 16f, w, SlotSize + 8f);
        }

        // ---------- Vẽ ----------

        public void Draw()
        {
            if (game.Session.Weather.Current == WeatherKind.Rain) DrawRain();
            if (!game.Ui.IsOpen) DrawMarks();
            DrawStatus();
            DrawMenu();
            DrawColorProgress();
            DrawQuests();
            DrawToolbar();
            if (game.Ui.IsOpen) return;
            if (game.ChoosingForm) DrawForms();
            else DrawAction();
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
            GUI.Label(new Rect(r.x + 12f, r.y + 29f, 100f, 22f), s.Inventory.Money.ToString("N0") + " xu", gui.Text);
            GUI.Label(new Rect(r.x + 112f, r.y + 29f, 80f, 22f), Seasons.Name(s.Clock.Season) + " " + s.Clock.SeasonDay, gui.Text);
            gui.Bar(new Rect(r.x + 12f, r.y + 55f, 172f, 18f), s.Energy.Current / (float)s.Energy.Max,
                s.Energy.Current * 5 > s.Energy.Max ? GuiKit.Green : GuiKit.Orange, "Năng lượng " + s.Energy.Current);
        }

        void DrawMenu()
        {
            var r = MenuRect;
            GameKey[] keys = { GameKey.Bag, GameKey.Craft, GameKey.Quests, GameKey.Village };
            string[] labels = { "Túi", "Làm", "Việc", "Làng" };
            bool village = game.Session.Work.IsOpen;
            for (int i = 0; i < (village ? 4 : 3); i++)
            {
                var b = village ? new Rect(r.x + i % 2 * 99f, r.y + i / 2 * 30f, 97f, 26f) : new Rect(r.x + i * 66f, r.y, 64f, 26f);
                string key = KeyMap.Name(keys[i]);
                if (!gui.Button(b, key.Length == 1 ? labels[i] + " (" + key + ")" : labels[i], !game.Ui.IsOpen)) continue;
                game.Open(i == 0 ? new BagPanel() : i == 1 ? (GamePanel)new CraftPanel() : i == 2 ? (GamePanel)new QuestPanel() : new VillagePanel());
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
            foreach (var q in quests.Active.OrderBy(q => q.side).ThenBy(q => q.order).Take(MaxQuests))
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
            if (game.HasUniversal)
            {
                var box = UniversalRect();
                gui.Box(box);
                var r = new Rect(box.x + 7f, box.y + 6f, 46f * k, 46f * k);
                DrawSlot(r, k, game.SelectedSlot == 0, art.Tool(game.UniversalNow.id), KeyMap.Name(GameKey.Form).Length == 1 ? KeyMap.Name(GameKey.Form) : "");
                // Đang cầm sẵn mà bấm vào thì hiện các dạng
                if (!game.Ui.IsOpen && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (game.SelectedSlot == 0) game.ToggleForms();
                    else game.SelectedSlot = 0;
                }
            }
            for (int i = First; i < slots.Count; i++)
            {
                var slot = slots[i];
                int place = i - First;
                var r = new Rect(bar.x + 7f + place * size, bar.y + 6f, 46f * k, 46f * k);
                DrawSlot(r, k, game.SelectedSlot == i, art.Slot(slot), place < 9 ? (place + 1).ToString() : "");
                string itemId = slot.Crop != null ? slot.Crop.seedItemId : slot.Item != null && !slot.Item.isBow ? slot.Item.id : null;
                if (itemId != null) GUI.Label(new Rect(r.xMax - 30f, r.yMax - 20f, 26f, 18f), s.Inventory.Count(itemId).ToString(), gui.Count);
                if (slot.Tool != null && s.Tools.Condition(slot.Tool) < 1f)
                {
                    float left = s.Tools.Condition(slot.Tool);
                    gui.Fill(new Rect(r.x + 5f, r.yMax - 7f, (r.width - 10f) * left, 3f), left > 0.25f ? GuiKit.Green : GuiKit.Orange);
                }
                if (!game.Ui.IsOpen && GUI.Button(r, GUIContent.none, GUIStyle.none)) game.SelectedSlot = i;
            }
        }

        void DrawSlot(Rect r, float k, bool selected, ArtPair icon, string key)
        {
            gui.Fill(r, selected ? GuiKit.Orange : GuiKit.PaperDark);
            gui.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), GuiKit.Paper);
            gui.Icon(new Rect(r.x + 7f * k, r.y + 7f * k, 32f * k, 32f * k), icon);
            GUI.Label(new Rect(r.x + 5f, r.y + 1f, 20f, 16f), key, gui.Small);
        }

        // Các dạng của nông cụ vạn năng, hiện ngay trên ô của nó
        void DrawForms()
        {
            var box = FormsRect();
            gui.Box(box);
            for (int i = 0; i < GameController.Forms.Length; i++)
            {
                var form = GameController.Forms[i];
                var tool = form == null ? null : game.Session.Tools.Best(form.Value);
                var r = new Rect(box.x + 7f + i * FormWidth, box.y + 7f, FormWidth - 3f, box.height - 14f);
                gui.Fill(r, game.FormIndex == i ? GuiKit.Orange : GuiKit.PaperDark);
                gui.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), GuiKit.Paper);
                GUI.Label(new Rect(r.x + 6f, r.y + 3f, 20f, 16f), (i + 1).ToString(), gui.Small);
                if (tool != null) gui.Icon(new Rect(r.x + r.width / 2f - 14f, r.y + 7f, 28f, 28f), art.Tool(tool.id));
                else GUI.Label(new Rect(r.x, r.y + 9f, r.width, 24f), "A", gui.BigCenter);
                GUI.Label(new Rect(r.x, r.y + 38f, r.width, 18f), tool == null ? "Tự động" : tool.name, gui.Center);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) game.PickForm(i);
            }
        }

        // Vệt mưa rơi chéo, phủ dưới các ô giao diện
        void DrawRain()
        {
            gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), new Color(0.16f, 0.22f, 0.34f, 0.20f));
            var drop = new Color(0.78f, 0.87f, 1f, 0.75f);
            for (int i = 0; i < 150; i++)
            {
                float speed = 420f + i % 7 * 45f;
                float y = Mathf.Repeat(i * 0.5698f % 1f * (GuiKit.Height + 40f) + Time.time * speed, GuiKit.Height + 40f) - 20f;
                float x = Mathf.Repeat(i * 0.7549f % 1f * GuiKit.Width - y * 0.15f, GuiKit.Width);
                gui.Fill(new Rect(x, y, 2f, 15f), drop);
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
            var r = new Rect(12f, MenuRect.yMax + 8f, 230f, 0f);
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
