using RTS.Sim;
using UnityEngine;

namespace RTS.Content
{
    /// <summary>The combat numbers the game plays with; edit them in the Inspector.</summary>
    [CreateAssetMenu(menuName = "RTS/Combat rules")]
    public sealed class RulesAsset : ScriptableObject
    {
        [SerializeField] CombatRules _rules = new CombatRules();

        public CombatRules Rules => _rules;
    }
}
