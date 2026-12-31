using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Puts buildings on the map, takes them off again, and keeps the navigation grid in step.</summary>
    internal sealed class Construction
    {
        const float WorkMetres = 3f;

        readonly SimState _state;
        readonly CombatRules _rules;
        readonly NavGrid _grid;
        readonly Pathfinder _pathfinder;
        readonly Roads _roads;
        readonly Trade _trade;
        readonly IReadOnlyList<Vector2> _sites;
        readonly IReadOnlyList<ZoneDefinition> _zones;

        public Construction(SimState state, CombatRules rules, NavGrid grid, Pathfinder pathfinder, Roads roads,
            IReadOnlyList<Vector2> sites, Trade trade,
            IReadOnlyList<ZoneDefinition> zones)
        {
            _state = state;
            _rules = rules;
            _grid = grid;
            _pathfinder = pathfinder;
            _roads = roads;
            _trade = trade;
            _sites = sites;
            _zones = zones;
        }

        public bool CanPlace(PlayerId player, BuildingType type, Vector2 position)
        {
            if (type == BuildingType.Main || type > BuildingType.Depot || _state.Winner >= 0) return false;
            if (type == BuildingType.Depot ? !SnapToSite(ref position) : CoversSite(type, position)) return false;
            var definition = _rules.Economy[type];
            if (_state.Supply[player.Value] < definition.Cost) return false;
            Footprint(definition.Size, position, out var x, out var y, out var centre);
            if (CoversZone(definition.Size, centre)) return false;
            // A free metre all round, so buildings can't be joined into walls.
            // Outposts go anywhere the enemy isn't; everything else needs your own range too.
            return !InRange(player, centre, false) &&
                (type == BuildingType.Outpost || InRange(player, centre, true)) && IsFree(x - 1, y - 1, definition.Size + 2) &&
                !_roads.Covers(x, y, definition.Size) && !SoldierInside(centre, definition.Size * 0.5f + 0.5f);
        }

        public bool TryPlace(PlayerId player, BuildingType type, Vector2 position)
        {
            if (!CanPlace(player, type, position)) return false;
            var definition = _rules.Economy[type];
            _state.Supply[player.Value] -= definition.Cost;
            if (type == BuildingType.Depot) SnapToSite(ref position);
            Add(player, type, position, false);
            return true;
        }

        /// <summary>A finished, free building for setting a match up.</summary>
        public bool TrySpawn(PlayerId player, BuildingType type, Vector2 position)
        {
            if (type > BuildingType.Depot) return false;
            var size = _rules.Economy[type].Size;
            Footprint(size, position, out var x, out var y, out _);
            if (!IsFree(x, y, size)) return false;
            Add(player, type, position, true);
            if (type == BuildingType.Main && !_state.HasHadMain[player.Value])
            {
                _state.HasHadMain[player.Value] = true;
                _state.Supply[player.Value] += _rules.Economy.StartingSupply;
            }
            return true;
        }

        /// <summary>Crews standing at their building raise it.</summary>
        public void Work(float seconds)
        {
            foreach (var squad in _state.Squads)
            {
                if (squad.Order != SquadOrder.Build || squad.Alive == 0 || squad.Moving) continue;
                var building = _state.Buildings[squad.TargetBuilding];
                if (building.Health <= 0f || building.Progress >= 1f ||
                    Vector2.DistanceSquared(squad.Position, building.Closest(squad.Position)) >
                    WorkMetres * WorkMetres) continue;

                var definition = _rules.Economy[building.Type];
                var crew = (float)squad.Alive / _rules[squad.Type].SquadSize;
                var gained = Math.Min(crew * seconds / definition.BuildSeconds, 1f - building.Progress);
                building.Progress += gained;
                // Added, not set, so damage taken during construction stays.
                building.Health = Math.Min(definition.Health, building.Health + (definition.Health - 1f) * gained);
                if (building.Progress >= 1f) _roads.Connect(_state, building);
            }
        }

        public void Destroy(int index)
        {
            var building = _state.Buildings[index];
            building.Health = 0f;
            building.Queue.Clear();
            _trade.Lose(index);
            _grid.SetOccupied(building.CellX, building.CellY, building.Size, false);
        }

        void Add(PlayerId player, BuildingType type, Vector2 position, bool built)
        {
            var definition = _rules.Economy[type];
            Footprint(definition.Size, position, out var x, out var y, out var centre);
            var building = new BuildingData
            {
                Owner = player,
                Type = type,
                Centre = centre,
                CellX = x,
                CellY = y,
                Size = definition.Size,
                // A foundation is next to nothing until someone works on it.
                Health = built ? definition.Health : 1f,
                Progress = built ? 1f : 0f,
            };
            _state.Buildings.Add(building);
            _grid.SetOccupied(x, y, definition.Size, true);
            if (built) _roads.Connect(_state, building);
            Reroute();
        }

        // The new footprint may cover a squad's post or cross a marching squad's path.
        void Reroute()
        {
            foreach (var squad in _state.Squads)
            {
                squad.Post = _grid.NearestWalkable(squad.Post);
                squad.Destination = _grid.NearestWalkable(squad.Destination);
                if (!squad.Moving) continue;
                var goal = _grid.NearestWalkable(squad.Path[squad.Path.Count - 1]);
                SquadRoute.Find(_pathfinder, squad.Position, goal, squad.Formation, squad.Alive, squad.Path);
                squad.PathIndex = 0;
            }
        }

        // The cell-aligned square closest to the position.
        void Footprint(int size, Vector2 position, out int x, out int y, out Vector2 centre)
        {
            x = (int)Math.Round(position.X + _grid.Width * 0.5f - size * 0.5f);
            y = (int)Math.Round(position.Y + _grid.Height * 0.5f - size * 0.5f);
            centre = new Vector2(x + size * 0.5f - _grid.Width * 0.5f, y + size * 0.5f - _grid.Height * 0.5f);
        }

        bool IsFree(int x, int y, int size)
        {
            for (var cy = y; cy < y + size; cy++)
            for (var cx = x; cx < x + size; cx++)
                if (!_grid.IsWalkableCell(cx, cy)) return false;
            return true;
        }

        /// <summary>Inside a range circle of the player's own buildings, or of anyone else's.</summary>
        public bool InRange(PlayerId player, Vector2 point, bool own)
        {
            foreach (var building in _state.Buildings)
            {
                var radius = _rules.Economy.RadiusOf(building.Type);
                if (radius > 0f && building.Health > 0f && building.Progress >= 1f &&
                    building.Owner.Equals(player) == own &&
                    Vector2.DistanceSquared(building.Centre, point) <= radius * radius)
                    return true;
            }
            return false;
        }

        // Moves the position onto the resource site next to it, if there is one.
        bool SnapToSite(ref Vector2 position)
        {
            foreach (var site in _sites)
            {
                if (Vector2.DistanceSquared(site, position) >
                    EconomyRules.SiteSnapMetres * EconomyRules.SiteSnapMetres) continue;
                position = site;
                return true;
            }
            return false;
        }

        // Touching a zone's edge is allowed: depot sites sit right against one.
        bool CoversZone(int size, Vector2 centre)
        {
            var half = new Vector2(size * 0.5f);
            foreach (var zone in _zones)
            {
                var closest = Vector2.Clamp(zone.Centre, centre - half, centre + half);
                if (Vector2.DistanceSquared(closest, zone.Centre) < zone.Radius * zone.Radius) return true;
            }
            return false;
        }

        // Would leave no room for a depot and the free metre around it.
        bool CoversSite(BuildingType type, Vector2 position)
        {
            var size = _rules.Economy[type].Size;
            Footprint(size, position, out _, out _, out var centre);
            var reach = (size + _rules.Economy[BuildingType.Depot].Size) * 0.5f + 1f;
            foreach (var site in _sites)
                if (Math.Abs(site.X - centre.X) < reach && Math.Abs(site.Y - centre.Y) < reach) return true;
            return false;
        }

        bool SoldierInside(Vector2 centre, float half)
        {
            for (var i = 0; i < _state.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f) continue;
                var offset = _state.Positions[i] - centre;
                if (Math.Abs(offset.X) < half && Math.Abs(offset.Y) < half) return true;
            }
            return false;
        }
    }
}
