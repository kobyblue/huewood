using UnityEngine;

namespace Huewood.Game
{
    // Một cặp hình: bản xám và bản có màu
    public class ArtPair
    {
        public const float PixelsPerUnit = 16f;

        public readonly Sprite Gray, Color;

        ArtPair(Sprite gray, Sprite color) { Gray = gray; Color = color; }

        // Hình tạm vẽ bằng code
        public static ArtPair FromImg(Img img, Vector2 pivot)
        {
            return new ArtPair(ToSprite(img.Gray(), pivot), ToSprite(img, pivot));
        }

        // Hình thật do bạn thêm vào. Bản xám được tính tự động.
        public static ArtPair FromSprite(Sprite sprite)
        {
            var tex = sprite.texture;
            if (!tex.isReadable)
            {
                Debug.LogWarning("Hình \"" + sprite.name + "\" chưa bật Read/Write nên không có bản xám. Đặt hình trong Assets/Huewood/Art để được bật tự động.");
                return new ArtPair(sprite, sprite);
            }
            var r = sprite.rect;
            int w = (int)r.width, h = (int)r.height;
            var img = new Img(w, h);
            var px = tex.GetPixels((int)r.x, (int)r.y, w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 c = px[(h - 1 - y) * w + x];
                img[x, y] = ((uint)c.a << 24) | ((uint)c.r << 16) | ((uint)c.g << 8) | c.b;
            }
            var pivot = new Vector2(sprite.pivot.x / w, sprite.pivot.y / h);
            return new ArtPair(ToSprite(img.Gray(), pivot, sprite.pixelsPerUnit), sprite);
        }

        public static Sprite ToSprite(Img img, Vector2 pivot, float pixelsPerUnit = PixelsPerUnit)
        {
            var tex = new Texture2D(img.W, img.H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[img.W * img.H];
            for (int y = 0; y < img.H; y++)
            for (int x = 0; x < img.W; x++)
            {
                uint c = img[x, y];
                // Unity tính hàng dưới cùng là hàng 0
                px[(img.H - 1 - y) * img.W + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(c >> 24));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, img.W, img.H), pivot, pixelsPerUnit);
        }
    }
}
