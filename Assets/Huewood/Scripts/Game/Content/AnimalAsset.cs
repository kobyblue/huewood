using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Thú rừng")]
    public class AnimalAsset : ScriptableObject
    {
        public AnimalDef def = new AnimalDef();
        public Sprite sprite;     // để trống thì dùng hình tạm
    }
}
