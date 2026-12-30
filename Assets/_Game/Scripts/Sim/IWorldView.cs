using System.Numerics;

namespace RTS.Sim
{
    public readonly struct SquadState
    {
        public readonly SquadId Id;
        public readonly PlayerId Owner;
        public readonly Vector2 Position;
        public readonly Vector2 Facing;
        public readonly Vector2 Destination;
        public readonly int FirstSoldier;
        public readonly int SoldierCount;

        public SquadState(SquadId id, PlayerId owner, Vector2 position, Vector2 facing, Vector2 destination,
            int firstSoldier, int soldierCount)
        {
            Id = id;
            Owner = owner;
            Position = position;
            Facing = facing;
            Destination = destination;
            FirstSoldier = firstSoldier;
            SoldierCount = soldierCount;
        }
    }

    /// <summary>Read-only access for presentation and AI. A network client can implement it too.</summary>
    public interface IWorldView
    {
        int Tick { get; }
        int SoldierCount { get; }
        int SquadCount { get; }
        Vector2 SoldierPosition(int index);
        SquadState Squad(int index);
    }
}
