using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Vùng đất")]
    public class RegionAsset : ScriptableObject
    {
        public RegionDef def = new RegionDef();
    }
}
