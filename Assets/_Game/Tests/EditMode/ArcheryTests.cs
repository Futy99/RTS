using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class ArcheryTests
    {
        [Test]
        public void Volley_DamagesAfterTravelDelay()
        {
            var battle = new Battle();
            battle.Spawn(Blue, UnitType.Archers, -12, 0);
            var red = battle.Spawn(Red, UnitType.Spearmen, 12, 0);
            battle.Stance(red, Stance.Hold);
            var full = battle.Health(red);
            var launched = -1;
            for (var t = 0; t < 200 && battle.Health(red) == full; t++)
            {
                battle.Sim.Step();
                if (launched >= 0) continue;
                foreach (var e in battle.Sim.Events)
                    if (e.Type == SimEventType.Arrow) launched = battle.Sim.Tick;
            }
            Assert.GreaterOrEqual(launched, 0, "no arrows");
            Assert.Less(battle.Health(red), full);
            Assert.Greater(battle.Sim.Tick - launched, 5);
        }

        [Test]
        public void Volley_NeverHitsFriends()
        {
            var battle = new Battle();
            battle.Spawn(Blue, UnitType.Archers, -12, 0);
            var friend = battle.Spawn(Blue, UnitType.Spearmen, 12, 12);
            var red = battle.Spawn(Red, UnitType.Spearmen, 12, -12);
            battle.Stance(friend, Stance.Hold);
            battle.Stance(red, Stance.Hold);
            var full = battle.Health(friend);
            battle.Run(20);
            Assert.AreEqual(full, battle.Health(friend));
        }

        [Test]
        public void Archers_AttackFromRange()
        {
            var rules = new CombatRules();
            var battle = new Battle(rules);
            var blue = battle.Spawn(Blue, UnitType.Archers, -40, 0);
            var red = battle.Spawn(Red, UnitType.Spearmen, 20, 0);
            battle.Stance(red, Stance.Hold);
            battle.Attack(blue, red);
            battle.Run(20);
            var distance = Vector2.Distance(battle[blue].Position, battle[red].Position);
            Assert.Less(distance, rules[UnitType.Archers].Range);
            Assert.Greater(distance, rules[UnitType.Archers].Range * 0.6f);
        }
    }
}
