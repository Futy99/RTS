using System.Numerics;

namespace RTS.Sim
{
    /// <summary>Soldiers with nobody to fight hit enemy buildings in reach. Also applies building damage.</summary>
    internal sealed class Siege
    {
        readonly SimState _state;
        readonly CombatRules _rules;
        readonly Construction _construction;

        public Siege(SimState state, CombatRules rules, Construction construction)
        {
            _state = state;
            _rules = rules;
            _construction = construction;
        }

        public void Step()
        {
            if (_state.Buildings.Count == 0) return;
            for (var i = 0; i < _state.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f || _state.Cooldown[i] > 0f || _state.Target[i] >= 0) continue;
                var squad = _state.Squads[_state.SquadOf[i]];
                if (squad.Type == UnitType.Builders) continue;
                if (squad.Order == SquadOrder.Move && squad.Moving && !squad.Blocked) continue;

                var unit = _rules[squad.Type];
                var position = _state.Positions[i];
                foreach (var building in _state.Buildings)
                {
                    if (building.Health <= 0f || building.Owner.Equals(squad.Owner)) continue;
                    var point = building.Closest(position);
                    if (Vector2.DistanceSquared(position, point) > unit.Reach * unit.Reach) continue;
                    _state.Cooldown[i] = unit.AttackSeconds;
                    _state.Events.Add(new SimEvent(SimEventType.Strike, i, position, point));
                    _state.BuildingDamage.Add((building, unit.Damage * unit.BuildingDamage));
                    break;
                }
            }
        }

        public void Resolve()
        {
            foreach (var (building, amount) in _state.BuildingDamage)
            {
                if (building.Health <= 0f) continue;
                building.Health -= amount;
                if (building.Health <= 0f) _construction.Destroy(_state.Buildings.IndexOf(building));
            }
            _state.BuildingDamage.Clear();
            if (_state.Winner < 0) FindWinner();
        }

        // Won when one player still has a main building and at least one other has lost theirs.
        void FindWinner()
        {
            var standing = -1;
            var count = 0;
            var lost = false;
            for (var player = 0; player < _state.HasHadMain.Length; player++)
            {
                if (!_state.HasHadMain[player]) continue;
                if (HasMain(player))
                {
                    standing = player;
                    count++;
                }
                else
                {
                    lost = true;
                }
            }
            if (lost && count == 1) _state.Winner = standing;
        }

        bool HasMain(int player)
        {
            foreach (var building in _state.Buildings)
                if (building.Type == BuildingType.Main && building.Health > 0f && building.Owner.Value == player)
                    return true;
            return false;
        }
    }
}
