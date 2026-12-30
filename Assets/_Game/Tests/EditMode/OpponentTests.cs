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
        static Simulation Match(uint seed)
        {
            var map = UnityEditor.AssetDatabase.LoadAssetAtPath<MapAsset>("Assets/_Game/Data/SkirmishMap.asset");
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset");
            var sim = new Simulation(seed, map.ToDefinition(), rules.Rules);
            foreach (var command in MatchSetup.Opening(rules.Rules)) sim.Enqueue(command);
            sim.Step();
            return sim;
        }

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
    }
}
