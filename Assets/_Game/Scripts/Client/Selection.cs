using System.Collections.Generic;
using RTS.Sim;

namespace RTS.Client
{
    /// <summary>The selected squads and the numbered control groups. Local to one player, not simulation state.</summary>
    public sealed class Selection
    {
        public const int GroupCount = 10;

        readonly List<SquadId> _current = new List<SquadId>();
        readonly List<SquadId>[] _groups = new List<SquadId>[GroupCount];

        public IReadOnlyList<SquadId> Current => _current;

        public bool Contains(SquadId squad) => _current.Contains(squad);

        public void Set(IReadOnlyList<SquadId> squads, bool additive)
        {
            if (!additive) _current.Clear();
            for (var i = 0; i < squads.Count; i++)
                if (!_current.Contains(squads[i])) _current.Add(squads[i]);
        }

        public void Assign(int group) => _groups[group] = new List<SquadId>(_current);

        public void Recall(int group)
        {
            if (_groups[group] == null || _groups[group].Count == 0) return;
            Set(_groups[group], false);
        }
    }
}
