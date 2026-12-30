using System;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Standing archers shoot at enemy squads in range. Arrows land later and never hit friends.</summary>
    internal sealed class Archery
    {
        readonly SimState _state;
        readonly CombatRules _rules;
        readonly SimRandom _random;

        public Archery(SimState state, CombatRules rules, SimRandom random)
        {
            _state = state;
            _rules = rules;
            _random = random;
        }

        public void Step(int tick)
        {
            Land(tick);
            foreach (var squad in _state.Squads)
            {
                var unit = _rules[squad.Type];
                if (unit.Range <= 0f || squad.Alive == 0 || squad.Moving) continue;
                // A wagon the squad was sent after comes before anything else.
                var wagon = Ordered(squad, unit.Range);
                var target = wagon < 0 ? TargetOf(squad, unit.Range) : null;
                if (wagon < 0 && target == null && !RazeInRange(squad, unit.Range)) wagon = WagonInRange(squad, unit.Range);
                var building = target == null && wagon < 0 ? BuildingInRange(squad, unit.Range) : null;
                if (target == null && wagon < 0 && building == null) continue;

                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    if (_state.Health[i] <= 0f || _state.Target[i] >= 0 || _state.Cooldown[i] > 0f) continue;
                    if (target != null) Shoot(tick, i, unit, target);
                    else if (wagon >= 0) ShootWagon(tick, i, unit, wagon);
                    else ShootAt(tick, i, unit, building);
                }
            }
        }

        // The ordered target if it's in range, otherwise the nearest enemy squad that is.
        SquadData TargetOf(SquadData squad, float range)
        {
            if (squad.TargetSquad >= 0)
            {
                var ordered = _state.Squads[squad.TargetSquad];
                if (ordered.Alive > 0 && Vector2.Distance(squad.Position, ordered.Position) <= range) return ordered;
            }
            SquadData best = null;
            var bestDistance = range;
            foreach (var other in _state.Squads)
            {
                if (other.Alive == 0 || other.Owner.Equals(squad.Owner)) continue;
                var distance = Vector2.Distance(squad.Position, other.Position);
                if (distance > bestDistance) continue;
                best = other;
                bestDistance = distance;
            }
            return best;
        }

        void Shoot(int tick, int shooter, UnitDefinition unit, SquadData target)
        {
            var rank = Math.Min((int)_random.Range(0f, target.Alive), target.Alive - 1);
            var victim = -1;
            for (var i = target.FirstSoldier; i < target.FirstSoldier + target.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f || _state.Rank[i] != rank) continue;
                victim = i;
                break;
            }
            if (victim < 0) return;

            _state.Cooldown[shooter] = unit.VolleySeconds;
            var from = _state.Positions[shooter];
            var to = _state.Positions[victim];
            var seconds = Vector2.Distance(from, to) / _rules.ArrowSpeed;
            _state.Events.Add(new SimEvent(SimEventType.Arrow, shooter, from, to, seconds));
            if (_random.Range(0f, 1f) > unit.ArrowHitChance) return;
            _state.Arrows.Add(new ArrowData
            {
                Victim = victim,
                ImpactTick = tick + Math.Max(1, (int)(seconds * Simulation.TicksPerSecond)),
                Damage = unit.ArrowDamage,
                From = from,
            });
        }

        int Ordered(SquadData squad, float range) =>
            squad.Order == SquadOrder.Raid && InRange(squad, _state.Wagons[squad.TargetWagon], range)
                ? squad.TargetWagon
                : -1;

        static bool InRange(SquadData squad, WagonData wagon, float range) =>
            wagon.Health > 0f && Vector2.Distance(squad.Position, wagon.Position) <= range;

        int WagonInRange(SquadData squad, float range)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var w = 0; w < _state.Wagons.Count; w++)
            {
                var wagon = _state.Wagons[w];
                if (wagon.Owner.Equals(squad.Owner) || !InRange(squad, wagon, range)) continue;
                var distance = Vector2.DistanceSquared(squad.Position, wagon.Position);
                if (distance >= bestDistance) continue;
                best = w;
                bestDistance = distance;
            }
            return best;
        }

        void ShootWagon(int tick, int shooter, UnitDefinition unit, int index)
        {
            var wagon = _state.Wagons[index];
            _state.Cooldown[shooter] = unit.VolleySeconds;
            var from = _state.Positions[shooter];
            var seconds = Vector2.Distance(from, wagon.Position) / _rules.ArrowSpeed;
            _state.Events.Add(new SimEvent(SimEventType.Arrow, shooter, from,
                wagon.PositionAfter(seconds * _rules.Economy.WagonSpeed), seconds));
            if (_random.Range(0f, 1f) > unit.ArrowHitChance) return;
            _state.Arrows.Add(new ArrowData
            {
                Victim = -1,
                Wagon = index,
                ImpactTick = tick + Math.Max(1, (int)(seconds * Simulation.TicksPerSecond)),
                Damage = unit.ArrowDamage * _rules.Economy.WagonArrowDamageTaken,
                From = from,
            });
        }

        bool RazeInRange(SquadData squad, float range)
        {
            if (squad.Order != SquadOrder.Raze) return false;
            var ordered = _state.Buildings[squad.TargetBuilding];
            return ordered.Health > 0f && Vector2.Distance(squad.Position, ordered.Closest(squad.Position)) <= range;
        }

        BuildingData BuildingInRange(SquadData squad, float range)
        {
            if (RazeInRange(squad, range)) return _state.Buildings[squad.TargetBuilding];
            foreach (var other in _state.Buildings)
                if (other.Health > 0f && !other.Owner.Equals(squad.Owner) &&
                    Vector2.Distance(squad.Position, other.Closest(squad.Position)) <= range)
                    return other;
            return null;
        }

        void ShootAt(int tick, int shooter, UnitDefinition unit, BuildingData building)
        {
            _state.Cooldown[shooter] = unit.VolleySeconds;
            var from = _state.Positions[shooter];
            var to = building.Closest(from);
            var seconds = Vector2.Distance(from, to) / _rules.ArrowSpeed;
            _state.Events.Add(new SimEvent(SimEventType.Arrow, shooter, from, to, seconds));
            _state.Arrows.Add(new ArrowData
            {
                Victim = -1,
                Building = building,
                ImpactTick = tick + Math.Max(1, (int)(seconds * Simulation.TicksPerSecond)),
                Damage = unit.ArrowDamage * unit.BuildingDamage,
                From = from,
            });
        }

        void Land(int tick)
        {
            var arrows = _state.Arrows;
            var kept = 0;
            for (var a = 0; a < arrows.Count; a++)
            {
                var arrow = arrows[a];
                if (arrow.ImpactTick > tick)
                {
                    arrows[kept++] = arrow;
                    continue;
                }
                if (arrow.Victim < 0)
                {
                    if (arrow.Building != null) _state.BuildingDamage.Add((arrow.Building, arrow.Damage));
                    else _state.WagonDamage.Add((arrow.Wagon, arrow.Damage));
                    continue;
                }
                var squad = _state.Squads[_state.SquadOf[arrow.Victim]];
                var damage = arrow.Damage * _rules[squad.Type].ArrowDamageTaken;
                var direction = arrow.From - _state.Positions[arrow.Victim];
                if (squad.Formation == FormationType.ShieldWall && Vector2.Dot(direction, squad.Facing) > 0f)
                    damage *= _rules.ShieldWallArrowDamage;
                _state.Damage.Add((arrow.Victim, damage));
            }
            arrows.RemoveRange(kept, arrows.Count - kept);
        }
    }
}
