using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class SiegeTests
    {
        static Battle Bases()
        {
            var battle = new Battle();
            battle.Building(Blue, BuildingType.Main, -40, 0);
            battle.Building(Red, BuildingType.Main, 40, 0);
            return battle;
        }

        [Test]
        public void Swordsmen_DestroyTheMainBuildingAndWin()
        {
            var battle = Bases();
            var squad = battle.Spawn(Blue, UnitType.Swordsmen, 0, 0);
            Assert.AreEqual(-1, battle.Sim.Winner);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Blue, squad, 1)));
            battle.Run(90f);
            Assert.AreEqual(0f, battle.Sim.Building(1).Health);
            Assert.AreEqual(Blue.Value, battle.Sim.Winner);
        }

        [Test]
        public void Archers_DamageABuildingSlowly()
        {
            var battle = Bases();
            var squad = battle.Spawn(Blue, UnitType.Archers, 0, 0);
            battle.Accepts(new AttackBuildingCommand(Blue, squad, 1));
            battle.Run(30f);
            var health = battle.Sim.Building(1).Health;
            Assert.Less(health, new EconomyRules()[BuildingType.Main].Health);
            Assert.Greater(health, 0f);
            Assert.Less(battle[squad].Position.X, 30f, "stays at bow range");
        }

        [Test]
        public void AttackOrder_OnOwnOrMissingBuilding_IsRefused()
        {
            var battle = Bases();
            var squad = battle.Spawn(Blue, UnitType.Swordsmen, 0, 0);
            Assert.IsFalse(battle.Accepts(new AttackBuildingCommand(Blue, squad, 0)));
            Assert.IsFalse(battle.Accepts(new AttackBuildingCommand(Blue, squad, 7)));
        }

        [Test]
        public void Destroyed_GroundIsWalkableAgain()
        {
            var battle = Bases();
            var barracks = battle.Building(Red, BuildingType.Barracks, 0, 20);
            var squad = battle.Spawn(Blue, UnitType.Swordsmen, -15, 20);
            battle.Accepts(new AttackBuildingCommand(Blue, squad, barracks));
            battle.Run(40f);
            Assert.AreEqual(0f, battle.Sim.Building(barracks).Health);
            Assert.AreEqual(-1, battle.Sim.Winner, "only the main building decides");
            battle.Move(squad, 0, 20);
            battle.Run(10f);
            Assert.Less(System.Numerics.Vector2.Distance(battle[squad].Position,
                new System.Numerics.Vector2(0, 20)), 1f);
        }
    }
}
