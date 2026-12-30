using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class CrossingTests
    {
        static readonly PlayerId Blue = new PlayerId(0);
        static readonly PlayerId Red = new PlayerId(1);

        static Simulation Spawn(MapDefinition map, uint seed, params (PlayerId owner, float x, float y)[] squads) =>
            Spawn(map, seed, null, squads);

        static Simulation Spawn(MapDefinition map, uint seed, CombatRules rules,
            params (PlayerId owner, float x, float y)[] squads)
        {
            var sim = new Simulation(seed, map, rules);
            foreach (var (owner, x, y) in squads)
                sim.Enqueue(new SpawnSquadCommand(owner, new Vector2(x, y), new Vector2(x < 0 ? 1 : -1, 0), 20));
            sim.Step();
            return sim;
        }

        static void Run(Simulation sim, NavGrid grid, int ticks)
        {
            for (var t = 0; t < ticks; t++)
            {
                sim.Step();
                for (var i = 0; i < sim.SoldierCount; i++)
                    if (!grid.IsWalkable(sim.SoldierPosition(i)))
                        Assert.Fail($"soldier {i} in a blocked cell at {sim.SoldierPosition(i)}, tick {sim.Tick}");
            }
        }

        static void AssertInFormation(Simulation sim, uint seed)
        {
            for (var i = 0; i < sim.SoldierCount; i++)
                Assert.Less(Vector2.Distance(sim.SoldierPosition(i), sim.SlotPosition(i)), 3f, $"seed {seed} soldier {i}");
        }

        [Test]
        public void Bridge_TwoFriendlySquadsCross_NoneStuckAfter30s()
        {
            var map = TestMaps.Divided(48, 32, 8, 6);
            var grid = new NavGrid(map);
            for (uint seed = 1; seed <= 20; seed++)
            {
                var sim = Spawn(map, seed, (Blue, -15, 0), (Blue, 15, 0));
                sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(15, 0)));
                sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(1), new Vector2(-15, 0)));
                Run(sim, grid, 30 * Simulation.TicksPerSecond);
                Assert.Less(Vector2.Distance(sim.Squad(0).Position, new Vector2(15, 0)), 0.5f, $"seed {seed}");
                Assert.Less(Vector2.Distance(sim.Squad(1).Position, new Vector2(-15, 0)), 0.5f, $"seed {seed}");
                AssertInFormation(sim, seed);
            }
        }

        static float WidthAcross(Simulation sim)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (var i = 0; i < sim.SoldierCount; i++)
            {
                var y = sim.SlotPosition(i).Y;
                if (y < min) min = y;
                if (y > max) max = y;
            }
            return max - min;
        }

        [Test]
        public void Gap_WideSquad_NarrowsAndReforms()
        {
            var map = TestMaps.Divided(48, 32, 8, 4);
            var grid = new NavGrid(map);
            var sim = Spawn(map, 3, (Blue, -15, 0));
            var open = WidthAcross(sim);
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(15, 0)));
            var narrowest = float.MaxValue;
            for (var t = 0; t < 600; t++)
            {
                Run(sim, grid, 1);
                if (System.Math.Abs(sim.Squad(0).Position.X) < 2) narrowest = System.Math.Min(narrowest, WidthAcross(sim));
            }
            Assert.Less(narrowest, 4f);
            Assert.AreEqual(open, WidthAcross(sim), 0.01f);
            AssertInFormation(sim, 3);
        }

        [Test]
        public void EnemySquads_Block()
        {
            var sim = Spawn(MapDefinition.Open(64, 64), 1, Battle.Harmless(), (Blue, -10, 0), (Red, 10, 0));
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(10, 0)));
            sim.Enqueue(new MoveSquadCommand(Red, new SquadId(1), new Vector2(-10, 0)));
            for (var i = 0; i < 400; i++) sim.Step();
            Assert.Less(sim.Squad(0).Position.X, sim.Squad(1).Position.X);
            for (var a = 0; a < 20; a++)
            for (var b = 20; b < 40; b++)
                Assert.Greater(Vector2.Distance(sim.SoldierPosition(a), sim.SoldierPosition(b)), 0.5f);
        }

        [Test]
        public void FriendlySquads_SlowWhilePassing()
        {
            var alone = Spawn(MapDefinition.Open(64, 64), 1, (Blue, -10, 0));
            var passing = Spawn(MapDefinition.Open(64, 64), 1, (Blue, -10, 0), (Blue, 0, 0));
            foreach (var sim in new[] { alone, passing })
            {
                sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(15, 0)));
                for (var i = 0; i < 80; i++) sim.Step();
            }
            Assert.Less(passing.Squad(0).Position.X, alone.Squad(0).Position.X - 1f);
        }

        [Test]
        public void Move_IntoWater_StopsAtShore()
        {
            var map = TestMaps.Divided(40, 20, 8, 0);
            var sim = Spawn(map, 1, (Blue, -12, 0));
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(0, 0)));
            Run(sim, new NavGrid(map), 300);
            Assert.Less(sim.Squad(0).Position.X, -3.9f);
            Assert.AreEqual(sim.Squad(0).Destination, sim.Squad(0).Position);
        }
    }
}
