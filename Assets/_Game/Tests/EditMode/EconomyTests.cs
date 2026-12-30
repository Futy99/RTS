using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class EconomyTests
    {
        static Battle WithMain()
        {
            var battle = new Battle();
            battle.Building(Blue, BuildingType.Main, -30, 0);
            return battle;
        }

        static PlaceBuildingCommand Barracks(float x, float y) =>
            new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(x, y));

        [Test]
        public void Main_GrantsStartingSupplyAndIncome()
        {
            var battle = WithMain();
            var rules = new EconomyRules();
            var start = battle.Sim.Supply(Blue);
            Assert.AreEqual(rules.StartingSupply, start, 1f);
            battle.Run(10f);
            Assert.AreEqual(start + rules.IncomePerSecond * 10f, battle.Sim.Supply(Blue), 0.1f);
            Assert.AreEqual(0f, battle.Sim.Supply(Red));
        }

        [Test]
        public void Barracks_CostsSupplyAndTakesTime()
        {
            var battle = WithMain();
            var before = battle.Sim.Supply(Blue);
            Assert.IsTrue(battle.Accepts(Barracks(-20, 0)));
            var cost = new EconomyRules()[BuildingType.Barracks].Cost;
            Assert.AreEqual(before - cost, battle.Sim.Supply(Blue), 1f);
            Assert.IsFalse(battle.Sim.Building(1).Built);
            var crew = battle.Spawn(Blue, UnitType.Builders, -20, 5, 2);
            Assert.IsTrue(battle.Accepts(new BuildCommand(Blue, crew, 1)));
            battle.Run(new EconomyRules()[BuildingType.Barracks].BuildSeconds + 3f);
            Assert.IsTrue(battle.Sim.Building(1).Built);
        }

        [Test]
        public void Placement_RefusesBadSpots()
        {
            var battle = WithMain();
            Assert.IsFalse(battle.Accepts(Barracks(20, 0)), "too far from the main building");
            Assert.IsFalse(battle.Accepts(Barracks(-30, 0)), "on the main building");
            Assert.IsFalse(battle.Accepts(Barracks(-25, 0)), "no margin");
            battle.Spawn(Blue, UnitType.Spearmen, -30, 14);
            Assert.IsFalse(battle.Accepts(Barracks(-30, 14)), "soldiers in the way");
            Assert.IsFalse(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Main, new Vector2(-20, -10))));
            Assert.IsFalse(battle.Accepts(new PlaceBuildingCommand(Red, BuildingType.Barracks, new Vector2(-20, 0))));
            Assert.IsTrue(battle.Accepts(Barracks(-20, -8)));
            Assert.IsFalse(battle.Accepts(Barracks(-30, -14)), "not enough supply for a second one");
        }

        [Test]
        public void Squad_WalksAroundABuilding()
        {
            var battle = new Battle();
            var squad = battle.Spawn(Blue, UnitType.Spearmen, -20, 0);
            battle.Building(Blue, BuildingType.Main, 0, 0);
            battle.Move(squad, 20, 0);
            for (var t = 0; t < 20 * Simulation.TicksPerSecond; t++)
            {
                battle.Sim.Step();
                for (var i = 0; i < battle.Sim.SoldierCount; i++)
                {
                    var p = battle.Sim.SoldierPosition(i);
                    Assert.IsFalse(System.Math.Abs(p.X) < 3f && System.Math.Abs(p.Y) < 3f, $"inside at {p}");
                }
            }
            Assert.Less(Vector2.Distance(battle[squad].Position, new Vector2(20, 0)), 1f);
        }

        [Test]
        public void Building_PlacedOnAMarchingPath_IsWalkedAround()
        {
            var battle = WithMain();
            var squad = battle.Spawn(Blue, UnitType.Spearmen, -20, -20);
            battle.Move(squad, -20, 20);
            battle.Run(1f);
            Assert.IsTrue(battle.Accepts(Barracks(-20, -2)));
            battle.Run(20f);
            Assert.Less(Vector2.Distance(battle[squad].Position, new Vector2(-20, 20)), 1f);
        }

        [Test]
        public void Building_PlacedOnADestination_DoesNotLeaveTheSquadRestless()
        {
            var battle = WithMain();
            var squad = battle.Spawn(Blue, UnitType.Spearmen, -20, -20);
            battle.Move(squad, -20, 0);
            battle.Run(1f);
            Assert.IsTrue(battle.Accepts(Barracks(-20, 0)));
            battle.Run(15f);
            var rested = battle[squad].Position;
            Assert.IsFalse(battle[squad].Moving);
            for (var t = 0; t < 3 * Simulation.TicksPerSecond; t++)
            {
                battle.Sim.Step();
                Assert.IsFalse(battle[squad].Moving, "set off again");
            }
            Assert.Less(Vector2.Distance(rested, battle[squad].Position), 0.1f);
            Assert.Less(Vector2.Distance(battle[squad].Post, battle[squad].Position), 0.5f);
        }

        [Test]
        public void SameCommands_SameHash()
        {
            ulong Play()
            {
                var battle = WithMain();
                battle.Accepts(Barracks(-20, 0));
                battle.Run(5f);
                return battle.Sim.StateHash();
            }
            Assert.AreEqual(Play(), Play());
        }
    }
}
