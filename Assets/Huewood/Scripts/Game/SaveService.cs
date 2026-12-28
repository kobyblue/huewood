using System;
using System.IO;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Đọc và ghi bản lưu dạng JSON
    public class SaveService
    {
        public const string FileName = "huewood_save.json";

        readonly string path;

        public SaveService(string folder) { path = Path.Combine(folder, FileName); }

        public void Save(GameState state)
        {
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

        // Trả về null nếu chưa có bản lưu hoặc bản lưu không dùng được
        public GameState Load(GameDatabase db)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var state = JsonUtility.FromJson<GameState>(File.ReadAllText(path));
                if (SaveUpgrader.Prepare(state, db)) return state;
                Debug.LogWarning("Bản lưu không khớp với phiên bản game này.");
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được bản lưu: " + e.Message); }
            KeepBrokenCopy();
            return null;
        }

        // Giữ lại bản lưu hỏng, vì lần lưu tới sẽ ghi đè lên nó
        void KeepBrokenCopy()
        {
            try { File.Copy(path, path + ".broken", true); }
            catch (Exception e) { Debug.LogWarning("Không giữ lại được bản lưu hỏng: " + e.Message); }
        }
    }
}
