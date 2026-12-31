using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    internal enum SquadOrder : byte
    {
        None,
        Move,
        Attack,
        Raze,
        Build,
        Raid,
    }

    internal sealed class SquadData
    {
        public const int TrailLength = 64;

        public PlayerId Owner;
        public UnitType Type;
        public Stance Stance;
        public Vector2 Position;
        public Vector2 Facing;
        public Vector2 Destination;
        public Vector2 ArrivalFacing;
        public bool HasArrivalFacing;
        public FormationType Formation;
        public int FirstSoldier;
        public int SoldierCount; // rows, dead included
        public int Alive;
        public readonly List<Vector2> Path = new List<Vector2>();
        public int PathIndex;

        public SquadOrder Order;
        public int TargetSquad = -1;
        public int TargetBuilding = -1;
        public int TargetWagon = -1;
        /// <summary>Where the squad was last told to be; stances are measured from here.</summary>
        public Vector2 Post;
        public Vector2 PostFacing;
        /// <summary>Moving by its own choice after an enemy.</summary>
        public bool Auto;

        public bool Blocked;
        public bool Advanced;
        public int Contacts; // soldiers with an enemy in reach
        public float Run; // metres covered without stopping
        public int ChargeTicks;

        /// <summary>Recent anchor positions, about 1 m apart, for soldiers that lost sight of their slot.</summary>
        public readonly Vector2[] Trail = new Vector2[TrailLength];
        public int TrailCount;

        public bool Moving => PathIndex < Path.Count;

        public void Stop()
        {
            Path.Clear();
            PathIndex = 0;
        }
    }

    internal struct ArrowData
    {
        public int Victim; // -1 when the arrow is not for a soldier
        public BuildingData Building; // null unless the arrow is for a building
        public int Wagon; // for an arrow with neither soldier nor building
        public int ImpactTick;
        public float Damage;
        public Vector2 From;
    }

    internal sealed class BuildingData
    {
        public PlayerId Owner;
        public BuildingType Type;
        public Vector2 Centre;
        public int CellX;
        public int CellY;
        public int Size;
        public float Health; // 0 = destroyed; the row stays
        public float Progress; // 0 to 1; 1 = finished
        public Road Road; // null without one; stays when the building is destroyed
        public int TrainTicksLeft;
        public readonly List<UnitType> Queue = new List<UnitType>();

        /// <summary>The point of the footprint nearest to the position.</summary>
        public Vector2 Closest(Vector2 position)
        {
            var half = new Vector2(Size * 0.5f);
            return Vector2.Clamp(position, Centre - half, Centre + half);
        }
    }

    internal sealed class WagonData
    {
        public PlayerId Owner;
        public int Building;
        public Road Road;
        public float Health; // 0 = destroyed; the row stays
        public float Travelled; // metres from the map edge
        public bool Returning;

        /// <summary>Where it is now; soldiers ask often, so it is kept.</summary>
        public Vector2 Position;
        public Vector2 Facing;

        // Keeps a building right at the edge from being paid every tick.
        public float Length => Math.Max(2f, Road.Length);

        public void Place()
        {
            Position = Road.At(Travelled, out Facing);
            if (Returning) Facing = -Facing;
        }

        /// <summary>Where it will be after driving that many metres more.</summary>
        public Vector2 PositionAfter(float metres)
        {
            var round = 2f * Length;
            var phase = ((Returning ? round - Travelled : Travelled) + metres) % round;
            return Road.At(phase <= Length ? phase : round - phase, out _);
        }
    }

    internal sealed class ZoneData
    {
        public int Owner = -1;
        public int Capturer = -1; // whose progress it is; -1 without any
        public int Progress; // ticks
        public bool Contested;
    }

    internal sealed class SimState
    {
        public readonly List<ZoneData> Zones = new List<ZoneData>();
        public readonly List<SquadData> Squads = new List<SquadData>();
        public readonly List<ArrowData> Arrows = new List<ArrowData>();
        public readonly List<(int victim, float amount)> Damage = new List<(int, float)>();
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public readonly List<BuildingData> Buildings = new List<BuildingData>();
        public readonly List<WagonData> Wagons = new List<WagonData>();
        public readonly List<(int wagon, float amount)> WagonDamage = new List<(int, float)>();
        public readonly List<(BuildingData building, float amount)> BuildingDamage = new List<(BuildingData, float)>();
        public readonly float[] Supply = new float[256]; // per player
        public readonly bool[] HasHadMain = new bool[256];
        public readonly int[] Points = new int[256]; // Victory Points left, per player
        public readonly int[] Drain = new int[256]; // ticks of zone ownership against each player, not yet a point
        public int Winner = -1;

        // One row per soldier ever spawned; a soldier with no health is dead.
        public Vector2[] Positions = new Vector2[256];
        public Vector2[] Slots = new Vector2[256]; // world-space slot of each soldier
        public int[] SquadOf = new int[256];
        public float[] Health = new float[256];
        public int[] Rank = new int[256]; // place in the formation, 0 to Alive-1
        public float[] Cooldown = new float[256];
        public int[] Target = new int[256]; // melee target, or -1
        public int SoldierCount;

        public void Reserve(int soldiers)
        {
            if (soldiers <= Positions.Length) return;
            var size = Math.Max(soldiers, Positions.Length * 2);
            Array.Resize(ref Positions, size);
            Array.Resize(ref Slots, size);
            Array.Resize(ref SquadOf, size);
            Array.Resize(ref Health, size);
            Array.Resize(ref Rank, size);
            Array.Resize(ref Cooldown, size);
            Array.Resize(ref Target, size);
        }
    }
}
