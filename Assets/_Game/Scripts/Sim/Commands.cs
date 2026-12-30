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
        /// <summary>Facing to take on arrival; without it the squad keeps its direction of travel.</summary>
        public Vector2? Facing { get; }

        public MoveSquadCommand(PlayerId player, SquadId squad, Vector2 destination, Vector2? facing = null)
            : base(player)
        {
            Squad = squad;
            Destination = destination;
            Facing = facing;
        }
    }

    public sealed class SetFormationCommand : Command
    {
        public SquadId Squad { get; }
        public FormationType Formation { get; }

        public SetFormationCommand(PlayerId player, SquadId squad, FormationType formation) : base(player)
        {
            Squad = squad;
            Formation = formation;
        }
    }
}
