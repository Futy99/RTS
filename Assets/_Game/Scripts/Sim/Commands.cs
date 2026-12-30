using System.Numerics;

namespace RTS.Sim
{
    /// <summary>A request to change the simulation. The only way state changes from outside.</summary>
    public abstract class Command
    {
        public PlayerId Player { get; }
        protected Command(PlayerId player) => Player = player;
    }

    /// <summary>Development command; recruitment replaces it in the skirmish.</summary>
    public sealed class SpawnSquadCommand : Command
    {
        public Vector2 Position { get; }
        public Vector2 Facing { get; }
        public int Count { get; }

        public SpawnSquadCommand(PlayerId player, Vector2 position, Vector2 facing, int count) : base(player)
        {
            Position = position;
            Facing = facing;
            Count = count;
        }
    }

    public sealed class MoveSquadCommand : Command
    {
        public SquadId Squad { get; }
        public Vector2 Destination { get; }

        public MoveSquadCommand(PlayerId player, SquadId squad, Vector2 destination) : base(player)
        {
            Squad = squad;
            Destination = destination;
        }
    }
}
