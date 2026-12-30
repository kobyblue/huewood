using System;
using System.IO;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Đọc và ghi bản lưu dạng JSON, mỗi ô lưu một file
    public class SaveService
    {
        public const int Slots = 3;

        readonly string folder;

        public int Slot;   // ô đang chơi, tính từ 0

        public SaveService(string folder, int slot = 0)
        {
            this.folder = folder;
            Slot = Mathf.Clamp(slot, 0, Slots - 1);
        }

        // Ô 1 giữ tên file cũ, nên bản lưu từ trước khi có nhiều ô vẫn mở được
        public static string FileName(int slot) { return slot == 0 ? "huewood_save.json" : "huewood_save_" + (slot + 1) + ".json"; }

        string PathOf(int slot) { return Path.Combine(folder, FileName(slot)); }

        public void Save(GameState state)
        {
            string path = PathOf(Slot);
            try
            {
                // Ghi ra file tạm trước để không hỏng bản lưu cũ nếu máy tắt giữa chừng
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(state));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (Exception e) { Debug.LogError("Không lưu được game: " + e.Message); }
        }

        // Bản lưu của ô đang chơi. Trả về null nếu chưa có hoặc không dùng được.
        public GameState Load(GameDatabase db)
        {
            var state = Read(Slot, db);
            if (state == null && File.Exists(PathOf(Slot))) KeepBrokenCopy();
            return state;
        }

        // Đọc một ô bất kỳ, không đổi gì trên máy. null = ô trống hoặc bản lưu hỏng.
        public GameState Read(int slot, GameDatabase db)
        {
            string path = PathOf(slot);
            if (!File.Exists(path)) return null;
            try
            {
                var state = JsonUtility.FromJson<GameState>(File.ReadAllText(path));
                if (SaveUpgrader.Prepare(state, db)) return state;
                Debug.LogWarning("Bản lưu không khớp với phiên bản game này.");
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được bản lưu: " + e.Message); }
            return null;
        }

        // Giữ lại bản lưu hỏng, vì lần lưu tới sẽ ghi đè lên nó
        void KeepBrokenCopy()
        {
            string path = PathOf(Slot);
            try { File.Copy(path, path + ".broken", true); }
            catch (Exception e) { Debug.LogWarning("Không giữ lại được bản lưu hỏng: " + e.Message); }
        }
    }
}
