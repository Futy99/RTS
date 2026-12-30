using System;

namespace RTS.Sim
{
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public readonly byte Value;
        public PlayerId(byte value) => Value = value;
        public bool Equals(PlayerId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => $"Player {Value}";
    }

    public readonly struct SquadId : IEquatable<SquadId>
    {
        public readonly int Value;
        public SquadId(int value) => Value = value;
        public bool Equals(SquadId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is SquadId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => $"Squad {Value}";
    }
}
