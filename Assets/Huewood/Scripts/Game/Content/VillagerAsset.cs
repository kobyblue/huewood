using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Dân làng")]
    public class VillagerAsset : ScriptableObject
    {
        public VillagerDef def = new VillagerDef();
        public Sprite sprite;     // để trống thì dùng hình tạm vẽ theo các màu ở trên
    }
}
