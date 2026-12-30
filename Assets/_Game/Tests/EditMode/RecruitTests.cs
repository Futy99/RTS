using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class RecruitTests
    {
        static (Battle battle, int barracks) Ready()
        {
            var battle = new Battle();
            battle.Building(Blue, BuildingType.Main, -30, 0);
            var barracks = battle.Building(Blue, BuildingType.Barracks, -20, 0);
            return (battle, barracks);
        }

        static RecruitCommand Spear(int barracks, PlayerId player) =>
            new RecruitCommand(player, barracks, UnitType.Spearmen);

        [Test]
        public void Recruit_ChargesAndDeliversAFullSquad()
        {
            var (battle, barracks) = Ready();
            var unit = new CombatRules()[UnitType.Spearmen];
            var before = battle.Sim.Supply(Blue);
            Assert.IsTrue(battle.Accepts(Spear(barracks, Blue)));
            Assert.AreEqual(before - unit.Cost, battle.Sim.Supply(Blue), 1f);
            battle.Run(unit.TrainSeconds - 0.5f);
            Assert.AreEqual(0, battle.Sim.SquadCount);
            battle.Run(1f);
            Assert.AreEqual(1, battle.Sim.SquadCount);
            var squad = battle.Sim.Squad(0);
            Assert.AreEqual(Blue, squad.Owner);
            Assert.AreEqual(unit.SquadSize, squad.Alive);
            Assert.Greater(squad.Position.X, -18f, "comes out towards the middle of the map");
        }

        [Test]
        public void Recruit_IsRefused_WhenItShouldBe()
        {
            var (battle, barracks) = Ready();
            Assert.IsFalse(battle.Accepts(Spear(0, Blue)), "main building doesn't recruit");
            Assert.IsFalse(battle.Accepts(Spear(barracks, Red)), "not yours");
            Assert.IsFalse(battle.Accepts(Spear(99, Blue)));
            battle.Wait(600f);
            for (var i = 0; i < new EconomyRules().MaxQueue; i++)
                Assert.IsTrue(battle.Accepts(Spear(barracks, Blue)));
            battle.Wait(100f);
            Assert.IsFalse(battle.Accepts(Spear(barracks, Blue)), "queue full");
        }

        [Test]
        public void Recruit_NeedsAFinishedBarracks()
        {
            var battle = new Battle();
            battle.Building(Blue, BuildingType.Main, -30, 0);
            battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(-20, 0)));
            battle.Wait(100f);
            Assert.IsFalse(battle.Accepts(Spear(1, Blue)));
        }
    }
}
