using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class CombatTests
    {
        [Test]
        public void Spawn_UsesUnitHealth()
        {
            var rules = new CombatRules();
            var battle = new Battle(rules);
            var cavalry = battle.Spawn(Blue, UnitType.Cavalry, 0, 0, 12);
            Assert.AreEqual(12, battle[cavalry].Alive);
            Assert.AreEqual(12 * rules[UnitType.Cavalry].Health, battle.Health(cavalry), 0.01f);
        }

        [Test]
        public void Melee_AdjacentEnemies_LoseHealthAndDie()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, -3, 0);
            var red = battle.Spawn(Red, UnitType.Spearmen, 3, 0);
            battle.Attack(blue, red);
            battle.Run(20);
            Assert.Less(battle[blue].Alive, 20);
            Assert.Less(battle[red].Alive, 20);
        }

        [Test]
        public void Deaths_SurvivorsCloseRanks()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, -3, 0);
            var red = battle.Spawn(Red, UnitType.Swordsmen, 3, 0, 6);
            battle.Attack(blue, red);
            battle.Run(60);
            Assert.AreEqual(0, battle[red].Alive);
            var squad = battle[blue];
            battle.Move(blue, -20, 0);
            battle.Run(20);
            for (var a = 0; a < squad.SoldierCount; a++)
            {
                if (!battle.Sim.Alive(a)) continue;
                for (var b = a + 1; b < squad.SoldierCount; b++)
                    if (battle.Sim.Alive(b))
                        Assert.Greater(Vector2.Distance(battle.Sim.SlotPosition(a), battle.Sim.SlotPosition(b)), 0.5f);
            }
        }

        [Test]
        public void Attack_ApproachesAndTargetWipedEndsOrder()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, -30, 0);
            var red = battle.Spawn(Red, UnitType.Archers, 30, 0, 4);
            battle.Stance(red, Stance.Hold);
            battle.Attack(blue, red);
            battle.Run(60);
            Assert.AreEqual(0, battle[red].Alive);
            Assert.AreEqual(-1, battle[blue].Target);
        }

        [Test]
        public void DeadSquad_RejectsOrders()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, -3, 0);
            var red = battle.Spawn(Red, UnitType.Archers, 3, 0, 2);
            battle.Attack(blue, red);
            battle.Run(30);
            var rejected = battle.Sim.RejectedCommands;
            battle.Sim.Enqueue(new MoveSquadCommand(Red, red, Vector2.Zero));
            battle.Attack(blue, red);
            battle.Run(1);
            Assert.AreEqual(rejected + 2, battle.Sim.RejectedCommands);
        }

        [Test]
        public void Attack_AcrossWater_GoesRound()
        {
            var map = TestMaps.Divided(64, 64, 6, 8);
            var grid = new NavGrid(map);
            var battle = new Battle(Harmless(), map);
            var blue = battle.Spawn(Blue, UnitType.Swordsmen, -15, 20);
            var red = battle.Spawn(Red, UnitType.Swordsmen, 15, 20);
            battle.Stance(red, Stance.Hold);
            battle.Attack(blue, red);
            for (var t = 0; t < 600; t++)
            {
                battle.Sim.Step();
                for (var i = 0; i < battle.Sim.SoldierCount; i++)
                    Assert.IsTrue(grid.IsWalkable(battle.Sim.SoldierPosition(i)));
            }
            Assert.Less(Vector2.Distance(battle[blue].Position, battle[red].Position), 9f);
        }

        [Test]
        public void Move_OutOfMelee_Disengages()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Spearmen, -3, 0);
            var red = battle.Spawn(Red, UnitType.Spearmen, 3, 0);
            battle.Stance(red, Stance.Hold);
            battle.Attack(blue, red);
            battle.Run(5);
            battle.Move(blue, -30, 0);
            battle.Run(15);
            Assert.Less(battle[blue].Position.X, -25f);
        }

        [Test]
        public void Flank_HitsHarder()
        {
            float Loss(float facingX)
            {
                var battle = new Battle(seed: 5);
                var red = battle.Spawn(Red, UnitType.Spearmen, 2, 0, 20, facingX);
                var blue = battle.Spawn(Blue, UnitType.Swordsmen, -2, 0);
                battle.Stance(red, Stance.Hold);
                battle.Attack(blue, red);
                battle.Run(8);
                return 20 - battle[red].Alive + 0.001f * (1000 - battle.Health(red));
            }
            Assert.Greater(Loss(1f), Loss(-1f));
        }

        [Test]
        public void Order_BesideWater_DoesNotCollapseToColumn()
        {
            var battle = new Battle(map: TestMaps.Divided(64, 64, 8, 0));
            var blue = battle.Spawn(Blue, UnitType.Spearmen, -20, 0);
            // Just short of the water, facing along the shore.
            battle.Sim.Enqueue(new MoveSquadCommand(Blue, blue, new Vector2(-4.6f, 0), Vector2.UnitY));
            battle.Run(15);
            float min = float.MaxValue, max = float.MinValue;
            var grid = new NavGrid(TestMaps.Divided(64, 64, 8, 0));
            for (var i = 0; i < 20; i++)
            {
                var slot = battle.Sim.SlotPosition(i);
                Assert.IsTrue(grid.IsWalkable(slot), $"slot {i} at {slot}");
                if (slot.X < min) min = slot.X;
                if (slot.X > max) max = slot.X;
            }
            Assert.Greater(max - min, 5f);
        }
    }
}
