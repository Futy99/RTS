using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;
using Vector2 = System.Numerics.Vector2;

namespace RTS.Tests
{
    /// <summary>Attacking trade wagons. Blue's road runs north from the south edge at x = 0 to its base.</summary>
    public class RaidTests
    {
        static Battle Convoy(out int main)
        {
            var rules = new CombatRules();
            rules.Economy.StartingSupply = 1000f;
            rules.Economy.IncomePerSecond = 0f;
            var battle = new Battle(rules);
            main = battle.Building(Blue, BuildingType.Main, 0, -10);
            Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, main)));
            return battle;
        }

        static float Wagon(Battle battle) => battle.Sim.Wagon(0).Health;

        static void Raid(Battle battle, SquadId squad) =>
            Assert.IsTrue(battle.Accepts(new AttackWagonCommand(Red, squad, 0)));

        [Test]
        public void OrderedSquad_DestroysWagon([Values(UnitType.Swordsmen, UnitType.Cavalry)] UnitType type)
        {
            var battle = Convoy(out _);
            var squad = battle.Spawn(Red, type, 20, -40);
            Raid(battle, squad);
            Assert.AreEqual(0, battle[squad].TargetWagon);
            battle.Run(40f);
            Assert.AreEqual(0f, Wagon(battle));
        }

        [Test]
        public void IdleSoldiers_HitPassingWagon()
        {
            var battle = Convoy(out _);
            var squad = battle.Spawn(Red, UnitType.Swordsmen, 0, -40);
            battle.Stance(squad, Stance.Hold);
            battle.Run(20f);
            Assert.Less(Wagon(battle), 200f);
        }

        [Test]
        public void Archers_ShootWagons()
        {
            var battle = Convoy(out _);
            battle.Spawn(Red, UnitType.Archers, 20, -40);
            battle.Run(20f);
            Assert.AreEqual(0f, Wagon(battle));
        }

        [Test]
        public void Builders_LeaveWagonsAlone()
        {
            var battle = Convoy(out _);
            battle.Spawn(Red, UnitType.Builders, 0, -40, 2);
            battle.Run(30f);
            Assert.AreEqual(200f, Wagon(battle));
        }

        [Test]
        public void MarchingSquad_DoesNotStopForWagons()
        {
            var battle = Convoy(out _);
            var squad = battle.Spawn(Red, UnitType.Swordsmen, 1, -20);
            battle.Move(squad, 1, -62);
            battle.Run(9f);
            Assert.AreEqual(200f, Wagon(battle));
        }

        [Test]
        public void Raid_EndsWhenWagonDies()
        {
            var battle = Convoy(out _);
            var squad = battle.Spawn(Red, UnitType.Cavalry, 20, -40, 12);
            Raid(battle, squad);
            battle.Run(40f);
            Assert.AreEqual(0f, Wagon(battle));
            Assert.AreEqual(-1, battle[squad].TargetWagon);
            Assert.IsFalse(battle[squad].Moving);
        }

        [Test]
        public void DeadWagon_PaysNothing()
        {
            var battle = Convoy(out _);
            battle.Spawn(Red, UnitType.Archers, 20, -55);
            var supply = battle.Sim.Supply(Blue);
            battle.Run(60f);
            Assert.AreEqual(0f, Wagon(battle));
            Assert.AreEqual(supply, battle.Sim.Supply(Blue));
        }

        [Test]
        public void Raid_Refused()
        {
            var battle = Convoy(out _);
            var builders = battle.Spawn(Red, UnitType.Builders, 40, 40, 2);
            var mine = battle.Spawn(Blue, UnitType.Swordsmen, -40, 40);
            var theirs = battle.Spawn(Red, UnitType.Swordsmen, 40, 20);
            Assert.IsFalse(battle.Accepts(new AttackWagonCommand(Red, builders, 0)), "builders");
            Assert.IsFalse(battle.Accepts(new AttackWagonCommand(Blue, mine, 0)), "own wagon");
            Assert.IsFalse(battle.Accepts(new AttackWagonCommand(Red, theirs, 5)), "no such wagon");
        }
    }
}
