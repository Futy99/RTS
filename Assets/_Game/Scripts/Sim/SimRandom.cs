namespace RTS.Sim
{
    /// <summary>Seeded xorshift generator. The only source of randomness in the simulation.</summary>
    public sealed class SimRandom
    {
        public uint State { get; private set; }

        // Seeds are scrambled first: xorshift's early draws from small seeds are all close to zero.
        public SimRandom(uint seed)
        {
            var mixed = seed + 0x9E3779B9u;
            mixed = (mixed ^ (mixed >> 16)) * 0x85EBCA6Bu;
            mixed = (mixed ^ (mixed >> 13)) * 0xC2B2AE35u;
            mixed ^= mixed >> 16;
            State = mixed == 0 ? 0x9E3779B9u : mixed;
        }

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
