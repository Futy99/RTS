using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    public readonly struct SquadState
    {
        public readonly SquadId Id;
        public readonly PlayerId Owner;
        public readonly UnitType Type;
        public readonly Stance Stance;
        public readonly Vector2 Position;
        public readonly Vector2 Facing;
        public readonly Vector2 Destination;
        public readonly Vector2 Post;
        public readonly FormationType Formation;
        public readonly int FirstSoldier;
        /// <summary>Soldiers from <see cref="FirstSoldier"/> on, dead included.</summary>
        public readonly int SoldierCount;
        public readonly int Alive;
        /// <summary>The enemy squad being attacked or chased, or -1.</summary>
        public readonly int Target;
        public readonly bool Moving;
        public readonly bool Fighting;
        /// <summary>The building being attacked on order, or -1.</summary>
        public readonly int TargetBuilding;
        /// <summary>The wagon being attacked on order, or -1.</summary>
        public readonly int TargetWagon;

        public SquadState(SquadId id, PlayerId owner, UnitType type, Stance stance, Vector2 position, Vector2 facing,
            Vector2 destination, Vector2 post, FormationType formation, int firstSoldier, int soldierCount, int alive,
            int target, bool moving, bool fighting, int targetBuilding, int targetWagon)
        {
            Id = id;
            Owner = owner;
            Type = type;
            Stance = stance;
            Position = position;
            Facing = facing;
            Destination = destination;
            Post = post;
            Formation = formation;
            FirstSoldier = firstSoldier;
            SoldierCount = soldierCount;
            Alive = alive;
            Target = target;
            Moving = moving;
            Fighting = fighting;
            TargetBuilding = targetBuilding;
            TargetWagon = targetWagon;
        }
    }

    public readonly struct BuildingState
    {
        public readonly PlayerId Owner;
        public readonly BuildingType Type;
        public readonly Vector2 Position;
        public readonly int Size;
        /// <summary>0 once destroyed.</summary>
        public readonly float Health;
        public readonly float MaxHealth;
        public readonly bool Built;
        /// <summary>0 to 1.</summary>
        public readonly float BuildProgress;
        public readonly int Queued;
        /// <summary>The squad in training, when <see cref="Queued"/> is above 0.</summary>
        public readonly UnitType Training;
        public readonly float TrainSecondsLeft;

        public BuildingState(PlayerId owner, BuildingType type, Vector2 position, int size, float health,
            float maxHealth, bool built, float buildProgress, int queued, UnitType training, float trainSecondsLeft)
        {
            Owner = owner;
            Type = type;
            Position = position;
            Size = size;
            Health = health;
            MaxHealth = maxHealth;
            Built = built;
            BuildProgress = buildProgress;
            Queued = queued;
            Training = training;
            TrainSecondsLeft = trainSecondsLeft;
        }
    }

    public readonly struct WagonState
    {
        public readonly PlayerId Owner;
        /// <summary>The building it trades for.</summary>
        public readonly int Building;
        public readonly Vector2 Position;
        public readonly Vector2 Facing;
        /// <summary>0 once destroyed.</summary>
        public readonly float Health;
        public readonly float MaxHealth;
        /// <summary>Driving back to the edge, empty.</summary>
        public readonly bool Returning;

        public WagonState(PlayerId owner, int building, Vector2 position, Vector2 facing, float health,
            float maxHealth, bool returning)
        {
            Owner = owner;
            Building = building;
            Position = position;
            Facing = facing;
            Health = health;
            MaxHealth = maxHealth;
            Returning = returning;
        }
    }

    public readonly struct ZoneState
    {
        public readonly Vector2 Position;
        public readonly float Radius;
        /// <summary>The owning player, or -1.</summary>
        public readonly int Owner;
        /// <summary>The player whose capture progress this is, or -1.</summary>
        public readonly int Capturer;
        public readonly float Progress; // 0 to 1
        public readonly bool Contested;

        public ZoneState(Vector2 position, float radius, int owner, int capturer, float progress, bool contested)
        {
            Position = position;
            Radius = radius;
            Owner = owner;
            Capturer = capturer;
            Progress = progress;
            Contested = contested;
        }
    }

    /// <summary>Read-only access for presentation and AI. A network client can implement it too.</summary>
    public interface IWorldView
    {
        int Tick { get; }
        /// <summary>Soldier rows, dead included.</summary>
        int SoldierCount { get; }
        int SquadCount { get; }
        Vector2 SoldierPosition(int index);
        Vector2 SlotPosition(int index);
        float Health(int index);
        bool Alive(int index);
        int SquadOfSoldier(int index);
        SquadState Squad(int index);
        /// <summary>Resource sites, fixed by the map.</summary>
        int SiteCount { get; }
        Vector2 Site(int index);
        /// <summary>Capturable zones, placed by the map.</summary>
        int ZoneCount { get; }
        ZoneState Zone(int index);
        int VictoryPoints(PlayerId player);
        /// <summary>Destroyed buildings keep their place.</summary>
        int BuildingCount { get; }
        BuildingState Building(int index);
        /// <summary>Points of the building's road, from the map edge to it; 0 without a road.</summary>
        int RoadLength(int building);
        Vector2 RoadPoint(int building, int index);
        /// <summary>Destroyed wagons keep their place.</summary>
        int WagonCount { get; }
        WagonState Wagon(int index);
        bool CanBuyWagon(PlayerId player, int building);
        float Supply(PlayerId player);
        bool CanPlace(PlayerId player, BuildingType type, Vector2 position);
        /// <summary>The winning player, or -1 while the match goes on.</summary>
        int Winner { get; }
        /// <summary>Waypoints the squad has still to reach.</summary>
        int PathLength(int squad);
        Vector2 PathPoint(int squad, int index);
        /// <summary>What happened in the last tick.</summary>
        IReadOnlyList<SimEvent> Events { get; }
    }
}
