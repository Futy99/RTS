using System;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>
    /// Steers soldiers to their slots. They push apart within a squad, can't pass enemies, ignore friendly
    /// squads and never enter blocked cells.
    /// </summary>
    internal sealed class SoldierMovement
    {
        readonly SimState _state;
        readonly NavGrid _grid;
        readonly SpatialHash _hash;
        readonly CombatRules _rules;
        Vector2[] _next = new Vector2[256];

        public SoldierMovement(SimState state, CombatRules rules, NavGrid grid, SpatialHash hash)
        {
            _state = state;
            _grid = grid;
            _hash = hash;
            _rules = rules;
        }

        public void Step(float seconds)
        {
            if (_next.Length < _state.SoldierCount) _next = new Vector2[_state.Positions.Length];
            // New positions go to a second buffer so the result doesn't depend on soldier order.
            for (var i = 0; i < _state.SoldierCount; i++)
                _next[i] = _state.Health[i] > 0f ? Move(i, seconds) : _state.Positions[i];
            Array.Copy(_next, _state.Positions, _state.SoldierCount);
        }

        Vector2 Move(int i, float seconds)
        {
            var squadIndex = _state.SquadOf[i];
            var squad = _state.Squads[squadIndex];
            var position = _state.Positions[i];

            var maxStep = _rules[squad.Type].SoldierSpeed * seconds;
            var offset = Target(squad, position, Goal(i, squad)) - position;
            var distance = offset.Length();
            var step = distance <= maxStep ? offset : offset * (maxStep / distance);

            var push = Vector2.Zero;
            _hash.CellOf(position, out var cx, out var cy);
            for (var y = cy - 1; y <= cy + 1; y++)
            for (var x = cx - 1; x <= cx + 1; x++)
            for (var j = _hash.First(x, y); j >= 0; j = _hash.Next(j))
            {
                if (j == i || _state.Health[j] <= 0f) continue;
                var sameSquad = _state.SquadOf[j] == squadIndex;
                if (!sameSquad && _state.Squads[_state.SquadOf[j]].Owner.Equals(squad.Owner)) continue;

                var away = position - _state.Positions[j];
                var gap = away.Length();
                if (gap >= MovementSettings.EnemyContactDistance) continue;
                var direction = gap > 0.001f ? away / gap : new Vector2(i < j ? -1f : 1f, 0f);
                push += direction * (MovementSettings.EnemyContactDistance - gap) * 0.5f;
            }
            var limit = maxStep * 0.5f;
            if (push.LengthSquared() > limit * limit) push = Vector2.Normalize(push) * limit;

            var next = position + step + push;
            if (TouchesEnemy(squad, position, next)) next = position + push;
            return Slide(position, next);
        }

        // The slot, or a spot in reach of the melee target if that isn't too far from the slot.
        Vector2 Goal(int i, SquadData squad)
        {
            var slot = _state.Slots[i];
            var target = _state.Target[i];
            if (target < 0) return squad.Order == SquadOrder.Raze ? Wall(i, squad, slot) : slot;

            var unit = _rules[squad.Type];
            var enemy = _state.Positions[target];
            var leash = squad.Stance == Stance.Hold && squad.Order == SquadOrder.None
                ? _rules.HoldSoldierLeash
                : _rules.SoldierLeash;
            if (Vector2.Distance(enemy, slot) > leash + unit.Reach) return slot;

            var away = _state.Positions[i] - enemy;
            var distance = away.Length();
            var stand = unit.Reach * 0.85f;
            return distance > stand ? enemy + away * (stand / distance) : _state.Positions[i];
        }

        // Once the squad has arrived, melee soldiers leave their slots and crowd the walls.
        Vector2 Wall(int i, SquadData squad, Vector2 slot)
        {
            var unit = _rules[squad.Type];
            if (unit.Range > 0f || squad.Moving) return slot;
            var position = _state.Positions[i];
            var wall = _state.Buildings[squad.TargetBuilding].Closest(position);
            var away = position - wall;
            var distance = away.Length();
            if (distance > _rules.SoldierLeash + unit.Reach) return slot;
            var stand = unit.Reach * 0.7f;
            return distance > stand ? wall + away * (stand / distance) : position;
        }

        // Where to head: the slot, or the newest point of the squad's trail still in sight.
        Vector2 Target(SquadData squad, Vector2 position, Vector2 slot)
        {
            if (_grid.LineOfSight(position, slot)) return slot;
            if (_grid.LineOfSight(position, squad.Position)) return squad.Position;
            var oldest = Math.Max(0, squad.TrailCount - SquadData.TrailLength);
            for (var t = squad.TrailCount - 1; t >= oldest; t--)
            {
                var point = squad.Trail[t % SquadData.TrailLength];
                if (_grid.LineOfSight(position, point)) return point;
            }
            return squad.Position;
        }

        bool TouchesEnemy(SquadData squad, Vector2 from, Vector2 to)
        {
            const float contact = MovementSettings.EnemyContactDistance;
            _hash.CellOf(to, out var cx, out var cy);
            for (var y = cy - 1; y <= cy + 1; y++)
            for (var x = cx - 1; x <= cx + 1; x++)
            for (var j = _hash.First(x, y); j >= 0; j = _hash.Next(j))
            {
                if (_state.Squads[_state.SquadOf[j]].Owner.Equals(squad.Owner)) continue;
                if (_state.Health[j] <= 0f) continue;
                var enemy = _state.Positions[j];
                var after = Vector2.DistanceSquared(to, enemy);
                if (after < contact * contact && after < Vector2.DistanceSquared(from, enemy)) return true;
            }
            return false;
        }

        Vector2 Slide(Vector2 from, Vector2 to)
        {
            if (_grid.IsWalkable(to)) return to;
            var alongX = new Vector2(to.X, from.Y);
            if (_grid.IsWalkable(alongX)) return alongX;
            var alongY = new Vector2(from.X, to.Y);
            return _grid.IsWalkable(alongY) ? alongY : from;
        }
    }
}
