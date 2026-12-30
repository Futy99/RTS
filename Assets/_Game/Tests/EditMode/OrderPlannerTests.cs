using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RTS.Client;
using RTS.Sim;

namespace RTS.Tests
{
    public class OrderPlannerTests
    {
        static readonly PlayerId Player = new PlayerId(0);

        readonly List<PlannedMove> _moves = new List<PlannedMove>();
        readonly List<Vector2> _ghosts = new List<Vector2>();
        readonly List<PreviewArrow> _arrows = new List<PreviewArrow>();

        // Previews an order, then issues it and checks the soldiers' slots end up on the ghosts.
        void AssertPreviewMatches(MapDefinition map, int squads, Vector2 target, Vector2? toward)
        {
            var simulation = new Simulation(1, map);
            var selection = new List<SquadId>();
            for (var i = 0; i < squads; i++)
            {
                simulation.Enqueue(new SpawnSquadCommand(Player, new Vector2(-20f, i * 12f), Vector2.UnitY, 20));
                selection.Add(new SquadId(i));
            }
            simulation.Step();

            var planner = new OrderPlanner(new NavGrid(map));
            planner.Plan(simulation, selection, target, toward, _moves);
            planner.Preview(simulation, _moves, _ghosts, _arrows);
            foreach (var move in _moves)
                simulation.Enqueue(new MoveSquadCommand(Player, move.Squad, move.Destination, move.Facing));
            for (var i = 0; i < 1200; i++) simulation.Step();

            Assert.AreEqual(squads * 20, _ghosts.Count);
            Assert.AreEqual(squads, _arrows.Count);
            var ghost = 0;
            foreach (var move in _moves)
            {
                var squad = simulation.Squad(move.Squad.Value);
                for (var i = 0; i < squad.SoldierCount; i++, ghost++)
                    Assert.Less(Vector2.Distance(_ghosts[ghost], simulation.SlotPosition(squad.FirstSoldier + i)), 0.1f,
                        $"squad {move.Squad.Value} soldier {i}");
                Assert.Greater(Vector2.Dot(_arrows[_moves.IndexOf(move)].Direction, squad.Facing), 0.99f);
            }
        }

        [Test]
        public void Preview_PlainClick_MatchesArrival() =>
            AssertPreviewMatches(MapDefinition.Open(96, 96), 1, new Vector2(15f, 10f), null);

        [Test]
        public void Preview_Drag_MatchesArrival() =>
            AssertPreviewMatches(MapDefinition.Open(96, 96), 1, new Vector2(15f, 10f), new Vector2(15f, 4f));

        [Test]
        public void Preview_SeveralSquads_MatchesArrival() =>
            AssertPreviewMatches(MapDefinition.Open(96, 96), 3, new Vector2(15f, 0f), null);

        [Test]
        public void Preview_InNarrowGap_ShowsColumn()
        {
            var map = TestMaps.Divided(96, 96, 20, 4);
            AssertPreviewMatches(map, 1, Vector2.Zero, new Vector2(5f, 0f));
            foreach (var ghost in _ghosts) Assert.Less(System.Math.Abs(ghost.Y), 2f);
        }
    }
}
