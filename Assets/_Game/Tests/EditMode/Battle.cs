using System.Numerics;
using RTS.Sim;

namespace RTS.Tests
{
    /// <summary>Sets up and runs small headless fights.</summary>
    sealed class Battle
    {
        public static readonly PlayerId Blue = new PlayerId(0);
        public static readonly PlayerId Red = new PlayerId(1);

        public readonly Simulation Sim;

        public Battle(CombatRules rules = null, MapDefinition map = null, uint seed = 1) =>
            Sim = new Simulation(seed, map ?? MapDefinition.Open(128, 128), rules);

        public SquadId Spawn(PlayerId owner, UnitType type, float x, float y, int count = 20, float? facingX = null)
        {
            var facing = new Vector2(facingX ?? (owner.Equals(Blue) ? 1f : -1f), 0f);
            Sim.Enqueue(new SpawnSquadCommand(owner, new Vector2(x, y), facing, count, type));
            Sim.Step();
            return new SquadId(Sim.SquadCount - 1);
        }

        public SquadState this[SquadId id] => Sim.Squad(id.Value);

        public void Run(float seconds)
        {
            for (var i = 0; i < (int)(seconds * Simulation.TicksPerSecond); i++) Sim.Step();
        }

        public void Move(SquadId id, float x, float y) =>
            Sim.Enqueue(new MoveSquadCommand(this[id].Owner, id, new Vector2(x, y)));

        public void Attack(SquadId id, SquadId target) =>
            Sim.Enqueue(new AttackSquadCommand(this[id].Owner, id, target));

        public void Stance(SquadId id, Stance stance) =>
            Sim.Enqueue(new SetStanceCommand(this[id].Owner, id, stance));

        public void Formation(SquadId id, FormationType formation) =>
            Sim.Enqueue(new SetFormationCommand(this[id].Owner, id, formation));

        public float Health(SquadId id)
        {
            var squad = this[id];
            var total = 0f;
            for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                if (Sim.Alive(i)) total += Sim.Health(i);
            return total;
        }

        /// <summary>Rules where nothing does damage, to test movement around enemies.</summary>
        public static CombatRules Harmless()
        {
            var rules = new CombatRules();
            foreach (var unit in rules.Units)
            {
                unit.Damage = 0f;
                unit.ArrowDamage = 0f;
            }
            return rules;
        }
    }
}
