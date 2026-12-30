using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    internal sealed class SquadData
    {
        public const int TrailLength = 64;

        public PlayerId Owner;
        public Vector2 Position;
        public Vector2 Facing;
        public Vector2 Destination;
        public Vector2 ArrivalFacing;
        public bool HasArrivalFacing;
        public FormationType Formation;
        public int FirstSoldier;
        public int SoldierCount;
        public int MaxColumns = int.MaxValue;
        public readonly List<Vector2> Path = new List<Vector2>();
        public int PathIndex;

        /// <summary>Recent anchor positions, about 1 m apart, for soldiers that lost sight of their slot.</summary>
        public readonly Vector2[] Trail = new Vector2[TrailLength];
        public int TrailCount;

        public bool Moving => PathIndex < Path.Count;
    }

    internal sealed class SimState
    {
        public readonly List<SquadData> Squads = new List<SquadData>();
        public Vector2[] Positions = new Vector2[256];
        public Vector2[] Slots = new Vector2[256]; // world-space slot of each soldier
        public int[] SquadOf = new int[256];
        public int SoldierCount;

        public void Reserve(int soldiers)
        {
            if (soldiers <= Positions.Length) return;
            var size = Math.Max(soldiers, Positions.Length * 2);
            Array.Resize(ref Positions, size);
            Array.Resize(ref Slots, size);
            Array.Resize(ref SquadOf, size);
        }
    }
}
