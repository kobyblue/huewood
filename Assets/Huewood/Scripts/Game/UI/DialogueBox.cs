using System;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Khung hội thoại ở cạnh dưới màn hình, dùng chung cho đoạn mở đầu và các cảnh trong rừng
    public static class DialogueBox
    {
        const float BoxHeight = 128f, ChoiceHeight = 36f;
        const string Narrator = "Dẫn truyện", System = "Hệ thống";

        // Phím: E, phím cách, Enter để sang câu; phím số để chọn. changed được gọi sau mỗi bước.
        public static void Update(DialogueRunner run, PlayerInput input, Action changed)
        {
            if (run.Choices.Count > 0)
            {
                if (input.Number < 0 || input.Number >= run.Choices.Count) return;
                run.Choose(input.Number);
            }
            else if (input.Next) run.Next();
            else return;
            changed();
        }

        public static void Draw(DialogueRunner run, GuiKit gui, ArtLibrary art, Action changed)
        {
            if (run.Done) return;
            float w = Mathf.Min(760f, GuiKit.Width - 40f);
            var r = new Rect((GuiKit.Width - w) / 2f, GuiKit.Height - BoxHeight - 16f, w, BoxHeight);
            gui.Box(r);
            var portrait = art.Portrait(run.Speaker);
            float left = r.x + 22f;
            if (portrait != null)
            {
                gui.Fill(new Rect(r.x + 14f, r.y + 14f, 92f, 100f), GuiKit.PaperDark);
                gui.Portrait(new Rect(r.x + 20f, r.y + 18f, 80f, 92f), portrait);
                left = r.x + 122f;
            }
            bool named = run.Speaker != Narrator && run.Speaker != System;
            if (run.Speaker == System) gui.Fill(new Rect(r.x + 3f, r.y + 3f, 6f, r.height - 6f), GuiKit.Orange);
            if (named) GUI.Label(new Rect(left, r.y + 12f, 300f, 22f), run.Speaker, gui.Bold);
            GUI.Label(new Rect(left, r.y + (named ? 36f : 22f), r.x + w - left - 22f, 62f), run.Text, gui.Text);

            if (run.Choices.Count > 0) { if (DrawChoices(run, gui, r, left)) changed(); return; }
            GUI.Label(new Rect(r.x + w - 170f, r.y + BoxHeight - 27f, 152f, 18f), "[" + KeyMap.Name(GameKey.Interact) + "] Tiếp", gui.Count);
            if (!GUI.Button(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), GUIContent.none, GUIStyle.none)) return;
            run.Next();
            changed();
        }

        // Câu ngắn thì nằm ngang ngay trong khung, câu dài thì xếp dọc phía trên khung
        static bool DrawChoices(DialogueRunner run, GuiKit gui, Rect box, float left)
        {
            int n = run.Choices.Count;
            float widest = 0f;
            for (int i = 0; i < n; i++) widest = Mathf.Max(widest, gui.WidthOfButton(Label(run, i)));
            float half = (box.x + box.width - left - 22f - (n - 1) * 8f) / n;
            bool inside = widest <= half;
            for (int i = 0; i < n; i++)
            {
                var r = inside ? new Rect(left + i * (half + 8f), box.y + box.height - ChoiceHeight - 12f, half, ChoiceHeight)
                    : new Rect(box.x + box.width - widest, box.y - 6f - (n - i) * (ChoiceHeight + 6f), widest, ChoiceHeight);
                if (!gui.Button(r, Label(run, i))) continue;
                run.Choose(i);
                return true;
            }
            return false;
        }

        static string Label(DialogueRunner run, int i) { return (i + 1) + ".  " + run.Choices[i].Text; }
    }
}
