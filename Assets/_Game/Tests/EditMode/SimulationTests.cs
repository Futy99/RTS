using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class SimulationTests
    {
        static readonly PlayerId Blue = new PlayerId(0);
        static readonly PlayerId Red = new PlayerId(1);

        static Simulation WithSquad(uint seed = 1)
        {
            var sim = new Simulation(seed);
            sim.Enqueue(new SpawnSquadCommand(Blue, Vector2.Zero, Vector2.UnitY, 20));
            sim.Step();
            return sim;
        }

        [Test]
        public void Step_TenThousandTicks_Runs()
        {
            var sim = WithSquad();
            for (var i = 0; i < 10000; i++) sim.Step();
            Assert.AreEqual(10001, sim.Tick);
            Assert.AreEqual(20, sim.SoldierCount);
        }

        static ulong Run(uint seed)
        {
            var sim = WithSquad(seed);
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(15, 7)));
            for (var i = 0; i < 100; i++) sim.Step();
            return sim.StateHash();
        }

        [Test] public void StateHash_SameSeedAndCommands_Equal() => Assert.AreEqual(Run(42), Run(42));
        [Test] public void StateHash_DifferentSeed_Differs() => Assert.AreNotEqual(Run(1), Run(2));

        [Test]
        public void Replay_FromCommandLog_MatchesOriginal()
        {
            var original = WithSquad(9);
            for (var i = 0; i < 10; i++) original.Step();
            original.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(3, 4)));
            for (var i = 0; i < 10; i++) original.Step();

            var replay = new Simulation(9);
            var next = 0;
            while (replay.Tick < original.Tick)
            {
                while (next < original.CommandLog.Count && original.CommandLog[next].Tick == replay.Tick)
                    replay.Enqueue(CommandSerializer.Deserialize(original.CommandLog[next++].Data));
                replay.Step();
            }
            Assert.AreEqual(original.StateHash(), replay.StateHash());
        }

        [Test]
        public void Move_ReachesDestination()
        {
            var sim = WithSquad();
            var target = new Vector2(10, 5);
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), target));
            for (var i = 0; i < 400; i++) sim.Step();
            Assert.Less(Vector2.Distance(sim.Squad(0).Position, target), 0.1f);
            var centre = Vector2.Zero;
            for (var i = 0; i < sim.SoldierCount; i++) centre += sim.SoldierPosition(i);
            Assert.Less(Vector2.Distance(centre / sim.SoldierCount, target), 1f);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Move_NonFiniteDestination_Rejected(float bad)
        {
            var sim = WithSquad();
            var before = sim.Squad(0).Destination;
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), new Vector2(bad, 0)));
            sim.Step();
            Assert.AreEqual(1, sim.RejectedCommands);
            Assert.AreEqual(before, sim.Squad(0).Destination);
        }

        [TestCase(1, 0)]
        [TestCase(0, 5)]
        [TestCase(0, -1)]
        public void Move_WrongOwnerOrMissingSquad_Rejected(byte player, int squad)
        {
            var sim = WithSquad();
            sim.Enqueue(new MoveSquadCommand(new PlayerId(player), new SquadId(squad), Vector2.One));
            sim.Step();
            Assert.AreEqual(1, sim.RejectedCommands);
        }

        [Test]
        public void Move_ToCurrentPosition_KeepsFacingWithoutNaN()
        {
            var sim = WithSquad();
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(0), Vector2.Zero));
            sim.Step();
            Assert.AreEqual(Vector2.UnitY, sim.Squad(0).Facing);
            Assert.IsFalse(float.IsNaN(sim.SoldierPosition(0).X));
        }

        [TestCase(0)]
        [TestCase(-3)]
        [TestCase(100000)]
        public void Spawn_CountOutOfRange_Rejected(int count)
        {
            var sim = new Simulation(1);
            sim.Enqueue(new SpawnSquadCommand(Red, Vector2.Zero, Vector2.UnitY, count));
            sim.Step();
            Assert.AreEqual(1, sim.RejectedCommands);
            Assert.AreEqual(0, sim.SquadCount);
        }
    }
}
