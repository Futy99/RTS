using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class VictoryPointTests
    {
        const float West = -30f, Middle = 0f, East = 30f;

        static CombatRules Rules(int points)
        {
            var rules = Harmless();
            rules.Territory.CaptureSeconds = 1f;
            rules.Territory.StartingPoints = points;
            rules.Territory.DrainSeconds = 3f;
            return rules;
        }

        static Battle Match(CombatRules rules, bool redMain = true)
        {
            var zones = new[]
            {
                new ZoneDefinition(new Vector2(West, 0f), 8f),
                new ZoneDefinition(new Vector2(Middle, 0f), 8f),
                new ZoneDefinition(new Vector2(East, 0f), 8f),
            };
            var battle = new Battle(rules, new MapDefinition(128, 128, new bool[128 * 128], zones: zones));
            battle.Building(Blue, BuildingType.Main, 0f, -45f);
            if (redMain) battle.Building(Red, BuildingType.Main, 0f, 45f);
            return battle;
        }

        static Command Squad(PlayerId owner, float x) => new SpawnSquadCommand(owner, new Vector2(x, 0f),
            new Vector2(0f, 1f), 20, UnitType.Spearmen);

        /// <summary>Spawns the squads on one tick and runs until the zones they stand on are theirs.</summary>
        static void Take(Battle battle, params Command[] squads)
        {
            foreach (var squad in squads) battle.Sim.Enqueue(squad);
            battle.Run(1f);
        }

        static int Points(Battle battle, PlayerId player) => battle.Sim.VictoryPoints(player);

        [Test]
        public void Drain_OneZone_TakesPointEvery3Seconds()
        {
            var battle = Match(Rules(10));
            Take(battle, Squad(Blue, Middle));
            Assert.AreEqual(0, battle.Sim.Zone(1).Owner);
            battle.Run(15f);
            Assert.AreEqual(5, Points(battle, Red));
            Assert.AreEqual(10, Points(battle, Blue));
        }

        [Test]
        public void Drain_TwoZones_DrainTwiceAsFast()
        {
            var battle = Match(Rules(20));
            Take(battle, Squad(Blue, West), Squad(Blue, East));
            battle.Run(15f);
            Assert.AreEqual(10, Points(battle, Red));
        }

        [Test]
        public void Drain_BothSides_AtOnce()
        {
            var battle = Match(Rules(10));
            Take(battle, Squad(Blue, West), Squad(Red, East));
            battle.Run(15f);
            Assert.AreEqual(5, Points(battle, Red));
            Assert.AreEqual(5, Points(battle, Blue));
        }

        [Test]
        public void Points_ReachZero_WinsMatch()
        {
            var battle = Match(Rules(3));
            Take(battle, Squad(Blue, Middle));
            Assert.AreEqual(-1, battle.Sim.Winner);
            battle.Run(30f);
            Assert.AreEqual(0, Points(battle, Red));
            Assert.AreEqual(Blue.Value, battle.Sim.Winner);
        }

        [Test]
        public void Points_BothZeroTogether_WaitForMoreZones()
        {
            var battle = Match(Rules(3));
            Take(battle, Squad(Blue, West), Squad(Red, East));
            battle.Run(30f);
            Assert.AreEqual(0, Points(battle, Blue));
            Assert.AreEqual(0, Points(battle, Red));
            Assert.AreEqual(-1, battle.Sim.Winner);
            Take(battle, Squad(Blue, Middle));
            Assert.AreEqual(Blue.Value, battle.Sim.Winner);
        }

        [Test]
        public void MainDestroyed_StillWins()
        {
            var rules = new CombatRules();
            rules.Economy.Buildings[(int)BuildingType.Main].Health = 10f;
            var battle = Match(rules);
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, 0f, 35f);
            battle.Sim.Enqueue(new AttackBuildingCommand(Blue, blue, 1));
            battle.Run(15f);
            Assert.AreEqual(Blue.Value, battle.Sim.Winner);
            Assert.AreEqual(rules.Territory.StartingPoints, Points(battle, Red));
        }

        [Test]
        public void AfterWinner_NothingChanges()
        {
            var battle = Match(Rules(1));
            Take(battle, Squad(Blue, Middle));
            battle.Run(5f);
            Assert.AreEqual(Blue.Value, battle.Sim.Winner);
            Take(battle, Squad(Red, West));
            battle.Run(30f);
            Assert.AreEqual(-1, battle.Sim.Zone(0).Owner);
            Assert.AreEqual(1, Points(battle, Blue));
        }

        [Test]
        public void Drain_PlayerWithoutMain_IsIgnored()
        {
            var battle = Match(Rules(3), false);
            Take(battle, Squad(Blue, Middle));
            battle.Run(30f);
            Assert.AreEqual(3, Points(battle, Red));
            Assert.AreEqual(-1, battle.Sim.Winner);
        }
    }
}
