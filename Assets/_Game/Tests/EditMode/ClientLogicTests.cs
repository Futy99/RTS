using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RTS.Client;
using RTS.Sim;

namespace RTS.Tests
{
    public class ClientLogicTests
    {
        [Test]
        public void Recall_EmptyGroup_KeepsSelection()
        {
            var selection = new Selection();
            selection.Set(new[] { new SquadId(2) }, false);
            selection.Recall(5);
            Assert.AreEqual(1, selection.Current.Count);
        }

        [Test]
        public void Recall_AssignedGroup_ReplacesSelection()
        {
            var selection = new Selection();
            selection.Set(new[] { new SquadId(2), new SquadId(3) }, false);
            selection.Assign(1);
            selection.Set(new[] { new SquadId(7) }, false);
            selection.Recall(1);
            CollectionAssert.AreEqual(new[] { new SquadId(2), new SquadId(3) }, selection.Current);
        }

        [Test]
        public void Destinations_SingleSquad_IsTarget()
        {
            var result = new List<Vector2>();
            OrderLayout.Destinations(new Vector2(3, 4), Vector2.UnitY, new[] { 8f }, result);
            Assert.AreEqual(new Vector2(3, 4), result[0]);
        }

        [Test]
        public void Destinations_SquadsDoNotOverlap()
        {
            var widths = new[] { 8f, 4f, 10f };
            var result = new List<Vector2>();
            OrderLayout.Destinations(Vector2.Zero, Vector2.UnitY, widths, result);
            for (var i = 1; i < result.Count; i++)
                Assert.Greater(result[i].X - result[i - 1].X, (widths[i] + widths[i - 1]) / 2);
        }
    }
}
