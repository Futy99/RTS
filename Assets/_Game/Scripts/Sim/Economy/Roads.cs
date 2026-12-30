using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>The way from the map edge to a building. Wagons drive it.</summary>
    internal sealed class Road
    {
        /// <summary>From the edge to the building.</summary>
        public readonly Vector2[] Points;
        public readonly float Length;
        /// <summary>Grid cells in the same order, for later roads to join.</summary>
        public readonly List<int> Cells;

        public Road(Vector2[] points, List<int> cells)
        {
            Points = points;
            Cells = cells;
            for (var i = 1; i < points.Length; i++) Length += Vector2.Distance(points[i - 1], points[i]);
        }

        /// <summary>The point that far from the edge, and the way towards the building there.</summary>
        public Vector2 At(float distance, out Vector2 direction)
        {
            direction = Vector2.UnitY;
            for (var i = 1; i < Points.Length; i++)
            {
                var segment = Points[i] - Points[i - 1];
                var length = segment.Length();
                direction = segment / length;
                if (distance <= length) return Points[i - 1] + direction * Math.Max(0f, distance);
                distance -= length;
            }
            return Points[Points.Length - 1];
        }
    }

    /// <summary>
    /// Lays roads: a main building's to the nearest map edge, an outpost's to its owner's main road. Roads stay
    /// for good, go around whatever is in the way and can't be built on.
    /// </summary>
    internal sealed class Roads
    {
        const float Diagonal = 1.41421356f;
        const float WallMetres = 1.5f;
        const float SiteMetres = 3f;
        const float SitePenalty = 100f;
        const float Sample = 0.2f;

        readonly NavGrid _grid;
        readonly IReadOnlyList<Vector2> _sites;
        readonly bool[] _road;

        public Roads(NavGrid grid, IReadOnlyList<Vector2> sites)
        {
            _grid = grid;
            _sites = sites;
            _road = new bool[grid.Width * grid.Height];
        }

        /// <summary>True if any cell of the square has a road on it.</summary>
        public bool Covers(int x0, int y0, int size)
        {
            for (var y = Math.Max(0, y0); y < Math.Min(_grid.Height, y0 + size); y++)
            for (var x = Math.Max(0, x0); x < Math.Min(_grid.Width, x0 + size); x++)
                if (_road[y * _grid.Width + x]) return true;
            return false;
        }

        /// <summary>Gives a newly finished main building or outpost its road, if there is a way.</summary>
        public void Connect(SimState state, BuildingData building)
        {
            if (building.Type == BuildingType.Main)
            {
                // Found from the building outwards, so the list already starts at the edge.
                var cells = Search(building, OnEdge);
                if (cells != null) building.Road = Lay(Straighten(cells));
                return;
            }
            if (building.Type != BuildingType.Outpost) return;

            var main = MainRoad(state, building.Owner);
            if (main == null) return;
            var trunk = new HashSet<int>(main.Cells);
            var spur = Search(building, trunk.Contains);
            if (spur == null) return;
            building.Road = Branch(main, spur[0], Lay(Straighten(spur)));
        }

        static Road MainRoad(SimState state, PlayerId owner)
        {
            foreach (var building in state.Buildings)
                if (building.Type == BuildingType.Main && building.Health > 0f && building.Owner.Equals(owner) &&
                    building.Road != null)
                    return building.Road;
            return null;
        }

        bool OnEdge(int cell)
        {
            var x = cell % _grid.Width;
            var y = cell / _grid.Width;
            return x == 0 || y == 0 || x == _grid.Width - 1 || y == _grid.Height - 1;
        }

        // The trunk as far as the join, then the spur.
        Road Branch(Road trunk, int join, Road spur)
        {
            var at = Centre(join);
            var segment = 1;
            var nearest = float.MaxValue;
            for (var i = 1; i < trunk.Points.Length; i++)
            {
                var from = trunk.Points[i - 1];
                var along = trunk.Points[i] - from;
                var t = Math.Clamp(Vector2.Dot(at - from, along) / along.LengthSquared(), 0f, 1f);
                var distance = Vector2.DistanceSquared(at, from + along * t);
                if (distance >= nearest) continue;
                segment = i;
                nearest = distance;
            }

            var points = new List<Vector2>();
            for (var i = 0; i < segment; i++) points.Add(trunk.Points[i]);
            foreach (var point in spur.Points)
                if (Vector2.DistanceSquared(point, points[points.Count - 1]) > 0.01f)
                    points.Add(point);
            var cells = trunk.Cells.GetRange(0, trunk.Cells.IndexOf(join));
            cells.AddRange(spur.Cells);
            return new Road(points.ToArray(), cells);
        }

        // Grid paths zig-zag, so cut each run short wherever a straight line is as good.
        List<Vector2> Straighten(List<int> cells)
        {
            var points = new List<Vector2> { Centre(cells[0]) };
            var i = 0;
            while (i < cells.Count - 1)
            {
                var furthest = i + 1;
                // Never closer to walls than the path it replaces.
                var room = Math.Min(WallMetres, _grid.Clearance(Centre(cells[i])));
                for (var j = i + 1; j < cells.Count; j++)
                {
                    room = Math.Min(room, _grid.Clearance(Centre(cells[j])));
                    if (Clear(Centre(cells[i]), Centre(cells[j]), room)) furthest = j;
                }
                i = furthest;
                points.Add(Centre(cells[i]));
            }
            return points;
        }

        bool Clear(Vector2 from, Vector2 to, float room)
        {
            var steps = (int)(Vector2.Distance(from, to) / Sample) + 1;
            for (var i = 0; i <= steps; i++)
            {
                var point = Vector2.Lerp(from, to, i / (float)steps);
                if (!_grid.IsWalkable(point) || _grid.Clearance(point) < room || NearSite(point)) return false;
            }
            return true;
        }

        Vector2 Centre(int cell) => _grid.CellCentre(cell % _grid.Width, cell / _grid.Width);

        // Marks the cells under the line through the points.
        Road Lay(List<Vector2> points)
        {
            var cells = new List<int>();
            for (var p = 1; p < points.Count; p++)
            {
                var steps = (int)(Vector2.Distance(points[p - 1], points[p]) / Sample) + 1;
                for (var i = 0; i <= steps; i++)
                {
                    _grid.CellOf(Vector2.Lerp(points[p - 1], points[p], i / (float)steps), out var x, out var y);
                    var cell = y * _grid.Width + x;
                    if (cells.Count > 0 && cells[cells.Count - 1] == cell) continue;
                    cells.Add(cell);
                    _road[cell] = true;
                }
            }
            return new Road(points.ToArray(), cells);
        }

        // Dijkstra from the cells around the building to the first goal cell. The result runs from goal to building.
        List<int> Search(BuildingData building, Func<int, bool> goal)
        {
            var width = _grid.Width;
            var cost = new float[width * _grid.Height];
            var parent = new int[cost.Length];
            for (var i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            // Ties break on the cell index, so equal inputs give equal roads.
            var open = new SortedSet<(float cost, int cell)>();

            void Reach(int cell, float total, int from)
            {
                if (total >= cost[cell]) return;
                open.Remove((cost[cell], cell));
                cost[cell] = total;
                parent[cell] = from;
                open.Add((total, cell));
            }

            for (var y = building.CellY - 1; y <= building.CellY + building.Size; y++)
            for (var x = building.CellX - 1; x <= building.CellX + building.Size; x++)
                // The slight preference for the middle of a side keeps roads off the corners.
                if (x >= 0 && y >= 0 && x < width && y < _grid.Height && _grid.IsWalkableCell(x, y))
                    Reach(y * width + x, Vector2.Distance(_grid.CellCentre(x, y), building.Centre) * 0.01f, -1);

            while (open.Count > 0)
            {
                var (total, cell) = open.Min;
                open.Remove(open.Min);
                if (goal(cell))
                {
                    var path = new List<int>();
                    for (var step = cell; step >= 0; step = parent[step]) path.Add(step);
                    return path;
                }

                int cx = cell % width, cy = cell / width;
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= width || y >= _grid.Height || !_grid.IsWalkableCell(x, y)) continue;
                    var diagonal = dx != 0 && dy != 0;
                    if (diagonal && (!_grid.IsWalkableCell(x, cy) || !_grid.IsWalkableCell(cx, y))) continue;
                    var step = diagonal ? Diagonal : 1f;
                    var centre = _grid.CellCentre(x, y);
                    if (_grid.Clearance(centre) < WallMetres) step *= 2f;
                    if (NearSite(centre)) step += SitePenalty;
                    Reach(y * width + x, total + step, cell);
                }
            }
            return null;
        }

        bool NearSite(Vector2 point)
        {
            foreach (var site in _sites)
                if (Math.Abs(site.X - point.X) < SiteMetres && Math.Abs(site.Y - point.Y) < SiteMetres) return true;
            return false;
        }
    }
}
