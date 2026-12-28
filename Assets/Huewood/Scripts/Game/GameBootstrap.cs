using System.Collections.Generic;
using UnityEngine;

namespace Huewood.Game
{
    // Điểm bắt đầu, gắn sẵn trong scene Main. Dữ liệu có lỗi thì hiện lỗi lên màn hình thay vì chạy tiếp.
    public class GameBootstrap : MonoBehaviour
    {
        readonly List<string> problems = new List<string>();

        void Awake()
        {
#if !ENABLE_LEGACY_INPUT_MANAGER
            problems.Add("Vào Edit > Project Settings > Player > Other Settings, đổi Active Input Handling thành Both rồi mở lại Unity.");
#endif
            var content = ContentCatalog.Load();
            problems.AddRange(content.Validate());
            if (problems.Count == 0) gameObject.AddComponent<GameController>().Init(content);
            else foreach (var p in problems) Debug.LogError("[Huewood] " + p);
        }

        void OnGUI()
        {
            if (problems.Count > 0) GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), "Chưa chạy được game:\n- " + string.Join("\n- ", problems));
        }
    }
}
