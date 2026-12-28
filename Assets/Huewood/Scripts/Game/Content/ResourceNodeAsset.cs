using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Tài nguyên trên bản đồ")]
    public class ResourceNodeAsset : ScriptableObject
    {
        public ResourceNodeDef def = new ResourceNodeDef();
        public Sprite[] variants; // các kiểu hình khác nhau của cùng một thứ. Để trống thì dùng hình tạm
    }
}
