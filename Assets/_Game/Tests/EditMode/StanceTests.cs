using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class StanceTests
    {
        // Blue at the origin with a harmless enemy standing at the given distance.
        static (Battle battle, SquadId blue) Facing(Stance stance, float distance)
        {
            var battle = new Battle(Harmless());
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0, 0);
            battle.Stance(blue, stance);
            var red = battle.Spawn(Red, UnitType.Spearmen, distance, 0);
            battle.Stance(red, Stance.Hold);
            return (battle, blue);
        }

        static float Furthest(Battle battle, SquadId squad, float seconds)
        {
            var furthest = 0f;
            for (var t = 0; t < seconds * Simulation.TicksPerSecond; t++)
            {
                battle.Sim.Step();
                furthest = System.Math.Max(furthest, Vector2.Distance(battle[squad].Position, battle[squad].Post));
            }
            return furthest;
        }

        [Test]
        public void Hold_DoesNotChase()
        {
            var (battle, blue) = Facing(Stance.Hold, 10);
            Assert.AreEqual(0f, Furthest(battle, blue, 10), 0.01f);
        }

        [Test]
        public void Defend_ChasesNearbyEnemy()
        {
            var (battle, blue) = Facing(Stance.Defend, 10);
            Assert.Greater(Furthest(battle, blue, 10), 5f);
        }

        [Test]
        public void Defend_IgnoresDistantEnemy_AggressiveDoesNot()
        {
            var defend = Facing(Stance.Defend, 24);
            var aggressive = Facing(Stance.Aggressive, 24);
            Assert.AreEqual(0f, Furthest(defend.battle, defend.blue, 10), 0.01f);
            Assert.Greater(Furthest(aggressive.battle, aggressive.blue, 10), 15f);
        }

        [Test]
        public void SwitchingToShorterLeash_DoesNotJump()
        {
            var (battle, blue) = Facing(Stance.Aggressive, 28);
            battle.Run(6);
            Assert.Greater(Vector2.Distance(battle[blue].Position, battle[blue].Post), 14f);
            var before = battle[blue].Position;
            battle.Stance(blue, Stance.Defend);
            battle.Run(0.1f);
            Assert.Less(Vector2.Distance(before, battle[blue].Position), 1f);
        }

        [Test]
        public void Stance_NeverLeavesLeash_AndReturns()
        {
            var rules = Harmless();
            var battle = new Battle(rules);
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0, 0);
            var red = battle.Spawn(Red, UnitType.Cavalry, 12, 0, 12);
            battle.Stance(red, Stance.Hold);
            battle.Run(2);
            battle.Move(red, 60, 0);
            Assert.LessOrEqual(Furthest(battle, blue, 20), rules.DefendLeash + 0.01f);
            Assert.Less(Vector2.Distance(battle[blue].Position, Vector2.Zero), 1f);
        }
    }
}
