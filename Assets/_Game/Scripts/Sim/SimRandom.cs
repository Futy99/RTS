namespace RTS.Sim
{
    /// <summary>Seeded xorshift generator. The only source of randomness in the simulation.</summary>
    public sealed class SimRandom
    {
        public uint State { get; private set; }

        public SimRandom(uint seed) => State = seed == 0 ? 0x9E3779B9u : seed;

        public float Range(float min, float max)
        {
            var s = State;
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            State = s;
            return min + (max - min) * (s / (float)uint.MaxValue);
        }
    }
}
