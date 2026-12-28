using UnityEngine;

namespace Huewood.Game
{
    // Nơi duy nhất đọc bàn phím và chuột. Muốn đổi phím hay chuyển sang Input System thì chỉ sửa file này.
    public class PlayerInput
    {
        public PlayerInput() { Input.imeCompositionMode = IMECompositionMode.Off; } // tránh bộ gõ tiếng Việt nuốt phím

        public Vector2 Move
        {
            get
            {
                var m = Vector2.zero;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) m.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) m.x += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) m.y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) m.y += 1f;
                return m;
            }
        }

        public bool Cancel { get { return Input.GetKeyDown(KeyCode.Escape); } }
        public bool Interact { get { return Input.GetKeyDown(KeyCode.E); } }
        public bool UseKey { get { return Input.GetKey(KeyCode.Space); } }
        public bool UseMouse { get { return Input.GetMouseButton(0); } }
        public Vector3 MousePosition { get { return Input.mousePosition; } }

        // Ô công cụ mới sau khi bấm phím số hoặc lăn chuột
        public int ChooseSlot(int current, int count)
        {
            for (int i = 0; i < Mathf.Min(count, 9); i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel == 0f) return current;
            return (current + (wheel < 0f ? 1 : count - 1)) % count;
        }
    }
}
