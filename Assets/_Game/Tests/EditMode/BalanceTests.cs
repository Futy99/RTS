using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RTS.Content;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    /// <summary>Headless fights on flat ground with the numbers the game ships with.</summary>
    public class BalanceTests
    {
        const float Budget = 120f;

        static CombatRules Rules =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset").Rules;

        static int CountFor(CombatRules rules, UnitType type) =>
            (int)System.Math.Round(Budget * rules[type].SquadSize / rules[type].Cost);

        // True if the first type wins. The sides swap ends on every other seed.
        static bool Wins(CombatRules rules, UnitType first, UnitType second, uint seed, bool secondAttacks)
        {
            var battle = new Battle(rules, seed: seed);
            var side = seed % 2 == 0 ? 1f : -1f;
            // Both on the same tick, as in the game, so neither gets a head start.
            var a = new SquadId(0);
            var b = new SquadId(1);
            battle.Sim.Enqueue(new SpawnSquadCommand(Blue, new Vector2(-14f * side, 0f), new Vector2(side, 0f),
                CountFor(rules, first), first));
            battle.Sim.Enqueue(new SpawnSquadCommand(Red, new Vector2(14f * side, 0f), new Vector2(-side, 0f),
                CountFor(rules, second), second));
            battle.Sim.Step();
            if (first != UnitType.Archers || !secondAttacks) battle.Attack(a, b);
            else battle.Stance(a, Stance.Hold);
            if (secondAttacks) battle.Attack(b, a);

            for (var t = 0; t < 120 * Simulation.TicksPerSecond; t++)
            {
                battle.Sim.Step();
                if (battle[a].Alive == 0 || battle[b].Alive == 0) break;
            }
            return battle.Health(a) / (rules[first].Health * battle[a].SoldierCount) >
                   battle.Health(b) / (rules[second].Health * battle[b].SoldierCount);
        }

        // Archers count as support: half the budget on a spear screen and half on archers behind it, against the
        // whole budget on spears.
        static bool ScreenedArchersWin(CombatRules rules, uint seed)
        {
            var battle = new Battle(rules, seed: seed);
            var side = seed % 2 == 0 ? 1f : -1f;
            void Spawn(PlayerId player, UnitType type, float x, float facing, int count) =>
                battle.Sim.Enqueue(new SpawnSquadCommand(player, new Vector2(x * side, 0f),
                    new Vector2(facing * side, 0f), count, type));

            Spawn(Blue, UnitType.Spearmen, -14f, 1f, CountFor(rules, UnitType.Spearmen) / 2);
            Spawn(Blue, UnitType.Archers, -20f, 1f, CountFor(rules, UnitType.Archers) / 2);
            Spawn(Red, UnitType.Spearmen, 14f, -1f, CountFor(rules, UnitType.Spearmen));
            battle.Sim.Step();
            var screen = new SquadId(0);
            var archers = new SquadId(1);
            var enemy = new SquadId(2);
            battle.Stance(screen, Stance.Hold);
            battle.Stance(archers, Stance.Hold);
            battle.Attack(enemy, screen);

            for (var t = 0; t < 120 * Simulation.TicksPerSecond; t++)
            {
                battle.Sim.Step();
                if (battle[enemy].Alive == 0 || battle[screen].Alive + battle[archers].Alive == 0) break;
            }
            return battle[enemy].Alive == 0;
        }

        static float WinRate(CombatRules rules, UnitType first, UnitType second, int seeds)
        {
            var wins = 0;
            for (uint seed = 1; seed <= seeds; seed++)
                if (Wins(rules, first, second, seed * 7919u, true)) wins++;
            return wins / (float)seeds;
        }

        [Test]
        public void Mirror_WinsRoughlyEvenly()
        {
            var rules = Rules;
            var report = new List<string>();
            var fair = true;
            foreach (UnitType type in System.Enum.GetValues(typeof(UnitType)))
            {
                if (type == UnitType.Builders) continue; // they never fight
                var wins = 0;
                // Consecutive seeds, so the sides swap ends.
                for (uint seed = 1; seed <= 200; seed++)
                    if (Wins(rules, type, type, seed, true)) wins++;
                var rate = wins / 200f;
                report.Add($"{type} {rate:P0}");
                fair &= rate >= 0.45f && rate <= 0.55f;
            }
            Assert.IsTrue(fair, string.Join(", ", report));
        }

        [Test]
        public void Counter_WinsAtEqualCost()
        {
            var rules = Rules;
            var counters = new[]
            {
                (UnitType.Spearmen, UnitType.Cavalry),
                (UnitType.Swordsmen, UnitType.Spearmen),
                (UnitType.Cavalry, UnitType.Archers),
                (UnitType.Cavalry, UnitType.Swordsmen),
            };
            var report = new List<string>();
            var good = true;
            foreach (var (counter, victim) in counters)
            {
                var rate = WinRate(rules, counter, victim, 40);
                report.Add($"{counter}>{victim} {rate:P0}");
                good &= rate >= 0.7f;
            }
            var screened = 0;
            for (uint seed = 1; seed <= 40; seed++)
                if (ScreenedArchersWin(rules, seed * 7919u)) screened++;
            report.Add($"Spearmen+Archers>Spearmen {screened / 40f:P0}");
            good &= screened >= 28;
            Assert.IsTrue(good, string.Join(", ", report));
        }
    }
}
