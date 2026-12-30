using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Nhiệm vụ")]
    public class QuestAsset : ScriptableObject
    {
        public QuestDef def = new QuestDef();
    }
}
