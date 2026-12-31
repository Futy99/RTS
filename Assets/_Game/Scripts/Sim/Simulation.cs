using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    public readonly struct LoggedCommand
    {
        public readonly int Tick;
        public readonly byte[] Data;

        public LoggedCommand(int tick, byte[] data)
        {
            Tick = tick;
            Data = data;
        }
    }

    public sealed class Simulation : IWorldView
    {
        public const int TicksPerSecond = 20;
        public const float TickSeconds = 1f / TicksPerSecond;
        public const int MaxSquadSize = 500;

        const float SpawnJitter = 0.2f;

        readonly SimRandom _random;
        readonly CombatRules _rules;
        readonly Queue<Command> _pending = new Queue<Command>();
        readonly List<LoggedCommand> _log = new List<LoggedCommand>();
        readonly SimState _state = new SimState();
        readonly NavGrid _grid;
        readonly IReadOnlyList<Vector2> _sites;
        readonly Pathfinder _pathfinder;
        readonly SpatialHash _hash;
        readonly Engagement _engagement;
        readonly SquadMovement _squadMovement;
        readonly SoldierMovement _soldierMovement;
        readonly Melee _melee;
        readonly Archery _archery;
        readonly Casualties _casualties;
        readonly Construction _construction;
        readonly Production _production;
        readonly Siege _siege;
        readonly Trade _trade;
        readonly Territory _territory;
        readonly IReadOnlyList<ZoneDefinition> _zones;
        readonly List<SpawnSquadCommand> _trained = new List<SpawnSquadCommand>();

        public Simulation(uint seed) : this(seed, MapDefinition.Open(256, 256)) { }

        public Simulation(uint seed, MapDefinition map, CombatRules rules = null)
        {
            _random = new SimRandom(seed);
            _rules = rules ?? new CombatRules();
            _grid = new NavGrid(map);
            _sites = map.Sites;
            _pathfinder = new Pathfinder(_grid);
            _hash = new SpatialHash(map.Width, map.Height);
            _engagement = new Engagement(_state, _rules, _grid, _pathfinder);
            _squadMovement = new SquadMovement(_state, _rules, _grid, _hash, _engagement);
            _soldierMovement = new SoldierMovement(_state, _rules, _grid, _hash);
            _melee = new Melee(_state, _rules, _hash, _random);
            _archery = new Archery(_state, _rules, _random);
            _casualties = new Casualties(_state);
            _trade = new Trade(_state, _rules);
            _construction = new Construction(_state, _rules, _grid, _pathfinder, new Roads(_grid, map.Sites), map.Sites, _trade,
                map.Zones);
            _production = new Production(_state, _rules, _construction);
            _siege = new Siege(_state, _rules, _construction);
            _zones = map.Zones;
            _territory = new Territory(_state, _rules, _zones);
            Array.Fill(_state.Points, _rules.Territory.StartingPoints);
        }

        public int Tick { get; private set; }
        public int SoldierCount => _state.SoldierCount;
        public int SquadCount => _state.Squads.Count;
        public int RejectedCommands { get; private set; }
        public IReadOnlyList<LoggedCommand> CommandLog => _log;
        public IReadOnlyList<SimEvent> Events => _state.Events;

        public Vector2 SoldierPosition(int index) => _state.Positions[index];
        public Vector2 SlotPosition(int index) => _state.Slots[index];
        public float Health(int index) => _state.Health[index];
        public bool Alive(int index) => _state.Health[index] > 0f;
        public int SquadOfSoldier(int index) => _state.SquadOf[index];

        public SquadState Squad(int index)
        {
            var squad = _state.Squads[index];
            return new SquadState(new SquadId(index), squad.Owner, squad.Type, squad.Stance, squad.Position,
                squad.Facing, squad.Destination, squad.Post, squad.Formation, squad.FirstSoldier, squad.SoldierCount,
                squad.Alive, squad.TargetSquad, squad.Moving, squad.Contacts > 0,
                squad.Order == SquadOrder.Raze || squad.Order == SquadOrder.Build ? squad.TargetBuilding : -1,
                squad.Order == SquadOrder.Raid ? squad.TargetWagon : -1);
        }

        public int SiteCount => _sites.Count;
        public Vector2 Site(int index) => _sites[index];
        public int ZoneCount => _zones.Count;

        public ZoneState Zone(int index)
        {
            var zone = _state.Zones[index];
            return new ZoneState(_zones[index].Centre, _zones[index].Radius, zone.Owner, zone.Capturer,
                (float)zone.Progress / _territory.CaptureTicks, zone.Contested);
        }

        public int BuildingCount => _state.Buildings.Count;
        public int WagonCount => _state.Wagons.Count;
        public bool CanBuyWagon(PlayerId player, int building) => _trade.CanBuy(player, building);

        public WagonState Wagon(int index)
        {
            var wagon = _state.Wagons[index];
            return new WagonState(wagon.Owner, wagon.Building, wagon.Position, wagon.Facing, wagon.Health,
                _rules.Economy.WagonHealth, wagon.Returning);
        }

        public int Winner => _state.Winner;
        public float Supply(PlayerId player) => _state.Supply[player.Value];
        public int VictoryPoints(PlayerId player) => _state.Points[player.Value];
        public int RoadLength(int building) => _state.Buildings[building].Road?.Points.Length ?? 0;
        public Vector2 RoadPoint(int building, int index) => _state.Buildings[building].Road.Points[index];

        public bool CanPlace(PlayerId player, BuildingType type, Vector2 position) =>
            IsFinite(position) && _construction.CanPlace(player, type, position);

        public BuildingState Building(int index)
        {
            var building = _state.Buildings[index];
            var definition = _rules.Economy[building.Type];
            var queued = building.Queue.Count;
            return new BuildingState(building.Owner, building.Type, building.Centre, building.Size, building.Health,
                definition.Health, building.Progress >= 1f, building.Progress, queued,
                queued > 0 ? building.Queue[0] : default, queued > 0 ? building.TrainTicksLeft * TickSeconds : 0f);
        }

        public int PathLength(int squad) => _state.Squads[squad].Path.Count - _state.Squads[squad].PathIndex;

        public Vector2 PathPoint(int squad, int index) =>
            _state.Squads[squad].Path[_state.Squads[squad].PathIndex + index];

        public void Enqueue(Command command) => _pending.Enqueue(command);

        public void Step()
        {
            _state.Events.Clear();
            while (_pending.Count > 0)
                Apply(_pending.Dequeue());
            _hash.Rebuild(_state.Positions, _state.Health, _state.SoldierCount);
            _engagement.Step(Tick);
            _squadMovement.Step(TickSeconds);
            _soldierMovement.Step(TickSeconds);
            _construction.Work(TickSeconds);
            _melee.Step(Tick, TickSeconds);
            _siege.Step();
            _archery.Step(Tick);
            _casualties.Resolve();
            _siege.Resolve();
            _territory.Step();
            // After the damage, so a wagon destroyed on arrival delivers nothing.
            _trade.Step(TickSeconds);
            _trained.Clear();
            _production.Step(TickSeconds, _trained);
            foreach (var spawn in _trained)
                TrySpawn(spawn);
            Tick++;
        }

        public ulong StateHash()
        {
            var hash = 14695981039346656037UL;
            Add(ref hash, Tick);
            Add(ref hash, (int)_random.State);
            foreach (var squad in _state.Squads)
            {
                Add(ref hash, squad.Owner.Value);
                Add(ref hash, (int)squad.Type);
                Add(ref hash, (int)squad.Stance);
                Add(ref hash, squad.Position);
                Add(ref hash, squad.Facing);
                Add(ref hash, squad.Destination);
                Add(ref hash, squad.Post);
                Add(ref hash, (int)squad.Formation);
                Add(ref hash, squad.Alive);
                Add(ref hash, (int)squad.Order);
                Add(ref hash, squad.TargetSquad);
                Add(ref hash, squad.TargetBuilding);
                Add(ref hash, squad.TargetWagon);
                Add(ref hash, squad.ChargeTicks);
                Add(ref hash, BitConverter.SingleToInt32Bits(squad.Run));
                Add(ref hash, squad.Path.Count - squad.PathIndex);
            }
            for (var i = 0; i < SoldierCount; i++)
            {
                Add(ref hash, _state.Positions[i]);
                Add(ref hash, BitConverter.SingleToInt32Bits(_state.Health[i]));
                Add(ref hash, BitConverter.SingleToInt32Bits(_state.Cooldown[i]));
                Add(ref hash, _state.Rank[i]);
                Add(ref hash, _state.Target[i]);
            }
            foreach (var arrow in _state.Arrows)
            {
                Add(ref hash, arrow.Victim);
                Add(ref hash, arrow.ImpactTick);
            }
            foreach (var building in _state.Buildings)
            {
                Add(ref hash, building.Owner.Value);
                Add(ref hash, (int)building.Type);
                Add(ref hash, building.Centre);
                Add(ref hash, BitConverter.SingleToInt32Bits(building.Health));
                Add(ref hash, BitConverter.SingleToInt32Bits(_state.Supply[building.Owner.Value]));
                Add(ref hash, BitConverter.SingleToInt32Bits(building.Progress));
                Add(ref hash, building.TrainTicksLeft);
                Add(ref hash, building.Queue.Count);
                Add(ref hash, building.Road?.Cells.Count ?? 0);
            }
            foreach (var wagon in _state.Wagons)
            {
                Add(ref hash, wagon.Building);
                Add(ref hash, BitConverter.SingleToInt32Bits(wagon.Health));
                Add(ref hash, BitConverter.SingleToInt32Bits(wagon.Travelled));
                Add(ref hash, wagon.Returning ? 1 : 0);
            }
            for (var i = 0; i < _state.HasHadMain.Length; i++)
            {
                if (!_state.HasHadMain[i]) continue;
                Add(ref hash, _state.Points[i]);
                Add(ref hash, _state.Drain[i]);
            }
            foreach (var zone in _state.Zones)
            {
                Add(ref hash, zone.Owner);
                Add(ref hash, zone.Capturer);
                Add(ref hash, zone.Progress);
            }
            return hash;
        }

        static void Add(ref ulong hash, int value) => hash = (hash ^ (uint)value) * 1099511628211UL;

        static void Add(ref ulong hash, Vector2 value)
        {
            Add(ref hash, BitConverter.SingleToInt32Bits(value.X));
            Add(ref hash, BitConverter.SingleToInt32Bits(value.Y));
        }

        void Apply(Command command)
        {
            _log.Add(new LoggedCommand(Tick, CommandSerializer.Serialize(command)));
            var accepted = command switch
            {
                SpawnSquadCommand spawn => TrySpawn(spawn),
                MoveSquadCommand move => TryMove(move),
                AttackSquadCommand attack => TryAttack(attack),
                SetFormationCommand formation => TrySetFormation(formation),
                SetStanceCommand stance => TrySetStance(stance),
                SpawnBuildingCommand building => IsFinite(building.Position) &&
                    _construction.TrySpawn(building.Player, building.Type, building.Position),
                PlaceBuildingCommand place => IsFinite(place.Position) &&
                    _construction.TryPlace(place.Player, place.Type, place.Position),
                RecruitCommand recruit => _production.TryRecruit(recruit),
                AttackBuildingCommand raze => TryRaze(raze),
                BuildCommand build => TryBuild(build),
                BuyWagonCommand buy => _trade.TryBuy(buy.Player, buy.Building),
                AttackWagonCommand raid => TryRaid(raid),
                _ => false,
            };
            if (!accepted) RejectedCommands++;
        }

        bool TrySpawn(SpawnSquadCommand command)
        {
            if (command.Count < 1 || command.Count > MaxSquadSize || command.Type > UnitType.Builders) return false;
            if (!IsFinite(command.Position) || !IsFinite(command.Facing)) return false;

            var facing = command.Facing.LengthSquared() > 0.0001f ? Vector2.Normalize(command.Facing) : Vector2.UnitY;
            var position = _grid.NearestWalkable(command.Position);
            var unit = _rules[command.Type];
            var squad = new SquadData
            {
                Owner = command.Player,
                Type = command.Type,
                Position = position,
                Destination = position,
                Post = position,
                Facing = facing,
                PostFacing = facing,
                FirstSoldier = _state.SoldierCount,
                SoldierCount = command.Count,
                Alive = command.Count,
            };

            _state.Reserve(_state.SoldierCount + command.Count);
            for (var i = 0; i < command.Count; i++)
            {
                var soldier = squad.FirstSoldier + i;
                var slot = SquadRoute.Slot(position, facing, squad.Formation, i, command.Count, int.MaxValue);
                var jitter = new Vector2(
                    _random.Range(-SpawnJitter, SpawnJitter),
                    _random.Range(-SpawnJitter, SpawnJitter));
                _state.SquadOf[soldier] = _state.Squads.Count;
                _state.Slots[soldier] = slot;
                _state.Positions[soldier] = _grid.NearestWalkable(slot + jitter);
                _state.Health[soldier] = unit.Health;
                _state.Rank[soldier] = i;
                _state.Cooldown[soldier] = _random.Range(0f, unit.AttackSeconds);
                _state.Target[soldier] = -1;
            }
            _state.Squads.Add(squad);
            _state.SoldierCount += command.Count;
            return true;
        }

        bool TryMove(MoveSquadCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || !IsFinite(command.Destination)) return false;
            if (command.Facing.HasValue && !IsFinite(command.Facing.Value)) return false;

            squad.HasArrivalFacing = command.Facing.HasValue && command.Facing.Value.LengthSquared() > 0.0001f;
            if (squad.HasArrivalFacing) squad.ArrivalFacing = Vector2.Normalize(command.Facing.Value);

            SquadRoute.Find(_pathfinder, squad.Position, command.Destination, squad.Formation, squad.Alive,
                squad.Path);
            squad.PathIndex = 0;
            squad.Destination = squad.Path.Count > 0 ? squad.Path[squad.Path.Count - 1] : squad.Position;
            squad.Post = squad.Destination;
            squad.Order = SquadOrder.Move;
            squad.TargetSquad = -1;
            squad.Auto = false;
            squad.TrailCount = 0;
            squad.Trail[squad.TrailCount++] = squad.Position;
            return true;
        }

        bool TryAttack(AttackSquadCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || squad.Type == UnitType.Builders || command.Target.Value < 0 || command.Target.Value >= _state.Squads.Count) return false;
            var target = _state.Squads[command.Target.Value];
            if (target.Alive == 0 || target.Owner.Equals(command.Player)) return false;

            squad.Order = SquadOrder.Attack;
            squad.TargetSquad = command.Target.Value;
            squad.Auto = false;
            squad.Stop();
            _engagement.Think(squad);
            return true;
        }

        bool TryRaze(AttackBuildingCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || squad.Type == UnitType.Builders || command.Building < 0 || command.Building >= _state.Buildings.Count) return false;
            var building = _state.Buildings[command.Building];
            if (building.Health <= 0f || building.Owner.Equals(command.Player)) return false;

            squad.Order = SquadOrder.Raze;
            squad.TargetBuilding = command.Building;
            squad.TargetSquad = -1;
            squad.Auto = false;
            squad.Stop();
            _engagement.Think(squad);
            return true;
        }

        bool TryBuild(BuildCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || squad.Type != UnitType.Builders || command.Building < 0 ||
                command.Building >= _state.Buildings.Count) return false;
            var building = _state.Buildings[command.Building];
            if (building.Health <= 0f || building.Progress >= 1f || !building.Owner.Equals(command.Player))
                return false;

            squad.Order = SquadOrder.Build;
            squad.TargetBuilding = command.Building;
            squad.TargetSquad = -1;
            squad.Auto = false;
            squad.Stop();
            _engagement.Think(squad);
            return true;
        }

        bool TryRaid(AttackWagonCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || squad.Type == UnitType.Builders || command.Wagon < 0 ||
                command.Wagon >= _state.Wagons.Count) return false;
            var wagon = _state.Wagons[command.Wagon];
            if (wagon.Health <= 0f || wagon.Owner.Equals(command.Player)) return false;

            squad.Order = SquadOrder.Raid;
            squad.TargetWagon = command.Wagon;
            squad.TargetSquad = -1;
            squad.Auto = false;
            squad.Stop();
            _engagement.Think(squad);
            return true;
        }

        bool TrySetFormation(SetFormationCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || command.Formation > FormationType.SpearWall) return false;
            if (command.Formation == FormationType.ShieldWall && squad.Type != UnitType.Swordsmen) return false;
            if (command.Formation == FormationType.SpearWall && squad.Type != UnitType.Spearmen) return false;
            squad.Formation = command.Formation;
            return true;
        }

        bool TrySetStance(SetStanceCommand command)
        {
            var squad = OwnedSquad(command.Squad, command.Player);
            if (squad == null || command.Stance > Stance.Hold) return false;
            squad.Stance = command.Stance;
            if (squad.Stance == Stance.Hold && squad.Auto)
            {
                squad.Auto = false;
                squad.Stop();
            }
            return true;
        }

        // Null for a squad that doesn't exist, belongs to someone else or has nobody left.
        SquadData OwnedSquad(SquadId id, PlayerId player)
        {
            if (id.Value < 0 || id.Value >= _state.Squads.Count) return null;
            var squad = _state.Squads[id.Value];
            return squad.Owner.Equals(player) && squad.Alive > 0 ? squad : null;
        }

        static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
    }
}
