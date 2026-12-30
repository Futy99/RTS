using System.Collections.Generic;
using System.Numerics;
using RTS.Sim;

namespace RTS.Client
{
    public readonly struct PlannedMove
    {
        public readonly SquadId Squad;
        public readonly Vector2 Destination;
        public readonly Vector2? Facing;

        public PlannedMove(SquadId squad, Vector2 destination, Vector2? facing)
        {
            Squad = squad;
            Destination = destination;
            Facing = facing;
        }
    }

    public readonly struct PreviewArrow
    {
        public readonly Vector2 Position;
        public readonly Vector2 Direction;

        public PreviewArrow(Vector2 position, Vector2 direction)
        {
            Position = position;
            Direction = direction;
        }
    }

    /// <summary>Turns a right click or drag into one move per squad, and shows where those moves will end.</summary>
    public sealed class OrderPlanner
    {
        const float ArrowGap = 1.5f;

        readonly NavGrid _grid;
        readonly Pathfinder _pathfinder;
        readonly List<SquadId> _sorted = new List<SquadId>();
        readonly List<float> _widths = new List<float>();
        readonly List<Vector2> _destinations = new List<Vector2>();
        readonly List<Vector2> _path = new List<Vector2>();

        public OrderPlanner(NavGrid grid)
        {
            _grid = grid;
            _pathfinder = new Pathfinder(grid);
        }

        /// <param name="toward">Where the pointer was dragged to, to set the facing; null for a plain click.</param>
        public void Plan(IWorldView world, IReadOnlyList<SquadId> squads, Vector2 target, Vector2? toward,
            List<PlannedMove> moves)
        {
            moves.Clear();
            var count = 0;
            _sorted.Clear();
            for (var i = 0; i < squads.Count; i++)
                if (world.Squad(squads[i].Value).Alive > 0)
                    _sorted.Add(squads[i]);
            count = _sorted.Count;
            if (count == 0) return;

            Vector2? ordered = null;
            if (toward.HasValue && Vector2.DistanceSquared(target, toward.Value) > 0.25f)
                ordered = Vector2.Normalize(toward.Value - target);

            var centre = Vector2.Zero;
            foreach (var id in _sorted) centre += world.Squad(id.Value).Position;
            centre /= count;

            var travel = target - centre;
            var facing = ordered ?? (travel.LengthSquared() > 0.25f
                ? Vector2.Normalize(travel)
                : world.Squad(_sorted[0].Value).Facing);

            // Keep the squads' current left-to-right order so their paths don't cross.
            var right = new Vector2(facing.Y, -facing.X);
            _sorted.Sort((a, b) => Vector2.Dot(world.Squad(a.Value).Position, right)
                .CompareTo(Vector2.Dot(world.Squad(b.Value).Position, right)));

            _widths.Clear();
            foreach (var id in _sorted)
            {
                var squad = world.Squad(id.Value);
                _widths.Add(Formation.Width(squad.Formation, squad.Alive, MovementSettings.Spacing));
            }
            OrderLayout.Destinations(target, facing, _widths, _destinations);

            for (var i = 0; i < count; i++)
                moves.Add(new PlannedMove(_sorted[i], _destinations[i], count > 1 ? facing : ordered));
        }

        /// <summary>A ghost per soldier, in the moves' order, and a facing arrow per squad.</summary>
        public void Preview(IWorldView world, IReadOnlyList<PlannedMove> moves, List<Vector2> ghosts,
            List<PreviewArrow> arrows)
        {
            ghosts.Clear();
            arrows.Clear();
            foreach (var move in moves)
            {
                var squad = world.Squad(move.Squad.Value);
                Vector2 position, facing;
                if (move.Facing.HasValue)
                {
                    // No path search needed, which keeps dragging many squads cheap. Differs from the
                    // simulation only if the target is walkable but cut off from the squad.
                    position = _grid.NearestWalkable(move.Destination);
                    facing = move.Facing.Value;
                }
                else
                {
                    SquadRoute.Find(_pathfinder, squad.Position, move.Destination, squad.Formation,
                        squad.Alive, _path);
                    position = _path.Count > 0 ? _path[_path.Count - 1] : squad.Position;
                    facing = SquadRoute.FacingAfter(squad.Position, _path, squad.Facing);
                }

                SquadRoute.Layout(_grid, position, facing, squad.Formation, squad.Alive, true, out var columns,
                    out var centre);
                var front = 0f;
                for (var i = 0; i < squad.Alive; i++)
                {
                    var slot = SquadRoute.Slot(centre, facing, squad.Formation, i, squad.Alive, columns);
                    var ghost = _grid.NearestWalkable(slot);
                    ghosts.Add(ghost);
                    front = System.Math.Max(front, Vector2.Dot(ghost - position, facing));
                }
                arrows.Add(new PreviewArrow(position + facing * (front + ArrowGap), facing));
            }
        }
    }
}
