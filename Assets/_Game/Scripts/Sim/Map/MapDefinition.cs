using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>A map as plain data: 1 m cells, world origin at the centre, row 0 in the south.</summary>
    public sealed class MapDefinition
    {
        readonly bool[] _blocked;

        public int Width { get; }
        public int Height { get; }
        /// <summary>Where resource depots can stand.</summary>
        public IReadOnlyList<Vector2> Sites { get; }
        /// <summary>Circles that can be captured.</summary>
        public IReadOnlyList<ZoneDefinition> Zones { get; }

        public MapDefinition(int width, int height, bool[] blocked, Vector2[] sites = null,
            ZoneDefinition[] zones = null)
        {
            if (width < 1 || height < 1 || blocked.Length != width * height)
                throw new ArgumentException("Blocked cells don't match the map size.");
            Width = width;
            Height = height;
            _blocked = (bool[])blocked.Clone();
            Sites = sites == null ? Array.Empty<Vector2>() : (Vector2[])sites.Clone();
            Zones = zones == null ? Array.Empty<ZoneDefinition>() : (ZoneDefinition[])zones.Clone();
        }

        public bool IsBlocked(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height || _blocked[y * Width + x];

        public static MapDefinition Open(int width, int height) =>
            new MapDefinition(width, height, new bool[width * height]);

        /// <summary>'#' is blocked, anything else open. The first row is the northern one.</summary>
        public static MapDefinition FromRows(params string[] rows)
        {
            var width = rows[0].Length;
            var blocked = new bool[width * rows.Length];
            for (var row = 0; row < rows.Length; row++)
            for (var x = 0; x < width; x++)
                blocked[(rows.Length - 1 - row) * width + x] = rows[row][x] == '#';
            return new MapDefinition(width, rows.Length, blocked);
        }
    }
}
