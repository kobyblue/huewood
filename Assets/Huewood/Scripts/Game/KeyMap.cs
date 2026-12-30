using System;
using System.Collections.Generic;
using UnityEngine;

namespace Huewood.Game
{
    public enum GameKey { Up, Down, Left, Right, Interact, Use, Bag, Craft, Quests, Village, Form }

    // Phím nào làm việc gì. Người chơi đổi được trong Cài đặt, và máy tự nhớ.
    public static class KeyMap
    {
        class Entry { public string Name; public KeyCode Default, Now; }

        static readonly Dictionary<GameKey, Entry> entries = new Dictionary<GameKey, Entry>
        {
            { GameKey.Up, New("Đi lên", KeyCode.W) },
            { GameKey.Down, New("Đi xuống", KeyCode.S) },
            { GameKey.Left, New("Sang trái", KeyCode.A) },
            { GameKey.Right, New("Sang phải", KeyCode.D) },
            { GameKey.Interact, New("Nói chuyện, xem", KeyCode.E) },
            { GameKey.Use, New("Dùng đồ đang cầm", KeyCode.Space) },
            { GameKey.Bag, New("Túi đồ", KeyCode.I) },
            { GameKey.Craft, New("Chế tạo", KeyCode.C) },
            { GameKey.Quests, New("Sổ nhiệm vụ", KeyCode.J) },
            { GameKey.Village, New("Sổ làng", KeyCode.V) },
            { GameKey.Form, New("Đổi dạng nông cụ", KeyCode.Q) },
        };

        static Entry New(string name, KeyCode key) { return new Entry { Name = name, Default = key, Now = key }; }

        static string PrefName(GameKey key) { return "key_" + key; }

        public static readonly GameKey[] All = (GameKey[])Enum.GetValues(typeof(GameKey));

        public static void Load()
        {
            foreach (var key in All) entries[key].Now = (KeyCode)PlayerPrefs.GetInt(PrefName(key), (int)entries[key].Default);
        }

        public static KeyCode Get(GameKey key) { return entries[key].Now; }

        public static string ActionName(GameKey key) { return entries[key].Name; }

        // Những phím giữ nguyên một việc, không gán lại được
        public static bool IsReserved(KeyCode code)
        {
            return code == KeyCode.None || code == KeyCode.Escape || code == KeyCode.Return || code == KeyCode.KeypadEnter || code == KeyCode.Tab || code == KeyCode.F1
                || code >= KeyCode.Alpha0 && code <= KeyCode.Alpha9
                || code == KeyCode.UpArrow || code == KeyCode.DownArrow || code == KeyCode.LeftArrow || code == KeyCode.RightArrow
                || code >= KeyCode.Mouse0;   // chuột và tay cầm
        }

        // Phím đang dùng cho việc khác thì hai việc đổi phím cho nhau. false = phím không gán được.
        public static bool Set(GameKey key, KeyCode code)
        {
            if (IsReserved(code)) return false;
            foreach (var other in All)
                if (other != key && Get(other) == code) Put(other, Get(key));
            Put(key, code);
            return true;
        }

        public static void Reset() { foreach (var key in All) Put(key, entries[key].Default); }

        static void Put(GameKey key, KeyCode code)
        {
            entries[key].Now = code;
            PlayerPrefs.SetInt(PrefName(key), (int)code);
        }

        // Tên phím để hiện trên màn hình
        public static string Name(GameKey key)
        {
            var code = Get(key);
            switch (code)
            {
                case KeyCode.Space: return "Phím cách";
                case KeyCode.LeftShift: return "Shift trái";
                case KeyCode.RightShift: return "Shift phải";
                case KeyCode.LeftControl: return "Ctrl trái";
                case KeyCode.RightControl: return "Ctrl phải";
                default: return code.ToString();
            }
        }
    }
}
