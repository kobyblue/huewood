using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Công thức")]
    public class RecipeAsset : ScriptableObject
    {
        public RecipeDef def = new RecipeDef();
    }
}
