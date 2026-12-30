using System.Collections.Generic;
using UnityEngine;

namespace Huewood.Game
{
    // Cài đặt của máy, không thuộc về bản lưu nào
    public static class GameSettings
    {
        public const int MaxFps = 60;

        const string VolumeKey = "volume", MusicKey = "music";

        // Âm lượng chung của cả game
        public static float Volume
        {
            get { return PlayerPrefs.GetFloat(VolumeKey, 0.8f); }
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
        }

        // Riêng nhạc nền
        public static float Music
        {
            get { return PlayerPrefs.GetFloat(MusicKey, 0.6f); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            // Bật vSync thì Unity bỏ qua targetFrameRate và chạy theo màn hình (120, 144 Hz...), nên phải tắt nó thì mới khóa được
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = MaxFps;
        }

        // ---------- Màn hình ----------
        // Unity tự nhớ độ phân giải và chế độ toàn màn hình cho lần mở sau

        public static string ScreenSize { get { return Screen.width + " x " + Screen.height; } }

        // Sang cỡ màn hình kế tiếp mà máy hỗ trợ
        public static void NextResolution(int step)
        {
            var sizes = new List<Vector2>();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2(r.width, r.height);
                if (r.height >= 540 && !sizes.Contains(size)) sizes.Add(size);   // cùng cỡ nhưng khác tần số quét thì tính một
            }
            if (sizes.Count == 0) return;
            int now = sizes.FindIndex(s => (int)s.x == Screen.width && (int)s.y == Screen.height);
            if (now < 0) now = step > 0 ? -1 : 0;
            var next = sizes[(now + step + sizes.Count) % sizes.Count];
            Screen.SetResolution((int)next.x, (int)next.y, Screen.fullScreen);
        }
    }
}
