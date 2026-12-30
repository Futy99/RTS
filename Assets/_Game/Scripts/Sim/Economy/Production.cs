using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Income and the barracks' training queues.</summary>
    internal sealed class Production
    {
        const float ExitMetres = 3f;

        readonly SimState _state;
        readonly CombatRules _rules;
        readonly Construction _construction;

        public Production(SimState state, CombatRules rules, Construction construction)
        {
            _state = state;
            _rules = rules;
            _construction = construction;
        }

        public bool TryRecruit(RecruitCommand command)
        {
            if (_state.Winner >= 0 || command.Type > UnitType.Builders) return false;
            if (command.Building < 0 || command.Building >= _state.Buildings.Count) return false;
            var building = _state.Buildings[command.Building];
            var cost = _rules[command.Type].Cost;
            if (!building.Owner.Equals(command.Player) || building.Type != TrainedAt(command.Type) ||
                building.Health <= 0f || building.Progress < 1f ||
                building.Queue.Count >= _rules.Economy.MaxQueue || _state.Supply[command.Player.Value] < cost)
                return false;

            _state.Supply[command.Player.Value] -= cost;
            building.Queue.Add(command.Type);
            if (building.Queue.Count == 1) building.TrainTicksLeft = TrainTicks(command.Type);
            return true;
        }

        /// <summary>Squads that finished training this tick are added to <paramref name="ready"/>.</summary>
        public void Step(float seconds, List<SpawnSquadCommand> ready)
        {
            foreach (var building in _state.Buildings)
            {
                if (building.Health <= 0f) continue;
                if (building.Type == BuildingType.Main)
                    _state.Supply[building.Owner.Value] += _rules.Economy.IncomePerSecond * seconds;
                else if (building.Type == BuildingType.Depot && building.Progress >= 1f &&
                    _construction.InRange(building.Owner, building.Centre, true))
                    _state.Supply[building.Owner.Value] += _rules.Economy.DepotIncomePerSecond * seconds;
                if (building.Progress < 1f || building.Queue.Count == 0 || --building.TrainTicksLeft > 0) continue;

                var type = building.Queue[0];
                building.Queue.RemoveAt(0);
                if (building.Queue.Count > 0) building.TrainTicksLeft = TrainTicks(building.Queue[0]);
                // Out of the side that faces the middle of the map.
                var toward = building.Centre.LengthSquared() > 1f
                    ? Vector2.Normalize(-building.Centre)
                    : Vector2.UnitY;
                var exit = building.Centre + toward * (building.Size * 0.5f + ExitMetres);
                ready.Add(new SpawnSquadCommand(building.Owner, exit, toward, _rules[type].SquadSize, type));
            }
        }

        public static BuildingType TrainedAt(UnitType type) =>
            type == UnitType.Builders ? BuildingType.Main : BuildingType.Barracks;

        int TrainTicks(UnitType type) => Math.Max(1, (int)(_rules[type].TrainSeconds * Simulation.TicksPerSecond));
    }
}
