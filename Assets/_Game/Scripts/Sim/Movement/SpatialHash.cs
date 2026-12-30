using System;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Buckets soldiers into 2 m cells so neighbour checks don't compare everyone with everyone.</summary>
    internal sealed class SpatialHash
    {
        public const float CellSize = 2f;

        readonly int _width;
        readonly int _height;
        readonly int[] _head;
        int[] _next = new int[256];

        public SpatialHash(int mapWidth, int mapHeight)
        {
            _width = (int)(mapWidth / CellSize) + 1;
            _height = (int)(mapHeight / CellSize) + 1;
            _head = new int[_width * _height];
        }

        public void Rebuild(Vector2[] positions, float[] health, int count)
        {
            if (count > _next.Length) _next = new int[count * 2];
            Array.Fill(_head, -1);
            for (var i = count - 1; i >= 0; i--)
            {
                if (health[i] <= 0f) continue;
                CellOf(positions[i], out var x, out var y);
                _next[i] = _head[y * _width + x];
                _head[y * _width + x] = i;
            }
        }

        public void CellOf(Vector2 position, out int x, out int y)
        {
            x = Math.Clamp((int)(position.X / CellSize + _width * 0.5f), 0, _width - 1);
            y = Math.Clamp((int)(position.Y / CellSize + _height * 0.5f), 0, _height - 1);
        }

        /// <summary>First soldier in a cell, or -1. Cells outside the grid are empty.</summary>
        public int First(int x, int y) => x < 0 || y < 0 || x >= _width || y >= _height ? -1 : _head[y * _width + x];

        public int Next(int soldier) => _next[soldier];
    }
}
