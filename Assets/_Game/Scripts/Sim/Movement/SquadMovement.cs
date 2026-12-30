using System;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Moves squad anchors along their paths and lays out their soldiers' slots.</summary>
    internal sealed class SquadMovement
    {
        const float LagDistance = 4f;

        readonly SimState _state;
        readonly NavGrid _grid;
        readonly SpatialHash _hash;

        public SquadMovement(SimState state, NavGrid grid, SpatialHash hash)
        {
            _state = state;
            _grid = grid;
            _hash = hash;
        }

        public void Step(float seconds)
        {
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var squad = _state.Squads[s];
                if (squad.Moving) Advance(squad, s, seconds);
                LayOutSlots(squad);
            }
        }

        void Advance(SquadData squad, int index, float seconds)
        {
            var waypoint = squad.Path[squad.PathIndex];
            var offset = waypoint - squad.Position;
            if (offset.LengthSquared() > 0.01f) squad.Facing = Vector2.Normalize(offset);

            if (BlockedByEnemy(squad)) return;

            var speed = MovementSettings.SquadSpeed;
            if (OverlapsFriendly(squad, index)) speed *= MovementSettings.FriendlyOverlapSlowdown;
            if (IsLagging(squad)) speed *= 0.3f;

            var budget = speed * seconds;
            while (budget > 0f && squad.Moving)
            {
                waypoint = squad.Path[squad.PathIndex];
                var distance = Vector2.Distance(squad.Position, waypoint);
                if (distance <= budget)
                {
                    squad.Position = waypoint;
                    budget -= distance;
                    squad.PathIndex++;
                }
                else
                {
                    squad.Position += (waypoint - squad.Position) * (budget / distance);
                    budget = 0f;
                }
            }

            if (squad.TrailCount == 0 || Vector2.Distance(
                    squad.Trail[(squad.TrailCount - 1) % SquadData.TrailLength], squad.Position) >= 1f)
                squad.Trail[squad.TrailCount++ % SquadData.TrailLength] = squad.Position;

            if (!squad.Moving && squad.HasArrivalFacing) squad.Facing = squad.ArrivalFacing;
        }

        void LayOutSlots(SquadData squad)
        {
            var spacing = Formation.Spacing(squad.Formation, MovementSettings.Spacing);

            // Fit the narrowest spot here or just ahead, so the squad forms a column before a gap.
            var clearance = _grid.Clearance(squad.Position);
            if (squad.Moving)
            {
                var ahead = squad.Path[squad.PathIndex] - squad.Position;
                var length = ahead.Length();
                if (length > 0.001f) ahead /= length;
                for (var d = 1f; d <= Math.Min(4f, length); d += 1f)
                    clearance = Math.Min(clearance, _grid.Clearance(squad.Position + ahead * d));
            }
            squad.MaxColumns = Math.Max(1, (int)(2f * clearance / spacing) + 1);

            var right = new Vector2(squad.Facing.Y, -squad.Facing.X);
            for (var i = 0; i < squad.SoldierCount; i++)
            {
                var local = Formation.Slot(squad.Formation, i, squad.SoldierCount, squad.MaxColumns,
                    MovementSettings.Spacing);
                _state.Slots[squad.FirstSoldier + i] = squad.Position + right * local.X + squad.Facing * local.Y;
            }
        }

        bool IsLagging(SquadData squad)
        {
            var behind = 0;
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                if (Vector2.DistanceSquared(_state.Positions[i], _state.Slots[i]) > LagDistance * LagDistance)
                    behind++;
            return behind * 4 > squad.SoldierCount;
        }

        bool OverlapsFriendly(SquadData squad, int index)
        {
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var other = _state.Squads[s];
                if (s == index || !other.Owner.Equals(squad.Owner)) continue;
                var reach = Radius(squad) + Radius(other);
                if (Vector2.DistanceSquared(squad.Position, other.Position) < reach * reach) return true;
            }
            return false;
        }

        static float Radius(SquadData squad) =>
            (float)Math.Sqrt(squad.SoldierCount) * Formation.Spacing(squad.Formation, MovementSettings.Spacing) * 0.5f;

        // An enemy soldier touching one of ours, in the direction of travel.
        bool BlockedByEnemy(SquadData squad)
        {
            var reach = MovementSettings.EnemyContactDistance + 0.3f;
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
            {
                var position = _state.Positions[i];
                _hash.CellOf(position, out var cx, out var cy);
                for (var y = cy - 1; y <= cy + 1; y++)
                for (var x = cx - 1; x <= cx + 1; x++)
                for (var j = _hash.First(x, y); j >= 0; j = _hash.Next(j))
                {
                    if (_state.Squads[_state.SquadOf[j]].Owner.Equals(squad.Owner)) continue;
                    var offset = _state.Positions[j] - position;
                    var distance = offset.Length();
                    if (distance < reach && Vector2.Dot(offset, squad.Facing) > 0.5f * distance) return true;
                }
            }
            return false;
        }
    }
}
