using System.IO;
using System.Linq;
using Huewood.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Huewood.EditorTools
{
    // Menu "Huewood" trên thanh menu của Unity
    [InitializeOnLoad]
    public static class HuewoodMenu
    {
        const string MainScene = "Assets/Huewood/Scenes/Main.unity";

        // Mới mở project thì Unity hiện một scene trống chưa lưu: chuyển sang scene Main để bấm Play là chơi được
        static HuewoodMenu()
        {
            EditorApplication.delayCall += () =>
            {
                var scene = SceneManager.GetActiveScene();
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                if (string.IsNullOrEmpty(scene.path) && !scene.isDirty && File.Exists(MainScene)) EditorSceneManager.OpenScene(MainScene);
            };
        }

        [MenuItem("Huewood/Mở scene Main")]
        static void OpenMain()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MainScene);
        }

        [MenuItem("Huewood/Kiểm tra dữ liệu")]
        static void ValidateData()
        {
            var problems = ContentCatalog.Load().Validate();
            foreach (var p in problems) Debug.LogError("[Huewood] " + p);
            if (problems.Count == 0) Debug.Log("[Huewood] Dữ liệu không có lỗi.");
        }

        [MenuItem("Huewood/Mở thư mục bản lưu")]
        static void OpenSaveFolder() { EditorUtility.RevealInFinder(SavePath(0)); }

        [MenuItem("Huewood/Xóa bản lưu")]
        static void DeleteSave()
        {
            var saves = Enumerable.Range(0, SaveService.Slots).Select(SavePath).Where(File.Exists).ToList();
            if (saves.Count == 0) { Debug.Log("[Huewood] Chưa có bản lưu nào."); return; }
            if (EditorUtility.DisplayDialog("Xóa bản lưu", "Xóa cả " + saves.Count + " ô lưu đang có? Không khôi phục lại được.", "Xóa", "Hủy")) saves.ForEach(File.Delete);
        }

        static string SavePath(int slot) { return Path.Combine(Application.persistentDataPath, SaveService.FileName(slot)); }

        // Phòng khi scene Main bị hỏng hoặc mất
        [MenuItem("Huewood/Tạo lại scene Main")]
        static void RebuildMain()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameBootstrap>();
            Directory.CreateDirectory(Path.GetDirectoryName(MainScene));
            EditorSceneManager.SaveScene(scene, MainScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        }
    }
}
