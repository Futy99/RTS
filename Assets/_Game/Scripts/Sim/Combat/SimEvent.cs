using System.Numerics;

namespace RTS.Sim
{
    public enum SimEventType : byte
    {
        Died,
        Strike,
        Arrow,
    }

    /// <summary>Something that happened in the last tick, for presentation.</summary>
    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly int Soldier;
        public readonly Vector2 From;
        public readonly Vector2 To;
        public readonly float Seconds;

        public SimEvent(SimEventType type, int soldier, Vector2 from, Vector2 to, float seconds = 0f)
        {
            Type = type;
            Soldier = soldier;
            From = from;
            To = to;
            Seconds = seconds;
        }
    }
}
