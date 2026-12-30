using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    public readonly struct LoggedCommand
    {
        public readonly int Tick;
        public readonly byte[] Data;

        public LoggedCommand(int tick, byte[] data)
        {
            Tick = tick;
            Data = data;
        }
    }

    public sealed class Simulation : IWorldView
    {
        public const int TicksPerSecond = 20;
        public const float TickSeconds = 1f / TicksPerSecond;
        public const int MaxSquadSize = 500;

        const float SpawnJitter = 0.2f;

        readonly SimRandom _random;
        readonly Queue<Command> _pending = new Queue<Command>();
        readonly List<LoggedCommand> _log = new List<LoggedCommand>();
        readonly SimState _state = new SimState();
        readonly NavGrid _grid;
        readonly Pathfinder _pathfinder;
        readonly SpatialHash _hash;
        readonly SquadMovement _squadMovement;
        readonly SoldierMovement _soldierMovement;

        public Simulation(uint seed) : this(seed, MapDefinition.Open(256, 256)) { }

        public Simulation(uint seed, MapDefinition map)
        {
            _random = new SimRandom(seed);
            _grid = new NavGrid(map);
            _pathfinder = new Pathfinder(_grid);
            _hash = new SpatialHash(map.Width, map.Height);
            _squadMovement = new SquadMovement(_state, _grid, _hash);
            _soldierMovement = new SoldierMovement(_state, _grid, _hash);
        }

        public int Tick { get; private set; }
        public int SoldierCount => _state.SoldierCount;
        public int SquadCount => _state.Squads.Count;
        public int RejectedCommands { get; private set; }
        public IReadOnlyList<LoggedCommand> CommandLog => _log;

        public Vector2 SoldierPosition(int index) => _state.Positions[index];
        public Vector2 SlotPosition(int index) => _state.Slots[index];

        public SquadState Squad(int index)
        {
            var squad = _state.Squads[index];
            return new SquadState(new SquadId(index), squad.Owner, squad.Position, squad.Facing, squad.Destination,
                squad.Formation, squad.FirstSoldier, squad.SoldierCount);
        }

        public int PathLength(int squad) => _state.Squads[squad].Path.Count - _state.Squads[squad].PathIndex;

        public Vector2 PathPoint(int squad, int index) =>
            _state.Squads[squad].Path[_state.Squads[squad].PathIndex + index];

        public void Enqueue(Command command) => _pending.Enqueue(command);

        public void Step()
        {
            while (_pending.Count > 0)
                Apply(_pending.Dequeue());
            _hash.Rebuild(_state.Positions, _state.SoldierCount);
            _squadMovement.Step(TickSeconds);
            _soldierMovement.Step(TickSeconds);
            Tick++;
        }

        public ulong StateHash()
        {
            var hash = 14695981039346656037UL;
            Add(ref hash, Tick);
            Add(ref hash, (int)_random.State);
            foreach (var squad in _state.Squads)
            {
                Add(ref hash, squad.Owner.Value);
                Add(ref hash, squad.Position);
                Add(ref hash, squad.Facing);
                Add(ref hash, squad.Destination);
                Add(ref hash, (int)squad.Formation);
                Add(ref hash, squad.SoldierCount);
                Add(ref hash, squad.Path.Count - squad.PathIndex);
            }
            for (var i = 0; i < SoldierCount; i++)
                Add(ref hash, _state.Positions[i]);
            return hash;
        }

        static void Add(ref ulong hash, int value) => hash = (hash ^ (uint)value) * 1099511628211UL;

        static void Add(ref ulong hash, Vector2 value)
        {
            Add(ref hash, BitConverter.SingleToInt32Bits(value.X));
            Add(ref hash, BitConverter.SingleToInt32Bits(value.Y));
        }

        void Apply(Command command)
        {
            _log.Add(new LoggedCommand(Tick, CommandSerializer.Serialize(command)));
            var accepted = command switch
            {
                SpawnSquadCommand spawn => TrySpawn(spawn),
                MoveSquadCommand move => TryMove(move),
                SetFormationCommand formation => TrySetFormation(formation),
                _ => false,
            };
            if (!accepted) RejectedCommands++;
        }

        bool TrySpawn(SpawnSquadCommand command)
        {
            if (command.Count < 1 || command.Count > MaxSquadSize) return false;
            if (!IsFinite(command.Position) || !IsFinite(command.Facing)) return false;

            var facing = command.Facing.LengthSquared() > 0.0001f ? Vector2.Normalize(command.Facing) : Vector2.UnitY;
            var position = _grid.NearestWalkable(command.Position);
            var squad = new SquadData
            {
                Owner = command.Player,
                Position = position,
                Destination = position,
                Facing = facing,
                FirstSoldier = _state.SoldierCount,
                SoldierCount = command.Count,
            };

            _state.Reserve(_state.SoldierCount + command.Count);
            var right = new Vector2(facing.Y, -facing.X);
            for (var i = 0; i < command.Count; i++)
            {
                var soldier = squad.FirstSoldier + i;
                var local = Formation.Slot(squad.Formation, i, command.Count, int.MaxValue, MovementSettings.Spacing);
                var slot = position + right * local.X + facing * local.Y;
                var jitter = new Vector2(
                    _random.Range(-SpawnJitter, SpawnJitter),
                    _random.Range(-SpawnJitter, SpawnJitter));
                _state.SquadOf[soldier] = _state.Squads.Count;
                _state.Slots[soldier] = slot;
                _state.Positions[soldier] = _grid.NearestWalkable(slot + jitter);
            }
            _state.Squads.Add(squad);
            _state.SoldierCount += command.Count;
            return true;
        }

        bool TryMove(MoveSquadCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || !IsFinite(command.Destination)) return false;
            if (command.Facing.HasValue && !IsFinite(command.Facing.Value)) return false;

            squad.HasArrivalFacing = command.Facing.HasValue && command.Facing.Value.LengthSquared() > 0.0001f;
            if (squad.HasArrivalFacing) squad.ArrivalFacing = Vector2.Normalize(command.Facing.Value);

            var width = Formation.Width(squad.Formation, squad.SoldierCount, MovementSettings.Spacing);
            _pathfinder.Find(squad.Position, command.Destination, width * 0.5f + 0.5f, squad.Path);
            squad.PathIndex = 0;
            squad.Destination = squad.Path.Count > 0 ? squad.Path[squad.Path.Count - 1] : squad.Position;
            squad.TrailCount = 0;
            squad.Trail[squad.TrailCount++] = squad.Position;
            return true;
        }

        bool TrySetFormation(SetFormationCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || command.Formation > FormationType.Square) return false;
            squad.Formation = command.Formation;
            return true;
        }

        SquadData OwnedSquad(SquadId id, PlayerId player)
        {
            if (id.Value < 0 || id.Value >= _state.Squads.Count) return null;
            var squad = _state.Squads[id.Value];
            return squad.Owner.Equals(player) ? squad : null;
        }

        static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
    }
}
