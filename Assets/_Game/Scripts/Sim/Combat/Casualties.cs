namespace RTS.Sim
{
    /// <summary>
    /// Applies the tick's damage in one go, so who struck first doesn't matter. The dead keep their array row;
    /// the living close ranks.
    /// </summary>
    internal sealed class Casualties
    {
        readonly SimState _state;

        public Casualties(SimState state) => _state = state;

        public void Resolve()
        {
            foreach (var (victim, amount) in _state.Damage)
            {
                if (_state.Health[victim] <= 0f) continue;
                _state.Health[victim] -= amount;
                if (_state.Health[victim] <= 0f) Die(victim);
            }
            _state.Damage.Clear();
        }

        void Die(int soldier)
        {
            var squad = _state.Squads[_state.SquadOf[soldier]];
            _state.Health[soldier] = 0f;
            _state.Target[soldier] = -1;
            squad.Alive--;

            // The last in line steps into the gap.
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
            {
                if (_state.Health[i] <= 0f || _state.Rank[i] != squad.Alive) continue;
                _state.Rank[i] = _state.Rank[soldier];
                break;
            }

            var position = _state.Positions[soldier];
            _state.Events.Add(new SimEvent(SimEventType.Died, soldier, position, position));
            if (squad.Alive > 0) return;
            squad.Stop();
            squad.Order = SquadOrder.None;
            squad.TargetSquad = -1;
        }
    }
}
