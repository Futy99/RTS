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
        public UnitType Type { get; }

        public SpawnSquadCommand(PlayerId player, Vector2 position, Vector2 facing, int count,
            UnitType type = UnitType.Spearmen) : base(player)
        {
            Position = position;
            Facing = facing;
            Count = count;
            Type = type;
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

    /// <summary>Follow and fight one enemy squad until it is gone.</summary>
    public sealed class AttackSquadCommand : Command
    {
        public SquadId Squad { get; }
        public SquadId Target { get; }

        public AttackSquadCommand(PlayerId player, SquadId squad, SquadId target) : base(player)
        {
            Squad = squad;
            Target = target;
        }
    }

    public sealed class SetStanceCommand : Command
    {
        public SquadId Squad { get; }
        public Stance Stance { get; }

        public SetStanceCommand(PlayerId player, SquadId squad, Stance stance) : base(player)
        {
            Squad = squad;
            Stance = stance;
        }
    }

    /// <summary>Places a finished building for free: match setup and development.</summary>
    public sealed class SpawnBuildingCommand : Command
    {
        public BuildingType Type { get; }
        public Vector2 Position { get; }

        public SpawnBuildingCommand(PlayerId player, BuildingType type, Vector2 position) : base(player)
        {
            Type = type;
            Position = position;
        }
    }

    public sealed class PlaceBuildingCommand : Command
    {
        public BuildingType Type { get; }
        public Vector2 Position { get; }

        public PlaceBuildingCommand(PlayerId player, BuildingType type, Vector2 position) : base(player)
        {
            Type = type;
            Position = position;
        }
    }

    /// <summary>Queue one squad at a barracks.</summary>
    public sealed class RecruitCommand : Command
    {
        public int Building { get; }
        public UnitType Type { get; }

        public RecruitCommand(PlayerId player, int building, UnitType type) : base(player)
        {
            Building = building;
            Type = type;
        }
    }

    /// <summary>Send a builder crew to work on one of your unfinished buildings.</summary>
    public sealed class BuildCommand : Command
    {
        public SquadId Squad { get; }
        public int Building { get; }

        public BuildCommand(PlayerId player, SquadId squad, int building) : base(player)
        {
            Squad = squad;
            Building = building;
        }
    }

    public sealed class AttackBuildingCommand : Command
    {
        public SquadId Squad { get; }
        public int Building { get; }

        public AttackBuildingCommand(PlayerId player, SquadId squad, int building) : base(player)
        {
            Squad = squad;
            Building = building;
        }
    }

    /// <summary>Buy a trade wagon at your main building or an outpost.</summary>
    public sealed class BuyWagonCommand : Command
    {
        public int Building { get; }

        public BuyWagonCommand(PlayerId player, int building) : base(player) => Building = building;
    }

    /// <summary>Follow one enemy wagon until it is destroyed.</summary>
    public sealed class AttackWagonCommand : Command
    {
        public SquadId Squad { get; }
        public int Wagon { get; }

        public AttackWagonCommand(PlayerId player, SquadId squad, int wagon) : base(player)
        {
            Squad = squad;
            Wagon = wagon;
        }
    }
}
