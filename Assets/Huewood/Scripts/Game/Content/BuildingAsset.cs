using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Công trình")]
    public class BuildingAsset : ScriptableObject
    {
        public BuildingDef def = new BuildingDef();
        public Sprite sprite;     // để trống thì dùng hình tạm
    }
}
