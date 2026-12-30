using System;
using System.Numerics;
using RTS.Sim;

namespace RTS.AI
{
    /// <summary>
    /// The computer player: builds a barracks, recruits, defends its base and attacks once it has an army. It plays
    /// by the player's rules, reading the world view and issuing commands.
    /// </summary>
    public sealed class SkirmishOpponent
    {
        const int ThinkTicks = 2 * Simulation.TicksPerSecond;
        const int FirstAttackTick = 90 * Simulation.TicksPerSecond;
        const int AttackSquads = 4;
        const int RetreatSquads = 1;
        const int QueueDepth = 2;
        const float ThreatMetres = 30f;
        const float EngageMetres = 18f;
        const float PreferenceMetres = 15f;

        static readonly UnitType[] Rotation =
            { UnitType.Spearmen, UnitType.Swordsmen, UnitType.Archers, UnitType.Cavalry };

        readonly PlayerId _player;
        readonly CombatRules _rules;
        int _nextThink;
        int _recruited;
        bool _attacking;

        public SkirmishOpponent(PlayerId player, CombatRules rules = null)
        {
            _player = player;
            _rules = rules ?? new CombatRules();
        }

        public void Think(IWorldView world, Action<Command> issue)
        {
            if (world.Tick < _nextThink || world.Winner >= 0) return;
            _nextThink = world.Tick + ThinkTicks;
            if (!FindBuilding(world, BuildingType.Main, true, out var home)) return;

            if (FindBuilding(world, BuildingType.Barracks, true, out var barracks)) Recruit(world, barracks, issue);
            else Build(world, world.Building(home).Position, issue);
            Construct(world, home, issue);
            Command(world, world.Building(home).Position, issue);
        }

        bool FindBuilding(IWorldView world, BuildingType type, bool own, out int index)
        {
            for (index = 0; index < world.BuildingCount; index++)
            {
                var building = world.Building(index);
                if (building.Health > 0f && building.Type == type && building.Owner.Equals(_player) == own)
                    return true;
            }
            index = -1;
            return false;
        }

        // Keeps one crew alive and puts idle crews on whatever is unfinished.
        void Construct(IWorldView world, int home, Action<Command> issue)
        {
            var unfinished = -1;
            for (var i = 0; i < world.BuildingCount && unfinished < 0; i++)
            {
                var building = world.Building(i);
                if (building.Owner.Equals(_player) && building.Health > 0f && !building.Built) unfinished = i;
            }

            var crews = 0;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) || squad.Type != UnitType.Builders || squad.Alive == 0) continue;
                crews++;
                if (unfinished >= 0 && squad.TargetBuilding < 0)
                    issue(new BuildCommand(_player, squad.Id, unfinished));
            }
            if (crews == 0 && world.Building(home).Queued == 0 &&
                world.Supply(_player) >= _rules[UnitType.Builders].Cost)
                issue(new RecruitCommand(_player, home, UnitType.Builders));
        }

        // Rings around the main building, the side facing the middle first.
        void Build(IWorldView world, Vector2 home, Action<Command> issue)
        {
            var forward = home.Y > 0f ? -1f : 1f;
            for (var distance = 10f; distance <= 20f; distance += 5f)
            for (var step = 0; step < 8; step++)
            {
                var angle = (step % 2 == 0 ? 1 : -1) * ((step + 1) / 2) * MathF.PI / 4f;
                var spot = home + new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * (forward * distance);
                if (!world.CanPlace(_player, BuildingType.Barracks, spot)) continue;
                issue(new PlaceBuildingCommand(_player, BuildingType.Barracks, spot));
                return;
            }
        }

        void Recruit(IWorldView world, int barracks, Action<Command> issue)
        {
            var building = world.Building(barracks);
            if (!building.Built || building.Queued >= QueueDepth) return;
            // Every other squad answers what the enemy has most of; the rest keep the army mixed.
            var type = _recruited % 2 == 0 ? Rotation[_recruited / 2 % Rotation.Length] : CounterToEnemy(world);
            if (world.Supply(_player) < _rules[type].Cost) return;
            issue(new RecruitCommand(_player, barracks, type));
            _recruited++;
        }

        UnitType CounterToEnemy(IWorldView world)
        {
            Span<int> alive = stackalloc int[5];
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) && squad.Type != UnitType.Builders) alive[(int)squad.Type] += squad.Alive;
            }
            var most = 0;
            for (var type = 1; type < alive.Length; type++)
                if (alive[type] > alive[most]) most = type;
            return (UnitType)most switch
            {
                UnitType.Spearmen => UnitType.Swordsmen,
                UnitType.Cavalry => UnitType.Spearmen,
                _ => UnitType.Cavalry,
            };
        }

        void Command(IWorldView world, Vector2 home, Action<Command> issue)
        {
            var mine = 0;
            var threatened = false;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (squad.Alive == 0 || squad.Type == UnitType.Builders) continue;
                if (squad.Owner.Equals(_player)) mine++;
                else if (Vector2.Distance(squad.Position, home) <= ThreatMetres) threatened = true;
            }
            if (mine >= AttackSquads && world.Tick >= FirstAttackTick) _attacking = true;
            else if (mine <= RetreatSquads) _attacking = false;
            if (!threatened && !_attacking) return;

            var hasObjective = FindBuilding(world, BuildingType.Main, false, out var objective);
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) || squad.Alive == 0 || squad.Fighting ||
                    squad.Type == UnitType.Builders) continue;

                var reach = threatened ? float.MaxValue : EngageMetres;
                var enemy = BestEnemy(world, squad, reach, threatened ? home : squad.Position);
                if (enemy >= 0)
                {
                    if (enemy != squad.Target) issue(new AttackSquadCommand(_player, squad.Id, new SquadId(enemy)));
                }
                else if (hasObjective && squad.TargetBuilding != objective)
                {
                    issue(new AttackBuildingCommand(_player, squad.Id, objective));
                }
            }
        }

        // When defending, only enemies near home count; on the attack, only those near the squad.
        int BestEnemy(IWorldView world, SquadState squad, float reach, Vector2 around)
        {
            var limit = reach == float.MaxValue ? ThreatMetres : reach;
            var best = -1;
            var bestScore = float.MaxValue;
            for (var t = 0; t < world.SquadCount; t++)
            {
                var enemy = world.Squad(t);
                if (enemy.Owner.Equals(_player) || enemy.Alive == 0) continue;
                if (Vector2.Distance(around, enemy.Position) > limit) continue;
                var score = Vector2.Distance(squad.Position, enemy.Position);
                if (Counters(squad.Type, enemy.Type)) score -= PreferenceMetres;
                if (Counters(enemy.Type, squad.Type)) score += PreferenceMetres;
                if (score >= bestScore) continue;
                best = t;
                bestScore = score;
            }
            return best;
        }

        static bool Counters(UnitType attacker, UnitType defender) => attacker switch
        {
            UnitType.Spearmen => defender == UnitType.Cavalry,
            UnitType.Swordsmen => defender == UnitType.Spearmen,
            UnitType.Archers => defender == UnitType.Spearmen,
            _ => defender == UnitType.Archers || defender == UnitType.Swordsmen,
        };
    }
}
