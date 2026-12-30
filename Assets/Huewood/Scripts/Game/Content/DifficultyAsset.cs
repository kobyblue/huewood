using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Độ khó")]
    public class DifficultyAsset : ScriptableObject
    {
        public DifficultyDef def = new DifficultyDef();
    }
}
