using UnityEngine;

namespace Huewood.Game
{
    // Bản xám nằm dưới, bản có màu hiện dần lên trên theo Level.
    // Cách này không cần shader nên chạy được với mọi loại render pipeline.
    public class DualSprite
    {
        public readonly GameObject Root;
        readonly SpriteRenderer gray, color;
        float level = -1f, opacity = 1f;

        public DualSprite(string name, Transform parent, float x, float y, int order)
        {
            Root = new GameObject(name);
            Root.transform.SetParent(parent, false);
            Root.transform.localPosition = new Vector3(x, y, 0f);
            gray = Child("Xam");
            color = Child("Mau");
            Order = order;
        }

        SpriteRenderer Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        public void Destroy() { Object.Destroy(Root); }

        public int Order
        {
            set { gray.sortingOrder = value; color.sortingOrder = value + 1; }
        }

        public bool FlipX
        {
            set { gray.flipX = value; color.flipX = value; }
        }

        public void SetArt(ArtPair art)
        {
            gray.sprite = art == null ? null : art.Gray;
            color.sprite = art == null ? null : art.Color;
        }

        // Chỉ có bản màu, ví dụ hoa: khu xám thì không có hoa
        public void SetColorOnly(ArtPair art)
        {
            gray.sprite = null;
            color.sprite = art.Color;
        }

        public void SetLevel(float value, float alpha = 1f)
        {
            if (Mathf.Approximately(value, level) && Mathf.Approximately(alpha, opacity)) return;
            level = value;
            opacity = alpha;
            // Khi đang mờ đi, tắt bản xám nếu đã đủ màu để hai lớp không chồng lên nhau
            gray.enabled = value < 0.999f;
            color.enabled = value > 0.001f;
            gray.color = new Color(1f, 1f, 1f, alpha);
            color.color = new Color(1f, 1f, 1f, value * alpha);
        }

        public void SetAngle(float degrees) { Root.transform.localRotation = Quaternion.Euler(0f, 0f, degrees); }

        public void SetPosition(float x, float y)
        {
            Root.transform.localPosition = new Vector3(x, y, 0f);
        }
    }
}
