using System;
using System.Collections.Generic;
using System.Numerics;
using RTS.Sim;

namespace RTS.AI
{
    /// <summary>
    /// The computer player: builds, expands to resource sites, recruits, takes zones, defends its base and attacks once it has
    /// an army. It plays by the player's rules, reading the world view and issuing commands.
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
        const float OutpostFromSite = 8f;
        const int SquadsBeforeSaving = 2;
        const float GuardedMetres = 20f; // a wagon this near its main building is left alone
        const float RaidMetres = 60f;

        static readonly UnitType[] Rotation =
            { UnitType.Spearmen, UnitType.Swordsmen, UnitType.Archers, UnitType.Cavalry };

        readonly PlayerId _player;
        readonly CombatRules _rules;
        readonly HashSet<int> _onZones = new HashSet<int>(); // squads the zones have claimed this turn
        readonly List<int> _wanted = new List<int>(); // zones that need a squad
        readonly List<int> _holders = new List<int>(); // for each of those, its squad or -1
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

            var hasBarracks = FindBuilding(world, BuildingType.Barracks, true, out var barracks);
            // One foundation at a time: there is usually only one crew.
            var placed = false;
            var saving = Unfinished(world) < 0
                ? Develop(world, world.Building(home).Position, hasBarracks, command =>
                {
                    placed = true;
                    issue(command);
                })
                : 0f;
            // The view still shows the Supply a placement is about to take, so recruiting waits a turn.
            var traded = hasBarracks && !placed && Trade(world, saving, issue);
            if (hasBarracks && !placed && !traded) Recruit(world, barracks, saving, issue);
            Construct(world, home, issue);
            Command(world, world.Building(home).Position, issue);
        }

        // Home depot, then barracks, then outposts and depots on the sites of this half. Returns the Supply to put
        // aside for the next of them.
        float Develop(IWorldView world, Vector2 home, bool hasBarracks, Action<Command> issue)
        {
            var sites = new List<Vector2>();
            for (var i = 0; i < world.SiteCount; i++) sites.Add(world.Site(i));
            sites.Sort((a, b) => Vector2.DistanceSquared(a, home).CompareTo(Vector2.DistanceSquared(b, home)));

            var depotCost = _rules.Economy[BuildingType.Depot].Cost;
            foreach (var site in sites)
            {
                if (Vector2.Distance(site, home) > _rules.Economy.BuildRadius || BuildingOn(world, site) >= 0) continue;
                if (world.Supply(_player) < depotCost) return depotCost;
                if (TryPlace(world, BuildingType.Depot, site, issue)) return 0f;
            }

            if (!hasBarracks)
            {
                Build(world, home, issue);
                return 0f;
            }

            foreach (var site in sites)
            {
                var standing = BuildingOn(world, site);
                if (standing >= 0 && !world.Building(standing).Owner.Equals(_player)) continue;
                var covered = Covered(world, site);
                if (standing >= 0 && covered || OnEnemyHalf(world, site, home)) continue;

                var type = covered ? BuildingType.Depot : BuildingType.Outpost;
                var cost = _rules.Economy[type].Cost;
                if (world.Supply(_player) < cost) return cost;
                if (covered)
                {
                    if (TryPlace(world, type, site, issue)) return 0f;
                    continue;
                }

                var toward = Vector2.Normalize(home - site);
                for (var step = 0; step < 8; step++)
                {
                    var angle = (step % 2 == 0 ? 1 : -1) * ((step + 1) / 2) * MathF.PI / 4f;
                    var spot = site + Vector2.Transform(toward, Matrix3x2.CreateRotation(angle)) * OutpostFromSite;
                    if (TryPlace(world, type, spot, issue)) return 0f;
                }
            }
            return 0f;
        }

        bool TryPlace(IWorldView world, BuildingType type, Vector2 spot, Action<Command> issue)
        {
            if (!world.CanPlace(_player, type, spot)) return false;
            issue(new PlaceBuildingCommand(_player, type, spot));
            return true;
        }

        static int BuildingOn(IWorldView world, Vector2 site)
        {
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (building.Health > 0f && Vector2.DistanceSquared(building.Position, site) < 1f) return i;
            }
            return -1;
        }

        bool Covered(IWorldView world, Vector2 point)
        {
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (building.Owner.Equals(_player) && building.Health > 0f && building.Built &&
                    Vector2.Distance(building.Position, point) <= _rules.Economy.RadiusOf(building.Type))
                    return true;
            }
            return false;
        }

        bool OnEnemyHalf(IWorldView world, Vector2 point, Vector2 home) =>
            FindBuilding(world, BuildingType.Main, false, out var theirs) &&
            Vector2.Distance(point, world.Building(theirs).Position) < Vector2.Distance(point, home);

        int Unfinished(IWorldView world)
        {
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (building.Owner.Equals(_player) && building.Health > 0f && !building.Built) return i;
            }
            return -1;
        }

        // What to tear down: the outlying buildings nearest home first, the main building last.
        int Objective(IWorldView world, Vector2 home)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (building.Owner.Equals(_player) || building.Health <= 0f ||
                    building.Type != BuildingType.Outpost && building.Type != BuildingType.Depot) continue;
                var distance = Vector2.DistanceSquared(building.Position, home);
                if (distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            if (best < 0) FindBuilding(world, BuildingType.Main, false, out best);
            return best;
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
            var unfinished = Unfinished(world);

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

        void Recruit(IWorldView world, int barracks, float saving, Action<Command> issue)
        {
            var building = world.Building(barracks);
            if (!building.Built || building.Queued >= QueueDepth) return;
            // Every other squad answers what the enemy has most of; the rest keep the army mixed.
            var type = _recruited % 2 == 0 ? Rotation[_recruited / 2 % Rotation.Length] : CounterToEnemy(world);
            // With a few squads to hold with, expanding comes before more of them.
            if (Army(world) < SquadsBeforeSaving) saving = 0f;
            if (world.Supply(_player) < _rules[type].Cost + saving) return;
            issue(new RecruitCommand(_player, barracks, type));
            _recruited++;
        }

        int Army(IWorldView world)
        {
            var squads = 0;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (squad.Owner.Equals(_player) && squad.Alive > 0 && squad.Type != UnitType.Builders) squads++;
            }
            return squads;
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

        // Buys a wagon when there is Supply to spare for one.
        bool Trade(IWorldView world, float saving, Action<Command> issue)
        {
            if (Army(world) < SquadsBeforeSaving ||
                world.Supply(_player) < _rules.Economy.WagonCost + saving) return false;
            for (var i = 0; i < world.BuildingCount; i++)
            {
                if (!world.CanBuyWagon(_player, i)) continue;
                issue(new BuyWagonCommand(_player, i));
                return true;
            }
            return false;
        }

        // With nothing else to do, cavalry goes after wagons that are out on their own.
        void Raid(IWorldView world, Action<Command> issue)
        {
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (squad.Owner.Equals(_player) && squad.Type == UnitType.Cavalry && squad.Alive > 0 &&
                    !squad.Fighting && !_onZones.Contains(s))
                    Wagons(world, squad, issue);
            }
        }

        // True if the squad is after a wagon, or has just been sent after one.
        bool Wagons(IWorldView world, SquadState squad, Action<Command> issue)
        {
            if (squad.TargetWagon >= 0) return true;
            var guarded = FindBuilding(world, BuildingType.Main, false, out var theirs);
            var main = guarded ? world.Building(theirs).Position : default;
            var prey = -1;
            var best = float.MaxValue;
            for (var w = 0; w < world.WagonCount; w++)
            {
                var wagon = world.Wagon(w);
                if (wagon.Owner.Equals(_player) || wagon.Health <= 0f) continue;
                var distance = Vector2.Distance(squad.Position, wagon.Position);
                // Anything close is fair game; cavalry also rides out to the exposed ones.
                var exposed = !guarded || Vector2.Distance(main, wagon.Position) > GuardedMetres;
                var reach = squad.Type == UnitType.Cavalry && exposed ? RaidMetres : EngageMetres;
                if (distance > reach || distance >= best) continue;
                prey = w;
                best = distance;
            }
            if (prey < 0) return false;
            issue(new AttackWagonCommand(_player, squad.Id, prey));
            return true;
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
            _onZones.Clear();
            if (!threatened) Zones(world, home, issue);
            if (!threatened && !_attacking)
            {
                Raid(world, issue);
                return;
            }

            var objective = Objective(world, home);
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) || squad.Alive == 0 || squad.Fighting ||
                    squad.Type == UnitType.Builders || _onZones.Contains(s)) continue;

                var reach = threatened ? float.MaxValue : EngageMetres;
                var enemy = BestEnemy(world, squad, reach, threatened ? home : squad.Position);
                if (enemy >= 0)
                {
                    if (enemy != squad.Target) issue(new AttackSquadCommand(_player, squad.Id, new SquadId(enemy)));
                }
                else if (Wagons(world, squad, issue))
                {
                }
                else if (objective >= 0 && squad.TargetBuilding != objective)
                {
                    issue(new AttackBuildingCommand(_player, squad.Id, objective));
                }
            }
        }

        // One squad for each zone that isn't safely ours, nearest home first. An attack keeps half the army.
        void Zones(IWorldView world, Vector2 home, Action<Command> issue)
        {
            _wanted.Clear();
            _holders.Clear();
            for (var z = 0; z < world.ZoneCount; z++)
            {
                var zone = world.Zone(z);
                if (zone.Owner == _player.Value && !zone.Contested &&
                    (zone.Capturer < 0 || zone.Capturer == _player.Value)) continue;
                var at = 0;
                while (at < _wanted.Count && Vector2.DistanceSquared(world.Zone(_wanted[at]).Position, home) <=
                    Vector2.DistanceSquared(zone.Position, home)) at++;
                _wanted.Insert(at, z);
            }

            var limit = _attacking ? (Army(world) + 1) / 2 : int.MaxValue;
            // Squads already there or on the way keep their zone before anyone else is sent.
            foreach (var z in _wanted)
            {
                var holder = _onZones.Count < limit ? Nearest(world, world.Zone(z), true) : -1;
                if (holder >= 0) _onZones.Add(holder);
                _holders.Add(holder);
            }
            for (var i = 0; i < _wanted.Count; i++)
            {
                var zone = world.Zone(_wanted[i]);
                var holder = _holders[i];
                if (holder < 0 && _onZones.Count < limit)
                {
                    holder = Nearest(world, zone, false);
                    if (holder >= 0) _onZones.Add(holder);
                }
                if (holder >= 0) Hold(world, world.Squad(holder), zone, issue);
            }
        }

        // The unclaimed squad nearest the zone: one already after it, or one with nothing else to do.
        int Nearest(IWorldView world, ZoneState zone, bool committed)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) || squad.Alive == 0 || squad.Type == UnitType.Builders ||
                    _onZones.Contains(s)) continue;
                if (committed ? !Holding(squad, zone) && !Targets(world, squad, zone)
                    : squad.Fighting || squad.TargetWagon >= 0) continue;
                var distance = Vector2.DistanceSquared(squad.Position, zone.Position);
                if (distance >= bestDistance) continue;
                best = s;
                bestDistance = distance;
            }
            return best;
        }

        // Fights whoever stands in the zone, and otherwise goes to stand in it.
        void Hold(IWorldView world, SquadState squad, ZoneState zone, Action<Command> issue)
        {
            if (squad.Fighting || Targets(world, squad, zone)) return;
            var enemy = BestEnemy(world, squad, zone.Radius, zone.Position);
            if (enemy >= 0) issue(new AttackSquadCommand(_player, squad.Id, new SquadId(enemy)));
            else if (!Holding(squad, zone))
                issue(new MoveSquadCommand(_player, squad.Id, zone.Position));
        }

        // Standing in the zone or on the way there, with no errand elsewhere. A squad's destination alone says
        // nothing: it outlives the move order it came from.
        static bool Holding(SquadState squad, ZoneState zone) =>
            squad.TargetBuilding < 0 && squad.TargetWagon < 0 &&
            Inside(zone, squad.Moving ? squad.Destination : squad.Position);

        static bool Inside(ZoneState zone, Vector2 point) =>
            Vector2.DistanceSquared(zone.Position, point) <= zone.Radius * zone.Radius;

        static bool Targets(IWorldView world, SquadState squad, ZoneState zone)
        {
            if (squad.Target < 0) return false;
            var target = world.Squad(squad.Target);
            return target.Alive > 0 && Inside(zone, target.Position);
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
