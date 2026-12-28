using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Nông cụ")]
    public class ToolAsset : ScriptableObject
    {
        public ToolDef def = new ToolDef();
        public Sprite icon;       // để trống thì dùng hình tạm
    }
}
