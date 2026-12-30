using System.Collections.Generic;
using System.Numerics;

namespace RTS.Client
{
    /// <summary>Places several squads side by side, across the facing, centred on the target.</summary>
    public static class OrderLayout
    {
        const float Gap = 2f;

        public static void Destinations(Vector2 target, Vector2 facing, IReadOnlyList<float> widths,
            List<Vector2> result)
        {
            result.Clear();
            var right = new Vector2(facing.Y, -facing.X);
            var total = Gap * (widths.Count - 1);
            for (var i = 0; i < widths.Count; i++) total += widths[i];

            var offset = -total * 0.5f;
            for (var i = 0; i < widths.Count; i++)
            {
                result.Add(target + right * (offset + widths[i] * 0.5f));
                offset += widths[i] + Gap;
            }
        }
    }
}
