using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class CavalryAndWallTests
    {
        // Health the defenders lose shortly after cavalry reach them.
        static float ChargeDamage(float chargeBonus, UnitType defender, FormationType formation = FormationType.Line)
        {
            var rules = new CombatRules();
            rules[UnitType.Cavalry].ChargeBonus = chargeBonus;
            var battle = new Battle(rules);
            var red = battle.Spawn(Red, defender, 10, 0);
            battle.Stance(red, Stance.Hold);
            battle.Formation(red, formation);
            var blue = battle.Spawn(Blue, UnitType.Cavalry, -15, 0, 12);
            var full = battle.Health(red);
            battle.Attack(blue, red);
            battle.Run(7);
            return full - battle.Health(red);
        }

        [Test]
        public void Charge_AddsDamage() =>
            Assert.Greater(ChargeDamage(4f, UnitType.Swordsmen), ChargeDamage(1f, UnitType.Swordsmen) * 1.3f);

        [Test]
        public void Charge_IntoBracedSpears_Cancelled() =>
            Assert.AreEqual(ChargeDamage(1f, UnitType.Spearmen), ChargeDamage(4f, UnitType.Spearmen), 0.01f);

        static float ArrowDamage(FormationType formation)
        {
            var battle = new Battle(seed: 3);
            battle.Spawn(Blue, UnitType.Archers, -15, 0);
            var red = battle.Spawn(Red, UnitType.Swordsmen, 10, 0);
            battle.Stance(red, Stance.Hold);
            battle.Formation(red, formation);
            var full = battle.Health(red);
            battle.Run(20);
            return full - battle.Health(red);
        }

        [Test]
        public void ShieldWall_ReducesArrowDamage() =>
            Assert.Less(ArrowDamage(FormationType.ShieldWall), ArrowDamage(FormationType.Line) * 0.7f);

        [Test]
        public void Wall_WrongUnit_Rejected()
        {
            var battle = new Battle();
            var spears = battle.Spawn(Blue, UnitType.Spearmen, 0, 0);
            var swords = battle.Spawn(Blue, UnitType.Swordsmen, 0, 10);
            battle.Formation(spears, FormationType.ShieldWall);
            battle.Formation(swords, FormationType.SpearWall);
            battle.Run(1);
            Assert.AreEqual(2, battle.Sim.RejectedCommands);
        }

        [Test]
        public void SpearWall_FlankIsWeak()
        {
            float Loss(FormationType formation)
            {
                var battle = new Battle(seed: 4);
                // Facing away: the attackers are behind.
                var red = battle.Spawn(Red, UnitType.Spearmen, 2, 0, 20, 1f);
                battle.Stance(red, Stance.Hold);
                battle.Formation(red, formation);
                var blue = battle.Spawn(Blue, UnitType.Swordsmen, -2, 0);
                var full = battle.Health(red);
                battle.Attack(blue, red);
                battle.Run(4);
                return full - battle.Health(red);
            }
            Assert.Greater(Loss(FormationType.SpearWall), Loss(FormationType.Line));
        }

        [Test]
        public void Wall_IsSlower()
        {
            float Travelled(FormationType formation)
            {
                var battle = new Battle();
                var blue = battle.Spawn(Blue, UnitType.Swordsmen, 0, 0);
                battle.Formation(blue, formation);
                battle.Move(blue, 40, 0);
                battle.Run(5);
                return battle[blue].Position.X;
            }
            Assert.Less(Travelled(FormationType.ShieldWall), Travelled(FormationType.Line) * 0.8f);
        }
    }
}
