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

        // Placeholder values until unit definitions exist.
        const float SquadSpeed = 4f;
        const float SoldierSpeed = 5f;
        const float Spacing = 1.2f;
        const float SpawnJitter = 0.2f;

        readonly SimRandom _random;
        readonly Queue<Command> _pending = new Queue<Command>();
        readonly List<LoggedCommand> _log = new List<LoggedCommand>();
        SquadState[] _squads = new SquadState[16];
        Vector2[] _positions = new Vector2[256];
        Vector2[] _slots = new Vector2[256]; // local: x = right, y = forward

        public Simulation(uint seed) => _random = new SimRandom(seed);

        public int Tick { get; private set; }
        public int SoldierCount { get; private set; }
        public int SquadCount { get; private set; }
        public int RejectedCommands { get; private set; }
        public IReadOnlyList<LoggedCommand> CommandLog => _log;

        public Vector2 SoldierPosition(int index) => _positions[index];
        public SquadState Squad(int index) => _squads[index];

        public void Enqueue(Command command) => _pending.Enqueue(command);

        public void Step()
        {
            while (_pending.Count > 0)
                Apply(_pending.Dequeue());
            Move();
            Tick++;
        }

        public ulong StateHash()
        {
            var hash = 14695981039346656037UL;
            Add(ref hash, Tick);
            Add(ref hash, (int)_random.State);
            for (var i = 0; i < SquadCount; i++)
            {
                var squad = _squads[i];
                Add(ref hash, squad.Owner.Value);
                Add(ref hash, squad.Position);
                Add(ref hash, squad.Facing);
                Add(ref hash, squad.Destination);
                Add(ref hash, squad.SoldierCount);
            }
            for (var i = 0; i < SoldierCount; i++)
                Add(ref hash, _positions[i]);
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
                _ => false,
            };
            if (!accepted) RejectedCommands++;
        }

        bool TrySpawn(SpawnSquadCommand command)
        {
            if (command.Count < 1 || command.Count > MaxSquadSize) return false;
            if (!IsFinite(command.Position) || !IsFinite(command.Facing)) return false;

            var facing = command.Facing.LengthSquared() > 0.0001f ? Vector2.Normalize(command.Facing) : Vector2.UnitY;
            var first = SoldierCount;
            Grow(ref _positions, first + command.Count);
            Grow(ref _slots, first + command.Count);
            Grow(ref _squads, SquadCount + 1);

            var columns = (int)Math.Ceiling(Math.Sqrt(command.Count * 2));
            var rows = (command.Count + columns - 1) / columns;
            for (var i = 0; i < command.Count; i++)
            {
                var row = i / columns;
                var inRow = Math.Min(columns, command.Count - row * columns);
                _slots[first + i] = new Vector2(
                    (i % columns - (inRow - 1) * 0.5f) * Spacing,
                    ((rows - 1) * 0.5f - row) * Spacing);
                var jitter = new Vector2(
                    _random.Range(-SpawnJitter, SpawnJitter),
                    _random.Range(-SpawnJitter, SpawnJitter));
                _positions[first + i] = SlotPosition(command.Position, facing, _slots[first + i]) + jitter;
            }

            _squads[SquadCount] = new SquadState(new SquadId(SquadCount), command.Player, command.Position, facing,
                command.Position, first, command.Count);
            SquadCount++;
            SoldierCount += command.Count;
            return true;
        }

        bool TryMove(MoveSquadCommand command)
        {
            var index = command.Squad.Value;
            if (index < 0 || index >= SquadCount || !IsFinite(command.Destination)) return false;
            var squad = _squads[index];
            if (!squad.Owner.Equals(command.Player)) return false;

            var offset = command.Destination - squad.Position;
            var facing = offset.LengthSquared() > 0.01f ? Vector2.Normalize(offset) : squad.Facing;
            _squads[index] = new SquadState(squad.Id, squad.Owner, squad.Position, facing, command.Destination,
                squad.FirstSoldier, squad.SoldierCount);
            return true;
        }

        void Move()
        {
            for (var s = 0; s < SquadCount; s++)
            {
                var squad = _squads[s];
                var position = MoveTowards(squad.Position, squad.Destination, SquadSpeed * TickSeconds);
                _squads[s] = new SquadState(squad.Id, squad.Owner, position, squad.Facing, squad.Destination,
                    squad.FirstSoldier, squad.SoldierCount);

                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                    _positions[i] = MoveTowards(_positions[i], SlotPosition(position, squad.Facing, _slots[i]),
                        SoldierSpeed * TickSeconds);
            }
        }

        static Vector2 SlotPosition(Vector2 anchor, Vector2 facing, Vector2 slot)
        {
            var right = new Vector2(facing.Y, -facing.X);
            return anchor + right * slot.X + facing * slot.Y;
        }

        static Vector2 MoveTowards(Vector2 from, Vector2 to, float maxDistance)
        {
            var offset = to - from;
            var distance = offset.Length();
            return distance <= maxDistance ? to : from + offset * (maxDistance / distance);
        }

        static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);

        static void Grow<T>(ref T[] array, int required)
        {
            if (required > array.Length)
                Array.Resize(ref array, Math.Max(required, array.Length * 2));
        }
    }
}
