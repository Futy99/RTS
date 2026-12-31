using System.Numerics;
using NUnit.Framework;
using RTS.AI;
using RTS.Content;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class OpponentTests
    {
        /// <summary>The opening the game uses, on the game's map and numbers. Blue is south and does nothing.</summary>
        /// <param name="only">Sets up one side only, so the other has no army to interfere.</param>
        static Simulation Match(uint seed, PlayerId? only = null, CombatRules changed = null)
        {
            var map = UnityEditor.AssetDatabase.LoadAssetAtPath<MapAsset>("Assets/_Game/Data/SkirmishMap.asset");
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset");
            var used = changed ?? rules.Rules;
            var sim = new Simulation(seed, map.ToDefinition(), used);
            foreach (var command in MatchSetup.Opening(used))
                if (only == null || command.Player.Equals(only.Value)) sim.Enqueue(command);
            sim.Step();
            return sim;
        }

        /// <summary>A copy of the game's numbers that a test may change.</summary>
        static CombatRules Copy() => UnityEngine.JsonUtility.FromJson<CombatRules>(UnityEngine.JsonUtility.ToJson(
            UnityEditor.AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset").Rules));

        static int Play(Simulation sim, float minutes, params SkirmishOpponent[] players)
        {
            for (var t = 0; t < minutes * 60 * Simulation.TicksPerSecond && sim.Winner < 0; t++)
            {
                foreach (var player in players) player.Think(sim, sim.Enqueue);
                sim.Step();
            }
            return sim.Winner;
        }

        [Test]
        public void Opponent_BeatsAnIdlePlayer_In20Matches()
        {
            var longest = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var sim = Match(seed);
                Assert.AreEqual(Red.Value, Play(sim, 30f, new SkirmishOpponent(Red)), $"seed {seed}");
                Assert.AreEqual(0, sim.RejectedCommands, $"seed {seed}");
                longest = System.Math.Max(longest, sim.Tick);
            }
            TestContext.WriteLine($"Longest match against an idle player: {longest / 20 / 60f:0.0} min");
        }

        [Test]
        public void Opponent_CapturesZones()
        {
            var sim = Match(1, Red);
            Play(sim, 3f, new SkirmishOpponent(Red));
            for (var z = 0; z < sim.ZoneCount; z++) Assert.AreEqual(1, sim.Zone(z).Owner, $"zone {z}");
            Assert.AreEqual(0, sim.RejectedCommands);
        }

        [Test]
        public void Opponent_RetakesZone()
        {
            var sim = Match(1, Red);
            sim.Enqueue(new SpawnSquadCommand(Blue, Vector2.Zero, new Vector2(0f, 1f), 20, UnitType.Spearmen));
            for (var t = 0; t < 22 * Simulation.TicksPerSecond; t++) sim.Step();
            Assert.AreEqual(0, sim.Zone(1).Owner, "Blue took the middle");
            sim.Enqueue(new MoveSquadCommand(Blue, new SquadId(sim.SquadCount - 1), new Vector2(-50f, -50f)));

            Play(sim, 3f, new SkirmishOpponent(Red));

            Assert.AreEqual(1, sim.Zone(1).Owner);
        }

        [Test]
        public void Opponent_WinsByPoints_AgainstIdle()
        {
            var rules = Copy();
            rules.Economy.Buildings[(int)BuildingType.Main].Health = 1e7f;
            var sim = Match(1, null, rules);
            Assert.AreEqual(Red.Value, Play(sim, 6f, new SkirmishOpponent(Red, rules)));
            Assert.AreEqual(0, sim.VictoryPoints(Blue));
            Assert.AreEqual(0, sim.RejectedCommands);
        }

        /// <summary>One zone in the middle, Red's main building to the north, and no Supply to recruit with.</summary>
        static Battle OneZone()
        {
            var rules = Copy();
            rules.Economy.StartingSupply = 0f;
            rules.Economy.IncomePerSecond = 0f;
            var zones = new[] { new ZoneDefinition(Vector2.Zero, 8f) };
            var battle = new Battle(rules, new MapDefinition(128, 128, new bool[128 * 128], zones: zones));
            battle.Building(Red, BuildingType.Main, 0f, 45f);
            return battle;
        }

        static void Think(Battle battle, SkirmishOpponent opponent, float seconds)
        {
            for (var t = 0; t < (int)(seconds * Simulation.TicksPerSecond); t++)
            {
                opponent.Think(battle.Sim, battle.Sim.Enqueue);
                battle.Sim.Step();
            }
        }

        [Test]
        public void Opponent_ReturnsToZone_AfterDefendingHome()
        {
            var battle = OneZone();
            var opponent = new SkirmishOpponent(Red, Copy());
            battle.Spawn(Red, UnitType.Spearmen, 0f, 35f);
            Think(battle, opponent, 2f);
            battle.Spawn(Blue, UnitType.Swordsmen, 0f, 22f, 2);
            Think(battle, opponent, 90f);
            Assert.AreEqual(1, battle.Sim.Zone(0).Owner);
        }

        [Test]
        public void Opponent_TakesZone_AfterShootingItsDefenders()
        {
            var battle = OneZone();
            var opponent = new SkirmishOpponent(Red, Copy());
            battle.Spawn(Red, UnitType.Archers, 0f, 40f);
            // The defenders turn up once the archers are marching.
            Think(battle, opponent, 1f);
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f, 3);
            battle.Stance(blue, Stance.Hold);
            Think(battle, opponent, 120f);
            Assert.AreEqual(1, battle.Sim.Zone(0).Owner);
        }

        [Test]
        public void Opponent_PullsSquadOffABuilding_ForZone()
        {
            var battle = OneZone();
            var outpost = battle.Building(Blue, BuildingType.Outpost, 40f, -40f);
            var red = battle.Spawn(Red, UnitType.Spearmen, 0f, 35f);
            battle.Move(red, 0f, 0f);
            battle.Run(1f);
            battle.Sim.Enqueue(new AttackBuildingCommand(Red, red, outpost));
            Think(battle, new SkirmishOpponent(Red, Copy()), 60f);
            Assert.AreEqual(1, battle.Sim.Zone(0).Owner);
        }

        [Test]
        public void Opponent_OnlyCommandsItsOwnSide()
        {
            var sim = Match(3);
            var opponent = new SkirmishOpponent(Red);
            var issued = 0;
            for (var t = 0; t < 3 * 60 * Simulation.TicksPerSecond; t++)
            {
                opponent.Think(sim, command =>
                {
                    Assert.AreEqual(Red, command.Player);
                    issued++;
                    sim.Enqueue(command);
                });
                sim.Step();
            }
            Assert.Greater(issued, 0);
            Assert.Greater(sim.BuildingCount, 2, "built a barracks");
            Assert.Greater(sim.SquadCount, 4, "recruited");
        }

        static int CountBuilt(Simulation sim, PlayerId owner, BuildingType type)
        {
            var count = 0;
            for (var i = 0; i < sim.BuildingCount; i++)
            {
                var building = sim.Building(i);
                if (building.Owner.Equals(owner) && building.Type == type && building.Health > 0f && building.Built)
                    count++;
            }
            return count;
        }

        [Test]
        public void Opponent_BuildsOutpostAndDepot()
        {
            var sim = Match(1, Red);
            Play(sim, 6f, new SkirmishOpponent(Red));
            Assert.GreaterOrEqual(CountBuilt(sim, Red, BuildingType.Outpost), 1, "outposts");
            Assert.GreaterOrEqual(CountBuilt(sim, Red, BuildingType.Depot), 2, "home depot and one further out");
            Assert.AreEqual(0, sim.RejectedCommands);
        }

        [Test]
        public void Opponent_ReplacesLostCrew()
        {
            var sim = Match(1, Red);
            var crew = -1;
            for (var s = 0; s < sim.SquadCount; s++)
                if (sim.Squad(s).Type == UnitType.Builders) crew = s;
            sim.Enqueue(new SpawnSquadCommand(Blue, sim.Squad(crew).Position + new Vector2(4f, 0f),
                new Vector2(-1f, 0f), 4, UnitType.Swordsmen));
            sim.Step();
            sim.Enqueue(new AttackSquadCommand(Blue, new SquadId(sim.SquadCount - 1), new SquadId(crew)));

            Play(sim, 2f, new SkirmishOpponent(Red));

            Assert.AreEqual(0, sim.Squad(crew).Alive, "the first crew died");
            var replaced = false;
            for (var s = 0; s < sim.SquadCount; s++)
            {
                var squad = sim.Squad(s);
                replaced |= squad.Owner.Equals(Red) && squad.Type == UnitType.Builders && squad.Alive > 0;
            }
            Assert.IsTrue(replaced);
        }

        [Test]
        public void Opponent_AttacksNearbyEnemyOutpost()
        {
            // Zones must not end the match before the attack this is about.
            var rules = Copy();
            rules.Territory.StartingPoints = 100000;
            var sim = Match(1, Red, rules);
            sim.Enqueue(new SpawnBuildingCommand(Blue, BuildingType.Main, new Vector2(0f, -45f)));
            sim.Enqueue(new SpawnBuildingCommand(Blue, BuildingType.Outpost, new Vector2(-24f, 14f)));
            sim.Step();
            var main = sim.BuildingCount - 2;
            var outpost = sim.BuildingCount - 1;
            var opponent = new SkirmishOpponent(Red);
            for (var t = 0; t < 6 * 60 * Simulation.TicksPerSecond && sim.Building(outpost).Health > 0f; t++)
            {
                opponent.Think(sim, sim.Enqueue);
                sim.Step();
            }
            Assert.AreEqual(0f, sim.Building(outpost).Health);
            Assert.AreEqual(sim.Building(main).MaxHealth, sim.Building(main).Health, "the outpost came first");
        }

        [Test]
        public void Opponent_BuysAndReplacesWagons()
        {
            var sim = Match(1, Red);
            var opponent = new SkirmishOpponent(Red);
            Play(sim, 4f, opponent);
            Assert.Greater(sim.WagonCount, 0, "bought");
            var bought = sim.WagonCount;

            // Archers beside its road, sent after a wagon.
            sim.Enqueue(new SpawnSquadCommand(Blue, new Vector2(12f, 55f), new Vector2(-1f, 0f), 100, UnitType.Archers));
            sim.Step();
            sim.Enqueue(new AttackWagonCommand(Blue, new SquadId(sim.SquadCount - 1), bought - 1));
            Play(sim, 3f, opponent);

            var lost = false;
            for (var w = 0; w < bought; w++) lost |= sim.Wagon(w).Health <= 0f;
            Assert.IsTrue(lost, "lost one");
            var replaced = false;
            for (var w = bought; w < sim.WagonCount; w++) replaced |= sim.Wagon(w).Health > 0f;
            Assert.IsTrue(replaced);
            Assert.AreEqual(0, sim.RejectedCommands);
        }

        [Test]
        public void Opponent_RaidsExposedWagon()
        {
            var sim = Match(1, Red);
            sim.Enqueue(new SpawnBuildingCommand(Blue, BuildingType.Main, new Vector2(0f, -45f)));
            sim.Enqueue(new SpawnBuildingCommand(Blue, BuildingType.Outpost, new Vector2(-24f, -8f)));
            sim.Step();
            sim.Enqueue(new BuyWagonCommand(Blue, sim.BuildingCount - 1));
            sim.Enqueue(new SpawnSquadCommand(Red, new Vector2(-10f, 0f), new Vector2(0f, -1f), 12, UnitType.Cavalry));
            sim.Step();
            Assert.AreEqual(1, sim.WagonCount);

            var opponent = new SkirmishOpponent(Red);
            var raids = 0;
            for (var t = 0; t < 60 * Simulation.TicksPerSecond; t++)
            {
                opponent.Think(sim, command =>
                {
                    if (command is AttackWagonCommand) raids++;
                    sim.Enqueue(command);
                });
                sim.Step();
            }
            Assert.Greater(raids, 0);
            Assert.Less(sim.Wagon(0).Health, sim.Wagon(0).MaxHealth);
        }
    }
}
