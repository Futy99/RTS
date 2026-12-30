using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>A* over the navigation grid, one path per squad, then straightened.</summary>
    public sealed class Pathfinder
    {
        const float Diagonal = 1.41421356f;

        readonly NavGrid _grid;
        readonly float[] _cost;
        readonly int[] _parent;
        readonly int[] _seen;
        readonly int[] _closed;
        readonly List<(float priority, int cell)> _open = new List<(float, int)>();
        readonly List<Vector2> _raw = new List<Vector2>();
        int _search;

        public Pathfinder(NavGrid grid)
        {
            _grid = grid;
            var cells = grid.Width * grid.Height;
            _cost = new float[cells];
            _parent = new int[cells];
            _seen = new int[cells];
            _closed = new int[cells];
        }

        /// <summary>
        /// Fills <paramref name="path"/> with waypoints after <paramref name="from"/>. Returns false when the target
        /// can't be reached; the path then ends at the closest point that can.
        /// </summary>
        public bool Find(Vector2 from, Vector2 to, float preferredClearance, List<Vector2> path)
        {
            path.Clear();
            _search++;
            _open.Clear();

            var width = _grid.Width;
            _grid.CellOf(_grid.NearestWalkable(from), out var sx, out var sy);
            var target = _grid.NearestWalkable(to);
            _grid.CellOf(target, out var tx, out var ty);
            var start = sy * width + sx;
            var goal = ty * width + tx;

            _seen[start] = _search;
            _cost[start] = 0f;
            _parent[start] = -1;
            Push(Heuristic(sx, sy, tx, ty), start);
            var closest = start;
            var closestDistance = Heuristic(sx, sy, tx, ty);

            while (_open.Count > 0)
            {
                var cell = Pop();
                if (_closed[cell] == _search) continue;
                _closed[cell] = _search;
                var x = cell % width;
                var y = cell / width;

                var remaining = Heuristic(x, y, tx, ty);
                if (remaining < closestDistance)
                {
                    closest = cell;
                    closestDistance = remaining;
                }
                if (cell == goal) break;

                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!_grid.IsWalkableCell(nx, ny)) continue;
                    var diagonal = dx != 0 && dy != 0;
                    if (diagonal && (!_grid.IsWalkableCell(nx, y) || !_grid.IsWalkableCell(x, ny))) continue;

                    var next = ny * width + nx;
                    if (_closed[next] == _search) continue;
                    var step = diagonal ? Diagonal : 1f;
                    var clearance = _grid.Clearance(_grid.CellCentre(nx, ny));
                    if (clearance < preferredClearance)
                        step *= 1f + 2f * (preferredClearance - clearance) / preferredClearance;
                    var cost = _cost[cell] + step;
                    if (_seen[next] == _search && cost >= _cost[next]) continue;
                    _seen[next] = _search;
                    _cost[next] = cost;
                    _parent[next] = cell;
                    Push(cost + Heuristic(nx, ny, tx, ty), next);
                }
            }

            var reached = _closed[goal] == _search;
            var end = reached ? goal : closest;
            _raw.Clear();
            for (var cell = end; cell >= 0; cell = _parent[cell])
                _raw.Add(_grid.CellCentre(cell % width, cell / width));
            _raw.Reverse();
            if (reached) _raw[_raw.Count - 1] = target;

            Smooth(from, preferredClearance, path);
            return reached && _grid.IsWalkable(to);
        }

        // Skip waypoints that can be reached directly without getting closer to walls than the raw path does.
        void Smooth(Vector2 from, float preferredClearance, List<Vector2> path)
        {
            var anchor = from;
            var i = 0;
            while (i < _raw.Count)
            {
                var furthest = i;
                var lowest = Math.Min(preferredClearance, _grid.Clearance(anchor));
                for (var j = i; j < _raw.Count; j++)
                {
                    lowest = Math.Min(lowest, _grid.Clearance(_raw[j]));
                    if (_grid.LineOfSight(anchor, _raw[j], lowest)) furthest = j;
                }
                anchor = _raw[furthest];
                path.Add(anchor);
                i = furthest + 1;
            }
        }

        static float Heuristic(int x, int y, int tx, int ty)
        {
            int dx = Math.Abs(x - tx), dy = Math.Abs(y - ty);
            return Math.Max(dx, dy) + (Diagonal - 1f) * Math.Min(dx, dy);
        }

        // Binary heap ordered by priority, then cell index, so equal inputs give equal paths.
        static bool Less((float priority, int cell) a, (float priority, int cell) b) =>
            a.priority < b.priority || (a.priority == b.priority && a.cell < b.cell);

        void Push(float priority, int cell)
        {
            _open.Add((priority, cell));
            var i = _open.Count - 1;
            while (i > 0)
            {
                var up = (i - 1) / 2;
                if (!Less(_open[i], _open[up])) break;
                (_open[i], _open[up]) = (_open[up], _open[i]);
                i = up;
            }
        }

        int Pop()
        {
            var top = _open[0].cell;
            _open[0] = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            var i = 0;
            while (true)
            {
                var child = i * 2 + 1;
                if (child >= _open.Count) return top;
                if (child + 1 < _open.Count && Less(_open[child + 1], _open[child])) child++;
                if (!Less(_open[child], _open[i])) return top;
                (_open[i], _open[child]) = (_open[child], _open[i]);
                i = child;
            }
        }
    }
}
