using System;

namespace RTS.Sim
{
    /// <summary>One building type's numbers. All are placeholders.</summary>
    [Serializable]
    public sealed class BuildingDefinition
    {
        public int Size = 4; // square footprint, metres
        public float Health = 1200f;
        public float Cost = 200f;
        public float BuildSeconds = 20f;
    }
}
