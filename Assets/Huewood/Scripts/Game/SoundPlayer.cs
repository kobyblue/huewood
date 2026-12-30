using System.Collections.Generic;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Âm thanh tạm, tạo bằng code. Khi có file thật, thay Make(...) bằng Resources.Load<AudioClip>(...).
    public class SoundPlayer
    {
        const int Rate = 22050;
        readonly AudioSource source;
        readonly Dictionary<Sound, AudioClip> clips;

        public SoundPlayer(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.35f;
            clips = new Dictionary<Sound, AudioClip>
            {
                { Sound.Hoe, Make(0.10f, 170f, 90f, 0.7f) },
                { Sound.Water, Make(0.22f, 900f, 500f, 0.8f) },
                { Sound.Chop, Make(0.09f, 260f, 140f, 0.5f) },
                { Sound.Plant, Make(0.08f, 420f, 520f, 0.1f) },
                { Sound.Harvest, Make(0.20f, 520f, 1040f, 0f) },
                { Sound.Coin, Make(0.16f, 980f, 1320f, 0f) },
                { Sound.Error, Make(0.14f, 220f, 160f, 0f) },
                { Sound.Sleep, Make(0.70f, 520f, 260f, 0f) },
                { Sound.Build, Make(0.16f, 300f, 180f, 0.4f) },
                { Sound.Talk, Make(0.05f, 620f, 560f, 0f) },
                { Sound.Stamp, Make(0.12f, 140f, 70f, 0.45f) },
                { Sound.Arrow, Make(0.14f, 1200f, 500f, 0.5f) },
                { Sound.Quest, Make(0.45f, 660f, 1320f, 0f) },
                { Sound.Eat, Make(0.18f, 300f, 420f, 0.35f) },
                { Sound.Cook, Make(0.40f, 700f, 900f, 0.75f) },
                { Sound.Pick, Make(0.10f, 560f, 760f, 0.15f) },
                { Sound.Gift, Make(0.32f, 700f, 1180f, 0f) },
                { Sound.Ticket, Make(0.30f, 440f, 880f, 0.1f) },
                { Sound.Epic, Make(0.80f, 520f, 1560f, 0f) },
                { Sound.Stone, Make(0.06f, 1100f, 700f, 0.2f) },
            };
        }

        public void Play(Sound sound)
        {
            AudioClip clip;
            if (clips.TryGetValue(sound, out clip)) source.PlayOneShot(clip);
        }

        static AudioClip Make(float seconds, float from, float to, float noise)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            var rng = new System.Random(n);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += Mathf.Lerp(from, to, t) / Rate * Mathf.PI * 2f;
                float wave = Mathf.Sin(phase) * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
                data[i] = wave * (1f - t) * Mathf.Min(1f, i / 60f) * 0.6f;
            }
            var clip = AudioClip.Create("sfx", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
