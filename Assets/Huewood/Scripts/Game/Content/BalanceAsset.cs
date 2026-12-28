using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    [CreateAssetMenu(menuName = "Huewood/Balance")]
    public class BalanceAsset : ScriptableObject
    {
        public BalanceDef def = new BalanceDef();
    }
}
