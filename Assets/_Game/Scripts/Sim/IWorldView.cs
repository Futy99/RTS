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

        public SquadState(SquadId id, PlayerId owner, UnitType type, Stance stance, Vector2 position, Vector2 facing,
            Vector2 destination, Vector2 post, FormationType formation, int firstSoldier, int soldierCount, int alive,
            int target, bool moving, bool fighting)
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
        /// <summary>Waypoints the squad has still to reach.</summary>
        int PathLength(int squad);
        Vector2 PathPoint(int squad, int index);
        /// <summary>What happened in the last tick.</summary>
        IReadOnlyList<SimEvent> Events { get; }
    }
}
