using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Camera đi theo nhân vật và lớp phủ ngày đêm
    public class CameraRig
    {
        const float Size = 6.2f;

        public readonly Camera Camera;
        readonly SpriteRenderer night;
        float panUntil;

        public CameraRig(Sprite white)
        {
            Camera = Camera.main;
            if (Camera == null)
            {
                var go = new GameObject("Camera");
                Camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Camera.orthographic = true;
            Camera.orthographicSize = Size;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.16f, 0.17f, 0.20f);
            Camera.transform.rotation = Quaternion.identity;

            var nightGo = new GameObject("Night");
            nightGo.transform.SetParent(Camera.transform, false);
            nightGo.transform.localPosition = new Vector3(0f, 0f, 5f);
            nightGo.transform.localScale = new Vector3(60f, 30f, 1f);
            night = nightGo.AddComponent<SpriteRenderer>();
            night.sprite = white;
            night.sortingOrder = 30000;
        }

        // Lúc mở đầu, camera lướt chậm từ tán Cây Mẹ xuống nhân vật
        public void PanFromTree(RegionDef region)
        {
            Camera.transform.position = new Vector3(region.treeX + 0.5f, region.treeY + 5f, -10f);
            panUntil = Time.time + 3f;
        }

        public void Follow(GameSession session, bool snap)
        {
            var region = session.World.Region;
            var target = new Vector3(
                Clamp(session.Player.X, Size * Camera.aspect, region.width),
                Clamp(session.Player.Y + 1.2f, Size, region.height), -10f);
            float speed = Time.time < panUntil ? 1.6f : 8f;
            Camera.transform.position = snap ? target
                : Vector3.Lerp(Camera.transform.position, target, 1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        // Không để lộ vùng trống ngoài bản đồ
        static float Clamp(float v, float half, float size)
        {
            return half * 2f >= size ? size / 2f : Mathf.Clamp(v, half, size - half);
        }

        public void UpdateDaylight(float hour)
        {
            float dusk = Mathf.InverseLerp(17f, 21.5f, hour);
            float dawn = 1f - Mathf.InverseLerp(6f, 7.5f, hour);
            night.color = dawn > 0f
                ? new Color(1f, 0.72f, 0.45f, dawn * 0.14f)
                : new Color(0.07f, 0.08f, 0.27f, dusk * 0.52f);
        }
    }
}
