using System;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Nhạc nền tạm, tạo bằng code, mỗi mùa một bài. Khi có file thật, thay Compose(...) bằng Resources.Load<AudioClip>(...).
    public class Music
    {
        const int Rate = 22050, Bars = 8, BeatsPerBar = 4;
        const float FullVolume = 0.30f, FadeSeconds = 2.5f;

        // Mỗi mùa: nốt gốc, tốc độ, âm giai (tính bằng nửa cung), và bậc của 4 hợp âm
        class Tune { public float Root, BeatSeconds; public int[] Scale, Chords; public float Density; }

        static readonly Tune[] Tunes =
        {
            new Tune { Root = 261.6f, BeatSeconds = 0.62f, Scale = new[] { 0, 2, 4, 7, 9 }, Chords = new[] { 0, 9, 5, 7 }, Density = 0.62f },
            new Tune { Root = 293.7f, BeatSeconds = 0.52f, Scale = new[] { 0, 2, 4, 7, 9 }, Chords = new[] { 0, 5, 0, 7 }, Density = 0.74f },
            new Tune { Root = 220.0f, BeatSeconds = 0.70f, Scale = new[] { 0, 3, 5, 7, 10 }, Chords = new[] { 0, 8, 3, 10 }, Density = 0.52f },
            new Tune { Root = 246.9f, BeatSeconds = 0.84f, Scale = new[] { 0, 2, 3, 7, 10 }, Chords = new[] { 0, 8, 5, 7 }, Density = 0.38f },
        };

        readonly AudioSource source;
        readonly AudioClip[] clips = new AudioClip[Seasons.Count];
        int playing = -1;
        float fade;

        public Music(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
        }

        // Gọi mỗi khung hình. Đổi mùa thì bài cũ nhỏ dần rồi mới sang bài mới.
        public void Update(Season season, float dt)
        {
            int wanted = (int)season;
            if (wanted != playing && fade <= 0f)
            {
                source.Stop();
                source.clip = clips[wanted] ?? (clips[wanted] = Compose(Tunes[wanted], wanted));
                source.Play();
                playing = wanted;
            }
            fade = Mathf.MoveTowards(fade, wanted == playing ? 1f : 0f, dt / FadeSeconds);
            source.volume = FullVolume * fade * GameSettings.Music;
        }

        static AudioClip Compose(Tune tune, int seed)
        {
            int beat = (int)(tune.BeatSeconds * Rate), total = beat * BeatsPerBar * Bars;
            var data = new float[total];
            var rng = new System.Random(seed + 11);
            int step = 2;
            for (int bar = 0; bar < Bars; bar++)
            {
                int chord = tune.Chords[bar % tune.Chords.Length], start = bar * BeatsPerBar * beat;
                foreach (int up in new[] { -12, -5, 0 }) AddNote(data, start, beat * BeatsPerBar, Pitch(tune.Root, chord + up - 12), 0.10f, true);
                for (int i = 0; i < BeatsPerBar * 2; i++)
                {
                    if (i > 0 && rng.NextDouble() > tune.Density) continue;
                    step = Mathf.Clamp(step + rng.Next(-2, 3), 0, tune.Scale.Length * 2 - 1);
                    int note = tune.Scale[step % tune.Scale.Length] + 12 * (step / tune.Scale.Length);
                    AddNote(data, start + i * beat / 2, (int)(Rate * 1.6f), Pitch(tune.Root, note), 0.16f, false);
                }
            }
            var clip = AudioClip.Create("music" + seed, total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Pitch(float root, int halfSteps) { return root * (float)Math.Pow(2, halfSteps / 12.0); }

        // soft: nốt nền ngân dài. Không thì như tiếng gảy, tắt dần. Nốt cuối bài ngân tiếp sang đầu bài nên lặp lại không bị khựng.
        static void AddNote(float[] data, int start, int length, float pitch, float loud, bool soft)
        {
            double turn = pitch / Rate * Math.PI * 2;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                float shape = soft ? Mathf.Min(1f, Mathf.Min(t, 1f - t) * 5f) : Mathf.Min(1f, i / 120f) * (1f - t) * (1f - t) * (1f - t);
                double wave = Math.Sin(turn * i) + (soft ? 0 : 0.35 * Math.Sin(turn * 2 * i));
                data[(start + i) % data.Length] += (float)wave * shape * loud;
            }
        }
    }
}
