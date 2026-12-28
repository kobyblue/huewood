using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Nông sản")]
    public class CropAsset : ScriptableObject
    {
        public CropDef def = new CropDef();
        public Sprite[] stages;   // 4 hình: mới gieo, nảy mầm, gần chín, chín. Để trống thì dùng hình tạm
    }
}
