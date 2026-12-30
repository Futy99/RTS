using System;
using RTS.Sim;

namespace RTS.AI
{
    /// <summary>
    /// A stand-in opponent until the skirmish AI: after a pause, every squad attacks the enemy it suits best. It
    /// only reads the world view and issues commands, like a player.
    /// </summary>
    public sealed class SimpleOpponent
    {
        public const float GraceSeconds = 8f;
        const int ThinkTicks = 2 * Simulation.TicksPerSecond;
        const float PreferenceMetres = 15f;

        readonly PlayerId _player;
        int _nextThink = (int)(GraceSeconds * Simulation.TicksPerSecond);
        int _firstTick = -1;

        public SimpleOpponent(PlayerId player) => _player = player;

        public void Think(IWorldView world, Action<Command> issue)
        {
            if (_firstTick < 0) _firstTick = world.Tick;
            if (world.Tick - _firstTick < _nextThink) return;
            _nextThink += ThinkTicks;

            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(_player) || squad.Alive == 0 || squad.Fighting) continue;

                var best = -1;
                var bestScore = float.MaxValue;
                for (var t = 0; t < world.SquadCount; t++)
                {
                    var enemy = world.Squad(t);
                    if (enemy.Owner.Equals(_player) || enemy.Alive == 0) continue;
                    var score = System.Numerics.Vector2.Distance(squad.Position, enemy.Position);
                    if (Counters(squad.Type, enemy.Type)) score -= PreferenceMetres;
                    if (Counters(enemy.Type, squad.Type)) score += PreferenceMetres;
                    if (score >= bestScore) continue;
                    best = t;
                    bestScore = score;
                }
                if (best >= 0 && best != squad.Target)
                    issue(new AttackSquadCommand(_player, squad.Id, new SquadId(best)));
            }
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
