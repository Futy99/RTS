using System.Numerics;

namespace RTS.Sim
{
    /// <summary>A circle on the map that can be captured.</summary>
    public readonly struct ZoneDefinition
    {
        public readonly Vector2 Centre;
        public readonly float Radius;

        public ZoneDefinition(Vector2 centre, float radius)
        {
            Centre = centre;
            Radius = radius;
        }
    }
}
