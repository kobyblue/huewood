using UnityEngine;

namespace Huewood.Game
{
    // Màu, kiểu chữ và các mảnh ghép giao diện dùng chung, vẽ bằng IMGUI.
    // Mọi kích thước tính theo màn hình ảo cao 540 điểm.
    public class GuiKit
    {
        public const float Height = 540f;

        public static readonly Color Ink = new Color(0.23f, 0.16f, 0.21f);
        public static readonly Color Paper = new Color(0.98f, 0.93f, 0.80f);
        public static readonly Color PaperDark = new Color(0.90f, 0.81f, 0.63f);
        public static readonly Color Green = new Color(0.36f, 0.66f, 0.33f);
        public static readonly Color Orange = new Color(0.94f, 0.60f, 0.24f);

        public GUIStyle Text, Small, Bold, Title, Center, Count, Toast, Hint, Warning, Pale, PaleCenter, BigCenter;
        GUIStyle button;
        readonly Texture2D white;

        public static float Scale { get { return Screen.height / Height; } }
        public static float Width { get { return Screen.width / Scale; } }

        public GuiKit(Texture2D white) { this.white = white; }

        // Gọi đầu mỗi lượt OnGUI
        public void Begin()
        {
            if (Text == null) MakeStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        }

        public void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        public void Box(Rect r)
        {
            Fill(r, Ink);
            Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), Paper);
        }

        public void Bar(Rect r, float value, Color c, string label)
        {
            Fill(r, Ink);
            Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), PaperDark);
            Fill(new Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * Mathf.Clamp01(value), r.height - 4f), c);
            GUI.Label(r, label, Center);
        }

        public void Icon(Rect r, ArtPair art)
        {
            var s = art.Color;
            var t = s.texture;
            var area = s.rect;
            GUI.DrawTextureWithTexCoords(r, t, new Rect(area.x / t.width, area.y / t.height, area.width / t.width, area.height / t.height));
        }

        // Hình trong đoạn mở đầu, có thể lật ngang
        public void Picture(Rect r, Sprite s, bool flip = false)
        {
            GUI.DrawTextureWithTexCoords(r, s.texture, flip ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
        }

        // Hình nhân vật, giữ đúng tỉ lệ, chân chạm cạnh dưới
        public void Portrait(Rect r, ArtPair art)
        {
            var area = art.Color.rect;
            float k = Mathf.Min(r.width / area.width, r.height / area.height);
            Icon(new Rect(r.x + (r.width - area.width * k) / 2f, r.y + r.height - area.height * k, area.width * k, area.height * k), art);
        }

        public bool Button(Rect r, string label, bool enabled = true)
        {
            bool old = GUI.enabled;
            GUI.enabled = enabled;
            bool hit = GUI.Button(r, label, button);
            GUI.enabled = old;
            return hit;
        }

        public float WidthOfButton(string label) { return button.CalcSize(new GUIContent(label)).x + 32f; }

        // Khung cửa sổ giữa màn hình, làm tối phần phía sau
        public Rect Window(float w, float h, string heading)
        {
            Fill(new Rect(0f, 0f, Width, Height), new Color(0.10f, 0.08f, 0.14f, 0.55f));
            var r = new Rect((Width - w) / 2f, (Height - h) / 2f, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 14f, w - 48f, 32f), heading, Title);
            return r;
        }

        void MakeStyles()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica Neue", "Noto Sans", "DejaVu Sans" }, 16);
            Text = Style(font, 15, FontStyle.Normal, TextAnchor.UpperLeft, Ink);
            Text.wordWrap = true;
            Small = Style(font, 12, FontStyle.Normal, TextAnchor.UpperLeft, Ink);
            Small.wordWrap = true;
            Bold = Style(font, 15, FontStyle.Bold, TextAnchor.UpperLeft, Ink);
            Title = Style(font, 21, FontStyle.Bold, TextAnchor.UpperLeft, Ink);
            Center = Style(font, 12, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
            BigCenter = Style(font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
            Count = Style(font, 14, FontStyle.Bold, TextAnchor.UpperRight, Ink);
            Toast = Style(font, 15, FontStyle.Normal, TextAnchor.MiddleCenter, Ink);
            Toast.wordWrap = true;
            Hint = Style(font, 15, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Warning = Style(font, 12, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.72f, 0.24f, 0.20f));
            Warning.wordWrap = true;
            Pale = Style(font, 15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.86f, 0.87f, 0.90f));
            Pale.wordWrap = true;
            PaleCenter = Style(font, 14, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.86f, 0.87f, 0.90f));

            button = Style(font, 14, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            button.normal.background = Solid(new Color(0.29f, 0.50f, 0.30f));
            button.hover.background = Solid(new Color(0.36f, 0.62f, 0.36f));
            button.hover.textColor = Color.white;
            button.active.background = Solid(new Color(0.22f, 0.39f, 0.24f));
            button.active.textColor = Color.white;
        }

        static GUIStyle Style(Font font, int size, FontStyle fontStyle, TextAnchor anchor, Color color)
        {
            var style = new GUIStyle();
            style.font = font;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.normal.textColor = color;
            return style;
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixels32(new Color32[] { c });
            t.Apply();
            return t;
        }
    }
}
