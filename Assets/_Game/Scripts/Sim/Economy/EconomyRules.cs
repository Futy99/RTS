using System;

namespace RTS.Sim
{
    /// <summary>Supply and building numbers. Placeholders: the design document leaves them open.</summary>
    [Serializable]
    public sealed class EconomyRules
    {
        public float StartingSupply = 300f;
        public float IncomePerSecond = 4f; // per main building
        public float BuildRadius = 22f; // from your main building
        public float OutpostRadius = 15f;
        public int MaxQueue = 5;
        public float DepotIncomePerSecond = 3f; // per finished depot inside your range
        public const float SiteSnapMetres = 3f; // how near a site a depot may be ordered

        public float WagonCost = 100f;
        public float WagonHealth = 200f;
        public float WagonSpeed = 4f;
        public float WagonIncomePerSecond = 1.5f; // per wagon while unharmed, whatever its road
        public int MaxWagons = 3; // per main building or outpost
        public float WagonRadius = 1.5f; // added to a soldier's reach
        public float WagonArrowDamageTaken = 0.25f;

        /// <summary>Indexed by <see cref="BuildingType"/>.</summary>
        public BuildingDefinition[] Buildings =
        {
            new BuildingDefinition { Size = 6, Health = 4000f, Cost = 0f, BuildSeconds = 0f },
            new BuildingDefinition(),
            new BuildingDefinition { Size = 4, Health = 1500f, Cost = 150f, BuildSeconds = 25f },
            new BuildingDefinition { Size = 4, Health = 800f, Cost = 150f, BuildSeconds = 20f },
        };

        /// <summary>How far a finished building of this type opens the ground to its owner.</summary>
        public float RadiusOf(BuildingType type) =>
            type == BuildingType.Main ? BuildRadius : type == BuildingType.Outpost ? OutpostRadius : 0f;

        public BuildingDefinition this[BuildingType type] => Buildings[(int)type];
    }
}
