using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Who holds the zones: soldiers standing in one, with no enemy there, take it over time.</summary>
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
            for (var i = 0; i < _zones.Count; i++)
                Capture(_state.Zones[i], _zones[i]);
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
