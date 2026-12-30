using System;
using UnityEngine;

namespace Huewood.Game
{
    // Nơi duy nhất đọc bàn phím và chuột. Phím nào làm việc gì xem KeyMap. Muốn chuyển sang Input System thì chỉ sửa file này.
    public class PlayerInput
    {
        static readonly KeyCode[] AllKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        public PlayerInput() { Input.imeCompositionMode = IMECompositionMode.Off; } // tránh bộ gõ tiếng Việt nuốt phím

        static bool Held(GameKey key) { return Input.GetKey(KeyMap.Get(key)); }
        static bool Pressed(GameKey key) { return Input.GetKeyDown(KeyMap.Get(key)); }

        // Phím mũi tên lúc nào cũng dùng được
        public Vector2 Move
        {
            get
            {
                var m = Vector2.zero;
                if (Held(GameKey.Left) || Input.GetKey(KeyCode.LeftArrow)) m.x -= 1f;
                if (Held(GameKey.Right) || Input.GetKey(KeyCode.RightArrow)) m.x += 1f;
                if (Held(GameKey.Down) || Input.GetKey(KeyCode.DownArrow)) m.y -= 1f;
                if (Held(GameKey.Up) || Input.GetKey(KeyCode.UpArrow)) m.y += 1f;
                return m;
            }
        }

        public bool Cancel { get { return Input.GetKeyDown(KeyCode.Escape); } }
        public bool Interact { get { return Pressed(GameKey.Interact); } }
        // Sang câu thoại tiếp theo
        public bool Next { get { return Interact || Pressed(GameKey.Use) || Input.GetKeyDown(KeyCode.Return); } }
        public bool Bag { get { return Pressed(GameKey.Bag) || Input.GetKeyDown(KeyCode.Tab); } }
        public bool Craft { get { return Pressed(GameKey.Craft); } }
        public bool Quests { get { return Pressed(GameKey.Quests); } }
        public bool Village { get { return Pressed(GameKey.Village); } }

        // Đổi dạng nông cụ vạn năng
        public bool Form { get { return Pressed(GameKey.Form); } }
        public bool God { get { return Input.GetKeyDown(KeyCode.F1); } }

        // Phím vừa bấm, để gán lại phím. None = chưa bấm gì.
        public KeyCode AnyKey
        {
            get
            {
                foreach (var key in AllKeys) if (key < KeyCode.Mouse0 && Input.GetKeyDown(key)) return key;
                return KeyCode.None;
            }
        }

        // Phím số vừa bấm, tính từ 0. -1 = không bấm.
        public int Number
        {
            get
            {
                for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
                return -1;
            }
        }

        public bool UseKey { get { return Held(GameKey.Use); } }
        public bool UseMouse { get { return Input.GetMouseButton(0); } }
        public Vector3 MousePosition { get { return Input.mousePosition; } }

        // Ô mới sau khi bấm phím số hoặc lăn chuột. first = ô ứng với phím số 1.
        public int ChooseSlot(int current, int count, int first = 0)
        {
            int number = Number;
            if (number >= 0 && number + first < count) return number + first;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel == 0f) return current;
            return (current + (wheel < 0f ? 1 : count - 1)) % count;
        }
    }
}
