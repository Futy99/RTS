using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>
    /// Who holds the zones: soldiers standing in one, with no enemy there, take it over time. Each owned zone
    /// takes Victory Points from the other players, and a player without any has lost.
    /// </summary>
    internal sealed class Territory
    {
        readonly SimState _state;
        readonly CombatRules _rules;
        readonly IReadOnlyList<ZoneDefinition> _zones;

        public Territory(SimState state, CombatRules rules, IReadOnlyList<ZoneDefinition> zones)
        {
            _state = state;
            _rules = rules;
            _zones = zones;
            for (var i = 0; i < zones.Count; i++) state.Zones.Add(new ZoneData());
        }

        public int CaptureTicks => Ticks(_rules.Territory.CaptureSeconds);

        public void Step()
        {
            if (_state.Winner >= 0) return;
            for (var i = 0; i < _zones.Count; i++)
                Capture(_state.Zones[i], _zones[i]);
            Drain();
            FindWinner();
        }

        // Players are those who have had a main building.
        void Drain()
        {
            var perPoint = Ticks(_rules.Territory.DrainSeconds);
            foreach (var zone in _state.Zones)
            {
                if (zone.Owner < 0) continue;
                for (var player = 0; player < _state.HasHadMain.Length; player++)
                {
                    if (player == zone.Owner || !_state.HasHadMain[player] || ++_state.Drain[player] < perPoint) continue;
                    _state.Drain[player] -= perPoint;
                    if (_state.Points[player] > 0) _state.Points[player]--;
                }
            }
        }

        // The one player with points left wins. If all run out together, the one with most zones does.
        void FindWinner()
        {
            int players = 0, standing = 0, survivor = -1, best = -1, most = 0;
            var tied = false;
            for (var player = 0; player < _state.HasHadMain.Length; player++)
            {
                if (!_state.HasHadMain[player]) continue;
                players++;
                if (_state.Points[player] > 0)
                {
                    standing++;
                    survivor = player;
                }
                var owned = 0;
                foreach (var zone in _state.Zones)
                    if (zone.Owner == player) owned++;
                if (owned > most)
                {
                    most = owned;
                    best = player;
                    tied = false;
                }
                else if (owned == most)
                {
                    tied = true;
                }
            }
            if (players < 2 || standing == players) return;
            if (standing == 1) _state.Winner = survivor;
            else if (standing == 0 && !tied) _state.Winner = best;
        }

        static int Ticks(float seconds) => Math.Max(1, (int)Math.Round(seconds * Simulation.TicksPerSecond));

        void Capture(ZoneData zone, ZoneDefinition definition)
        {
            var side = Presence(definition, out var several);
            zone.Contested = several;
            if (several) return;

            if (side >= 0 && side != zone.Owner && (zone.Capturer < 0 || zone.Capturer == side))
            {
                zone.Capturer = side;
                if (++zone.Progress < CaptureTicks) return;
                // An owned zone is only neutralised; taking it is a second round.
                zone.Owner = zone.Owner < 0 ? side : -1;
                zone.Progress = 0;
                zone.Capturer = -1;
            }
            else if (zone.Progress > 0 && --zone.Progress == 0)
            {
                zone.Capturer = -1;
            }
        }

        // The one player with soldiers inside, or -1; builders don't count.
        int Presence(ZoneDefinition zone, out bool several)
        {
            several = false;
            var side = -1;
            var reach = zone.Radius * zone.Radius;
            for (var i = 0; i < _state.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f ||
                    Vector2.DistanceSquared(_state.Positions[i], zone.Centre) > reach) continue;
                var squad = _state.Squads[_state.SquadOf[i]];
                if (squad.Type == UnitType.Builders || squad.Owner.Value == side) continue;
                if (side >= 0)
                {
                    several = true;
                    return -1;
                }
                side = squad.Owner.Value;
            }
            return side;
        }
    }
}
