using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Each soldier picks a nearby enemy, and strikes it when in reach.</summary>
    internal sealed class Melee
    {
        const int RetargetTicks = 5;

        readonly SimState _state;
        readonly CombatRules _rules;
        readonly SpatialHash _hash;
        readonly SimRandom _random;

        public Melee(SimState state, CombatRules rules, SpatialHash hash, SimRandom random)
        {
            _state = state;
            _rules = rules;
            _hash = hash;
            _random = random;
        }

        public void Step(int tick, float seconds)
        {
            foreach (var squad in _state.Squads)
            {
                squad.Contacts = 0;
                if (squad.ChargeTicks > 0) squad.ChargeTicks--;
            }

            for (var i = 0; i < _state.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f) continue;
                _state.Cooldown[i] -= seconds;
                var squad = _state.Squads[_state.SquadOf[i]];
                // A squad marching on an order only fights what stands in its way.
                if (squad.Type == UnitType.Builders ||
                    squad.Order == SquadOrder.Move && squad.Moving && !squad.Blocked)
                {
                    _state.Target[i] = -1;
                    continue;
                }

                var target = _state.Target[i];
                var radius = _rules[squad.Type].EngageRadius;
                if (target < 0 || _state.Health[target] <= 0f || (tick + i) % RetargetTicks == 0 ||
                    Vector2.DistanceSquared(_state.Positions[i], _state.Positions[target]) > radius * radius)
                    _state.Target[i] = target = Nearest(i, radius);
                if (InReach(i, target, squad)) squad.Contacts++;
            }

            foreach (var squad in _state.Squads)
            {
                if (squad.Contacts > 0)
                {
                    if (squad.Run >= _rules.ChargeRunUp)
                        squad.ChargeTicks = (int)(_rules.ChargeSeconds * Simulation.TicksPerSecond);
                    squad.Run = 0f;
                }
                else if (!squad.Advanced)
                {
                    squad.Run = 0f;
                }
            }

            for (var i = 0; i < _state.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f || _state.Cooldown[i] > 0f) continue;
                var squad = _state.Squads[_state.SquadOf[i]];
                var target = _state.Target[i];
                if (InReach(i, target, squad)) Strike(i, target, squad);
            }
        }

        bool InReach(int soldier, int target, SquadData squad)
        {
            if (target < 0) return false;
            var reach = _rules[squad.Type].Reach;
            return Vector2.DistanceSquared(_state.Positions[soldier], _state.Positions[target]) <= reach * reach;
        }

        int Nearest(int soldier, float radius)
        {
            var position = _state.Positions[soldier];
            var owner = _state.Squads[_state.SquadOf[soldier]].Owner;
            var best = -1;
            var bestDistance = radius * radius;
            var cells = (int)(radius / SpatialHash.CellSize) + 1;
            _hash.CellOf(position, out var cx, out var cy);
            for (var y = cy - cells; y <= cy + cells; y++)
            for (var x = cx - cells; x <= cx + cells; x++)
            for (var j = _hash.First(x, y); j >= 0; j = _hash.Next(j))
            {
                if (_state.Health[j] <= 0f || _state.Squads[_state.SquadOf[j]].Owner.Equals(owner)) continue;
                var distance = Vector2.DistanceSquared(position, _state.Positions[j]);
                if (distance > bestDistance) continue;
                best = j;
                bestDistance = distance;
            }
            return best;
        }

        void Strike(int attacker, int victim, SquadData squad)
        {
            var unit = _rules[squad.Type];
            _state.Cooldown[attacker] = unit.AttackSeconds;
            _state.Events.Add(new SimEvent(SimEventType.Strike, attacker, _state.Positions[attacker],
                _state.Positions[victim]));
            if (_random.Range(0f, 1f) > unit.HitChance) return;

            var defender = _state.Squads[_state.SquadOf[victim]];
            // 1 = straight ahead of the defending squad, -1 = straight behind.
            var from = _state.Positions[attacker] - _state.Positions[victim];
            var side = from.LengthSquared() > 0.0001f ? Vector2.Dot(Vector2.Normalize(from), defender.Facing) : 1f;
            var front = side > 0.35f;
            var spearWall = defender.Formation == FormationType.SpearWall;

            var damage = unit.Damage * unit.DamageAgainst(defender.Type);
            if (!front)
            {
                damage *= side < -0.35f ? _rules.RearDamage : _rules.FlankDamage;
                if (spearWall) damage *= _rules.SpearWallFlankDamage;
            }
            if (squad.Formation == FormationType.SpearWall && defender.Type == UnitType.Cavalry)
                damage *= _rules.SpearWallVsCavalry;

            // Spears that stand and face the charge take its force away.
            var braced = front && defender.Type == UnitType.Spearmen && (spearWall || !defender.Moving);
            if (squad.ChargeTicks > 0 && !braced) damage *= unit.ChargeBonus;

            _state.Damage.Add((victim, damage));
        }
    }
}
