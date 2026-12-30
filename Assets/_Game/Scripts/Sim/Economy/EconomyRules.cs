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
        public int MaxQueue = 5;

        /// <summary>Indexed by <see cref="BuildingType"/>.</summary>
        public BuildingDefinition[] Buildings =
        {
            new BuildingDefinition { Size = 6, Health = 4000f, Cost = 0f, BuildSeconds = 0f },
            new BuildingDefinition(),
        };

        public BuildingDefinition this[BuildingType type] => Buildings[(int)type];
    }
}
