using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class FormationTests
    {
        [TestCase(FormationType.Line)]
        [TestCase(FormationType.Loose)]
        [TestCase(FormationType.Wedge)]
        [TestCase(FormationType.Square)]
        public void Slot_NoTwoSoldiersShare(FormationType type)
        {
            for (var count = 1; count <= 60; count++)
            {
                var seen = new HashSet<Vector2>();
                for (var i = 0; i < count; i++)
                    Assert.IsTrue(seen.Add(Formation.Slot(type, i, count, 100, 1.2f)), $"{type} {count} {i}");
            }
        }

        [TestCase(FormationType.Line)]
        [TestCase(FormationType.Loose)]
        [TestCase(FormationType.Wedge)]
        [TestCase(FormationType.Square)]
        public void Slot_RespectsMaxColumns(FormationType type)
        {
            var limit = 2 * Formation.Spacing(type, 1.2f) + 0.001f; // three columns
            float min = 0, max = 0;
            for (var i = 0; i < 40; i++)
            {
                var x = Formation.Slot(type, i, 40, 3, 1.2f).X;
                if (x < min) min = x;
                if (x > max) max = x;
            }
            Assert.LessOrEqual(max - min, limit);
        }

        [Test]
        public void Move_ArrivesWithOrderedFacing()
        {
            var sim = new Simulation(1);
            var blue = new PlayerId(0);
            sim.Enqueue(new SpawnSquadCommand(blue, Vector2.Zero, Vector2.UnitY, 20));
            sim.Step();
            sim.Enqueue(new MoveSquadCommand(blue, new SquadId(0), new Vector2(10, 0), -Vector2.UnitY));
            for (var i = 0; i < 200; i++) sim.Step();
            Assert.AreEqual(-Vector2.UnitY, sim.Squad(0).Facing);
        }

        [Test]
        public void SetFormation_UnknownValue_Rejected()
        {
            var sim = new Simulation(1);
            var blue = new PlayerId(0);
            sim.Enqueue(new SpawnSquadCommand(blue, Vector2.Zero, Vector2.UnitY, 20));
            sim.Enqueue(new SetFormationCommand(blue, new SquadId(0), (FormationType)99));
            sim.Step();
            Assert.AreEqual(1, sim.RejectedCommands);
            Assert.AreEqual(FormationType.Line, sim.Squad(0).Formation);
        }
    }
}
