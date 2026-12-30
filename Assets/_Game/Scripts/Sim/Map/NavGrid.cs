using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Walkability and distance-to-obstacle for every map cell.</summary>
    public sealed class NavGrid
    {
        const float Diagonal = 1.41421356f;

        readonly MapDefinition _map;
        readonly bool[] _occupied;
        float[] _clearance;

        public int Width => _map.Width;
        public int Height => _map.Height;

        public NavGrid(MapDefinition map)
        {
            _map = map;
            _occupied = new bool[map.Width * map.Height];
            _clearance = BuildClearance();
        }

        public bool IsWalkableCell(int x, int y) => !_map.IsBlocked(x, y) && !_occupied[y * Width + x];

        /// <summary>Blocks or frees a square of cells under a building.</summary>
        public void SetOccupied(int x0, int y0, int size, bool occupied)
        {
            for (var y = y0; y < y0 + size; y++)
            for (var x = x0; x < x0 + size; x++)
                _occupied[y * Width + x] = occupied;
            _clearance = BuildClearance();
        }

        public void CellOf(Vector2 position, out int x, out int y)
        {
            x = (int)Math.Floor(position.X + Width * 0.5f);
            y = (int)Math.Floor(position.Y + Height * 0.5f);
        }

        public Vector2 CellCentre(int x, int y) => new Vector2(x + 0.5f - Width * 0.5f, y + 0.5f - Height * 0.5f);

        public bool IsWalkable(Vector2 position)
        {
            CellOf(position, out var x, out var y);
            return IsWalkableCell(x, y);
        }

        /// <summary>Metres from the cell to the nearest obstacle or map edge; 0 if blocked.</summary>
        public float Clearance(Vector2 position)
        {
            CellOf(position, out var x, out var y);
            return IsWalkableCell(x, y) ? _clearance[y * Width + x] : 0f;
        }

        public Vector2 NearestWalkable(Vector2 position)
        {
            if (IsWalkable(position)) return position;
            var clamped = new Vector2(
                Math.Clamp(position.X, -Width * 0.5f, Width * 0.5f),
                Math.Clamp(position.Y, -Height * 0.5f, Height * 0.5f));
            CellOf(clamped, out var cx, out var cy);

            var best = clamped;
            var bestDistance = float.MaxValue;
            for (var radius = 0; radius <= Math.Max(Width, Height); radius++)
            {
                // Cells in later rings are at least radius - 1 away, so no closer one remains.
                if (radius - 1 > bestDistance) break;
                for (var y = cy - radius; y <= cy + radius; y++)
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != radius || !IsWalkableCell(x, y)) continue;
                    var centre = CellCentre(x, y);
                    // Closest point just inside the cell.
                    var point = new Vector2(
                        Math.Clamp(clamped.X, centre.X - 0.45f, centre.X + 0.45f),
                        Math.Clamp(clamped.Y, centre.Y - 0.45f, centre.Y + 0.45f));
                    var distance = Vector2.Distance(point, clamped);
                    if (distance >= bestDistance) continue;
                    best = point;
                    bestDistance = distance;
                }
            }
            return best;
        }

        /// <summary>True if the straight segment stays on walkable cells with at least the given clearance.</summary>
        public bool LineOfSight(Vector2 from, Vector2 to, float minClearance = 0f)
        {
            var steps = (int)(Vector2.Distance(from, to) / 0.2f) + 1;
            for (var i = 0; i <= steps; i++)
            {
                var point = Vector2.Lerp(from, to, i / (float)steps);
                if (!IsWalkable(point)) return false;
                if (minClearance > 0f && Clearance(point) < minClearance) return false;
            }
            return true;
        }

        float[] BuildClearance()
        {
            int width = Width, height = Height;
            var distance = new float[width * height];
            // Two-pass chamfer distance; cells outside the map count as blocked.
            float At(int x, int y) => !IsWalkableCell(x, y) ? 0f : distance[y * width + x];
            for (var i = 0; i < distance.Length; i++) distance[i] = float.MaxValue;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                distance[y * width + x] = !IsWalkableCell(x, y) ? 0f : Math.Min(distance[y * width + x],
                    Math.Min(Math.Min(At(x - 1, y), At(x, y - 1)) + 1f,
                        Math.Min(At(x - 1, y - 1), At(x + 1, y - 1)) + Diagonal));
            for (var y = height - 1; y >= 0; y--)
            for (var x = width - 1; x >= 0; x--)
                distance[y * width + x] = !IsWalkableCell(x, y) ? 0f : Math.Min(distance[y * width + x],
                    Math.Min(Math.Min(At(x + 1, y), At(x, y + 1)) + 1f,
                        Math.Min(At(x + 1, y + 1), At(x - 1, y + 1)) + Diagonal));
            for (var i = 0; i < distance.Length; i++) distance[i] = Math.Max(0f, distance[i] - 0.5f);
            return distance;
        }
    }
}
