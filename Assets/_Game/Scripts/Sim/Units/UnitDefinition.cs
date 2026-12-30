using System;

namespace RTS.Sim
{
    /// <summary>One unit type's numbers. All are placeholders until balance is settled.</summary>
    [Serializable]
    public sealed class UnitDefinition
    {
        public int SquadSize = 20;
        public float Cost = 100f; // per full squad
        public float Health = 100f;
        public float Damage = 10f;
        public float HitChance = 0.7f;
        public float AttackSeconds = 1.2f;
        public float Reach = 1.3f; // centre to centre
        public float EngageRadius = 3.5f;
        public float Range; // 0 = no ranged attack
        public float ArrowDamage;
        public float ArrowHitChance = 0.5f;
        public float VolleySeconds = 2.5f;
        public float ArrowDamageTaken = 1f;
        public float SquadSpeed = MovementSettings.SquadSpeed;
        public float SoldierSpeed = MovementSettings.SoldierSpeed;
        public float ChargeBonus = 1f;
        public float VsSpearmen = 1f;
        public float VsSwordsmen = 1f;
        public float VsArchers = 1f;
        public float VsCavalry = 1f;
        public float TrainSeconds = 15f; // per full squad
        public float BuildingDamage = 1f; // multiplier against buildings

        public float DamageAgainst(UnitType type) => type switch
        {
            UnitType.Spearmen => VsSpearmen,
            UnitType.Swordsmen => VsSwordsmen,
            UnitType.Archers => VsArchers,
            _ => VsCavalry,
        };
    }
}
