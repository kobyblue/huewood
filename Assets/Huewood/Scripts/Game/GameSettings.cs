using UnityEngine;

namespace Huewood.Game
{
    // Cài đặt của máy, không thuộc về bản lưu nào
    public static class GameSettings
    {
        const string VolumeKey = "volume";

        public static float Volume
        {
            get { return PlayerPrefs.GetFloat(VolumeKey, 0.8f); }
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static void Apply() { AudioListener.volume = Volume; }
    }
}
