using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Vật phẩm")]
    public class ItemAsset : ScriptableObject
    {
        public ItemDef def = new ItemDef();
        public Sprite icon;       // để trống thì dùng hình tạm
    }
}
