using System;

namespace RTS.Sim
{
    /// <summary>
    /// Trade wagons: each drives from the map edge to its building, pays its load there and drives back for more.
    /// Nothing stops or blocks them.
    /// </summary>
    internal sealed class Trade
    {
        readonly SimState _state;
        readonly CombatRules _rules;

        public Trade(SimState state, CombatRules rules)
        {
            _state = state;
            _rules = rules;
        }

        public bool CanBuy(PlayerId player, int index)
        {
            if (_state.Winner >= 0 || index < 0 || index >= _state.Buildings.Count) return false;
            var building = _state.Buildings[index];
            // Only main buildings and outposts have roads.
            if (!building.Owner.Equals(player) || building.Road == null || building.Health <= 0f ||
                building.Progress < 1f || _state.Supply[player.Value] < _rules.Economy.WagonCost) return false;

            var working = 0;
            foreach (var wagon in _state.Wagons)
                if (wagon.Building == index && wagon.Health > 0f) working++;
            return working < _rules.Economy.MaxWagons;
        }

        public bool TryBuy(PlayerId player, int index)
        {
            if (!CanBuy(player, index)) return false;
            _state.Supply[player.Value] -= _rules.Economy.WagonCost;
            var wagon = new WagonData
            {
                Owner = player,
                Building = index,
                Road = _state.Buildings[index].Road,
                Health = _rules.Economy.WagonHealth,
            };
            wagon.Place();
            _state.Wagons.Add(wagon);
            return true;
        }

        public void Step(float seconds)
        {
            foreach (var (index, amount) in _state.WagonDamage)
                _state.Wagons[index].Health = Math.Max(0f, _state.Wagons[index].Health - amount);
            _state.WagonDamage.Clear();

            var economy = _rules.Economy;
            foreach (var wagon in _state.Wagons)
            {
                if (wagon.Health <= 0f) continue;
                var length = wagon.Length;
                var step = economy.WagonSpeed * seconds;
                wagon.Travelled += wagon.Returning ? -step : step;
                if (!wagon.Returning && wagon.Travelled >= length)
                {
                    // Longer roads carry more, so every wagon earns about the same per minute.
                    _state.Supply[wagon.Owner.Value] +=
                        economy.WagonIncomePerSecond * 2f * length / economy.WagonSpeed;
                    wagon.Travelled = 2f * length - wagon.Travelled;
                    wagon.Returning = true;
                }
                else if (wagon.Returning && wagon.Travelled <= 0f)
                {
                    wagon.Travelled = -wagon.Travelled;
                    wagon.Returning = false;
                }
                wagon.Place();
            }
        }

        /// <summary>The wagons of a destroyed building are lost with it.</summary>
        public void Lose(int building)
        {
            foreach (var wagon in _state.Wagons)
                if (wagon.Building == building)
                    wagon.Health = 0f;
        }
    }
}
