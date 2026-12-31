using System;

namespace RTS.Sim
{
    /// <summary>Every combat number. The values here are placeholders; the game reads them from an asset.</summary>
    [Serializable]
    public sealed class CombatRules
    {
        /// <summary>Indexed by <see cref="UnitType"/>.</summary>
        public UnitDefinition[] Units =
        {
            new UnitDefinition { Damage = 12f, Reach = 1.7f, VsCavalry = 2.2f, ArrowDamageTaken = 1.3f },
            new UnitDefinition
            {
                Cost = 120f, Health = 110f, Damage = 15f, AttackSeconds = 1.1f, Reach = 1.2f, ArrowDamageTaken = 0.7f,
                VsSpearmen = 1.4f, BuildingDamage = 1.2f,
            },
            new UnitDefinition
            {
                Cost = 120f, Health = 70f, Damage = 6f, AttackSeconds = 1.3f, Reach = 1.1f, EngageRadius = 1.8f,
                Range = 30f, ArrowDamage = 28f, ArrowHitChance = 0.6f, VolleySeconds = 2f, SquadSpeed = 4.2f, SoldierSpeed = 5.7f, BuildingDamage = 0.25f,
            },
            new UnitDefinition
            {
                SquadSize = 12, Cost = 150f, Health = 200f, Damage = 18f, Reach = 1.4f, ArrowDamageTaken = 0.8f,
                SquadSpeed = 7.5f, SoldierSpeed = 9.5f, ChargeBonus = 3f, VsArchers = 1.8f, VsSwordsmen = 1.8f, BuildingDamage = 0.7f,
            },
            // Builders: they construct, and never fight.
            new UnitDefinition
            {
                SquadSize = 2, Cost = 75f, Health = 60f, Damage = 0f, EngageRadius = 0f, TrainSeconds = 10f,
                BuildingDamage = 0f,
            },
        };

        public float FlankDamage = 1.35f;
        public float RearDamage = 1.7f;
        public float ArrowSpeed = 25f;

        public float ChargeRunUp = 6f;
        public float ChargeSeconds = 2f;

        public float ShieldWallArrowDamage = 0.35f;
        public float ShieldWallSpeed = 0.6f;
        public float SpearWallSpeed = 0.5f;
        public float SpearWallVsCavalry = 1.5f;
        public float SpearWallFlankDamage = 1.5f;

        public float DefendSight = 14f;
        public float DefendLeash = 12f;
        public float AggressiveSight = 30f;
        public float AggressiveLeash = 30f;
        public float HoldSoldierLeash = 1.2f;
        public float SoldierLeash = 5f;

        public EconomyRules Economy = new EconomyRules();
        public TerritoryRules Territory = new TerritoryRules();

        public UnitDefinition this[UnitType type] => Units[(int)type];
    }
}
