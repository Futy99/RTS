using System.Numerics;

namespace RTS.Sim
{
    /// <summary>
    /// Decides where a squad goes by itself: after its attack target, after enemies its stance lets it chase, or
    /// back to its post.
    /// </summary>
    internal sealed class Engagement
    {
        const int ThinkTicks = 10;
        const float WallStandoff = 1f;
        const float MaxLeadSeconds = 10f;

        readonly SimState _state;
        readonly CombatRules _rules;
        readonly NavGrid _grid;
        readonly Pathfinder _pathfinder;

        public Engagement(SimState state, CombatRules rules, NavGrid grid, Pathfinder pathfinder)
        {
            _state = state;
            _rules = rules;
            _grid = grid;
            _pathfinder = pathfinder;
        }

        public float Leash(SquadData squad) =>
            squad.Stance == Stance.Aggressive ? _rules.AggressiveLeash : _rules.DefendLeash;

        public void Step(int tick)
        {
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var squad = _state.Squads[s];
                if (squad.Alive == 0) continue;
                if (squad.Order == SquadOrder.Move)
                {
                    if (squad.Moving) continue;
                    squad.Order = SquadOrder.None;
                    squad.PostFacing = squad.Facing;
                }
                if (squad.Order == SquadOrder.Attack && _state.Squads[squad.TargetSquad].Alive == 0)
                {
                    squad.Order = SquadOrder.None;
                    squad.TargetSquad = -1;
                    squad.Post = squad.Position;
                    squad.PostFacing = squad.Facing;
                    squad.Stop();
                }
                if (squad.Order == SquadOrder.Raze && _state.Buildings[squad.TargetBuilding].Health <= 0f ||
                    squad.Order == SquadOrder.Build && Finished(_state.Buildings[squad.TargetBuilding]) ||
                    squad.Order == SquadOrder.Raid && _state.Wagons[squad.TargetWagon].Health <= 0f)
                {
                    squad.Order = SquadOrder.None;
                    squad.Post = squad.Position;
                    squad.PostFacing = squad.Facing;
                    squad.Stop();
                }
                if (tick % ThinkTicks == 0) Think(squad);
            }
        }

        public void Think(SquadData squad)
        {
            if (squad.Order == SquadOrder.Attack)
            {
                Pursue(squad, _state.Squads[squad.TargetSquad], float.PositiveInfinity);
                return;
            }

            if (squad.Order == SquadOrder.Raze || squad.Order == SquadOrder.Build)
            {
                Approach(squad, _state.Buildings[squad.TargetBuilding]);
                return;
            }

            if (squad.Order == SquadOrder.Raid)
            {
                Chase(squad, _state.Wagons[squad.TargetWagon]);
                return;
            }

            // Builders never go after anyone.
            if (squad.Type == UnitType.Builders) return;

            if (squad.Stance == Stance.Hold)
            {
                squad.TargetSquad = -1;
                if (squad.Auto) squad.Stop();
                return;
            }

            var sight = squad.Stance == Stance.Aggressive ? _rules.AggressiveSight : _rules.DefendSight;
            var enemy = NearestEnemy(squad, sight);
            squad.TargetSquad = enemy;
            if (enemy >= 0)
            {
                squad.Auto = true;
                Pursue(squad, _state.Squads[enemy], Leash(squad));
            }
            else if (squad.Contacts == 0 && !squad.Moving && Vector2.DistanceSquared(squad.Position, squad.Post) > 0.25f)
            {
                squad.Auto = false;
                GoTo(squad, squad.Post);
                squad.ArrivalFacing = squad.PostFacing;
                squad.HasArrivalFacing = true;
            }
            else if (squad.Auto)
            {
                squad.Auto = false;
                squad.Stop();
            }
        }

        // The enemy squad nearest to us among those within sight of the post.
        int NearestEnemy(SquadData squad, float sight)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var s = 0; s < _state.Squads.Count; s++)
            {
                var other = _state.Squads[s];
                if (other.Alive == 0 || other.Owner.Equals(squad.Owner)) continue;
                if (Vector2.DistanceSquared(squad.Post, other.Position) > sight * sight) continue;
                var distance = Vector2.DistanceSquared(squad.Position, other.Position);
                if (distance >= bestDistance) continue;
                best = s;
                bestDistance = distance;
            }
            return best;
        }

        void Pursue(SquadData squad, SquadData enemy, float leash)
        {
            var range = _rules[squad.Type].Range;
            var offset = enemy.Position - squad.Position;
            var distance = offset.Length();
            var close = range > 0f ? distance <= range * 0.85f : squad.Contacts * 5 >= squad.Alive;
            var goal = enemy.Position;
            var fromPost = goal - squad.Post;
            if (fromPost.Length() > leash) goal = squad.Post + Vector2.Normalize(fromPost) * leash;

            if (close || Vector2.DistanceSquared(goal, squad.Position) < 1f)
            {
                squad.Stop();
                // A squad already fighting can't wheel round, so flanking it stays worthwhile.
                if (squad.Contacts == 0 && distance > 0.1f) squad.Facing = offset / distance;
                return;
            }
            GoTo(squad, goal);
            squad.HasArrivalFacing = false;
        }

        // Wagons are as fast as soldiers, so melee squads head for where it will be.
        void Chase(SquadData squad, WagonData wagon)
        {
            var unit = _rules[squad.Type];
            var offset = wagon.Position - squad.Position;
            var distance = offset.Length();
            if (unit.Range > 0f && distance <= unit.Range * 0.85f)
            {
                squad.Stop();
                if (squad.Contacts == 0 && distance > 0.1f) squad.Facing = offset / distance;
                return;
            }
            var lead = System.Math.Min(distance / unit.SquadSpeed, MaxLeadSeconds) * _rules.Economy.WagonSpeed;
            GoTo(squad, unit.Range > 0f ? wagon.Position : wagon.PositionAfter(lead));
            squad.HasArrivalFacing = false;
        }

        // Nothing left to work on: it is done, or it is gone.
        static bool Finished(BuildingData building) => building.Health <= 0f || building.Progress >= 1f;

        // Up to the wall, or to bow range of it.
        void Approach(SquadData squad, BuildingData building)
        {
            var range = _rules[squad.Type].Range;
            var standoff = range > 0f ? range * 0.85f : WallStandoff;
            var wall = building.Closest(squad.Position);
            var away = squad.Position - wall;
            var distance = away.Length();
            if (distance <= standoff + 0.5f)
            {
                squad.Stop();
                var toward = building.Centre - squad.Position;
                if (squad.Contacts == 0 && toward.LengthSquared() > 0.01f) squad.Facing = Vector2.Normalize(toward);
                return;
            }
            GoTo(squad, wall + away / distance * standoff);
            squad.HasArrivalFacing = false;
        }

        void GoTo(SquadData squad, Vector2 goal)
        {
            // Already heading there: searching again every think costs several long paths on one tick.
            if (squad.Moving && Vector2.DistanceSquared(squad.Path[squad.Path.Count - 1], goal) < 1f) return;
            if (!squad.Moving)
            {
                squad.TrailCount = 0;
                squad.Trail[squad.TrailCount++] = squad.Position;
            }
            var width = Formation.Width(squad.Formation, squad.Alive, MovementSettings.Spacing);
            squad.PathIndex = 0;
            // Most pursuits are across open ground and need no search.
            if (_grid.LineOfSight(squad.Position, goal, System.Math.Min(width * 0.5f, 2f)))
            {
                squad.Path.Clear();
                squad.Path.Add(goal);
            }
            else
            {
                SquadRoute.Find(_pathfinder, squad.Position, goal, squad.Formation, squad.Alive, squad.Path);
            }
        }
    }
}
