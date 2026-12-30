using System;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Moves squad anchors along their paths and lays out their soldiers' slots.</summary>
    internal sealed class SquadMovement
    {
        const float LagDistance = 4f;

        readonly SimState _state;
        readonly CombatRules _rules;
        readonly NavGrid _grid;
        readonly SpatialHash _hash;
        readonly Engagement _engagement;

        public SquadMovement(SimState state, CombatRules rules, NavGrid grid, SpatialHash hash, Engagement engagement)
        {
            _state = state;
            _rules = rules;
            _grid = grid;
            _hash = hash;
            _engagement = engagement;
        }

        public void Step(float seconds)
        {
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var squad = _state.Squads[s];
                squad.Advanced = false;
                squad.Blocked = false;
                if (squad.Alive == 0) continue;
                if (squad.Moving) Advance(squad, s, seconds);
                LayOutSlots(squad);
            }
        }

        void Advance(SquadData squad, int index, float seconds)
        {
            var waypoint = squad.Path[squad.PathIndex];
            var offset = waypoint - squad.Position;
            if (offset.LengthSquared() > 0.01f) squad.Facing = Vector2.Normalize(offset);

            squad.Blocked = BlockedByEnemy(squad);
            if (squad.Blocked) return;

            var speed = _rules[squad.Type].SquadSpeed;
            if (squad.Formation == FormationType.ShieldWall) speed *= _rules.ShieldWallSpeed;
            else if (squad.Formation == FormationType.SpearWall) speed *= _rules.SpearWallSpeed;
            if (OverlapsFriendly(squad, index)) speed *= MovementSettings.FriendlyOverlapSlowdown;
            if (IsLagging(squad)) speed *= 0.3f;

            var before = squad.Position;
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

            // Chasing on its own, a squad never goes past its leash. One already outside it (the stance changed)
            // may only come back.
            var leash = _engagement.Leash(squad);
            var distanceFromPost = Vector2.Distance(squad.Position, squad.Post);
            if (squad.Auto && distanceFromPost > leash && distanceFromPost > Vector2.Distance(before, squad.Post))
            {
                squad.Position = Vector2.Distance(before, squad.Post) > leash
                    ? before
                    : squad.Post + Vector2.Normalize(squad.Position - squad.Post) * leash;
                squad.Stop();
            }

            var travelled = Vector2.Distance(before, squad.Position);
            squad.Run += travelled;
            squad.Advanced = travelled > 0.001f;

            if (squad.TrailCount == 0 || Vector2.Distance(
                    squad.Trail[(squad.TrailCount - 1) % SquadData.TrailLength], squad.Position) >= 1f)
                squad.Trail[squad.TrailCount++ % SquadData.TrailLength] = squad.Position;

            if (!squad.Moving && squad.HasArrivalFacing) squad.Facing = squad.ArrivalFacing;
        }

        void LayOutSlots(SquadData squad)
        {
            SquadRoute.Layout(_grid, squad.Position, squad.Facing, squad.Formation, squad.Alive, !squad.Moving,
                out var columns, out var centre);

            // While moving, also fit the narrowest spot just ahead, so the squad forms a column before a gap.
            if (squad.Moving)
            {
                var ahead = squad.Path[squad.PathIndex] - squad.Position;
                var length = ahead.Length();
                if (length > 0.001f) ahead /= length;
                for (var d = 1f; d <= Math.Min(4f, length); d += 1f)
                {
                    SquadRoute.Layout(_grid, squad.Position + ahead * d, squad.Facing, squad.Formation, squad.Alive,
                        false, out var there, out _);
                    columns = Math.Min(columns, there);
                }
            }

            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                if (_state.Health[i] > 0f)
                    _state.Slots[i] = SquadRoute.Slot(centre, squad.Facing, squad.Formation, _state.Rank[i],
                        squad.Alive, columns);
        }

        bool IsLagging(SquadData squad)
        {
            var behind = 0;
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                if (_state.Health[i] > 0f &&
                    Vector2.DistanceSquared(_state.Positions[i], _state.Slots[i]) > LagDistance * LagDistance)
                    behind++;
            return behind * 4 > squad.Alive;
        }

        bool OverlapsFriendly(SquadData squad, int index)
        {
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var other = _state.Squads[s];
                if (s == index || other.Alive == 0 || !other.Owner.Equals(squad.Owner)) continue;
                var reach = Radius(squad) + Radius(other);
                if (Vector2.DistanceSquared(squad.Position, other.Position) < reach * reach) return true;
            }
            return false;
        }

        static float Radius(SquadData squad) =>
            (float)Math.Sqrt(squad.Alive) * Formation.Spacing(squad.Formation, MovementSettings.Spacing) * 0.5f;

        // An enemy soldier touching one of ours, in the direction of travel.
        bool BlockedByEnemy(SquadData squad)
        {
            var reach = MovementSettings.EnemyContactDistance + 0.3f;
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f) continue;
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
