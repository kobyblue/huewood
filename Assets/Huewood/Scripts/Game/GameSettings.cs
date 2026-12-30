using UnityEngine;

namespace Huewood.Game
{
    // Cài đặt của máy, không thuộc về bản lưu nào
    public static class GameSettings
    {
        public const int MaxFps = 60;

        const string VolumeKey = "volume";

        public static float Volume
        {
            get { return PlayerPrefs.GetFloat(VolumeKey, 0.8f); }
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            // Bật vSync thì Unity bỏ qua targetFrameRate và chạy theo màn hình (120, 144 Hz...), nên phải tắt nó thì mới khóa được
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = MaxFps;
        }
    }
}
