using System;
using System.Numerics;
using NUnit.Framework;
using RTS.Content;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class BuilderTests
    {
        [Test]
        public void Opening_GivesEachPlayerOneCrew()
        {
            var sim = new Simulation(1, MapDefinition.Open(128, 128));
            foreach (var command in MatchSetup.Opening(new CombatRules())) sim.Enqueue(command);
            sim.Step();
            var crews = new int[2];
            for (var s = 0; s < sim.SquadCount; s++)
            {
                var squad = sim.Squad(s);
                if (squad.Type != UnitType.Builders) continue;
                Assert.AreEqual(2, squad.Alive);
                crews[squad.Owner.Value]++;
            }
            Assert.AreEqual(new[] { 1, 1 }, crews);
        }

        [Test]
        public void Recruit_MainBuildingTrainsOnlyBuilders()
        {
            var battle = new Battle();
            var main = battle.Building(Blue, BuildingType.Main, -30, 0);
            Assert.IsFalse(battle.Accepts(new RecruitCommand(Blue, main, UnitType.Spearmen)));
            Assert.IsTrue(battle.Accepts(new RecruitCommand(Blue, main, UnitType.Builders)));
            battle.Run(new CombatRules()[UnitType.Builders].TrainSeconds + 0.5f);
            Assert.AreEqual(1, battle.Sim.SquadCount);
            Assert.AreEqual(UnitType.Builders, battle.Sim.Squad(0).Type);
        }

        [Test]
        public void Recruit_BarracksRefusesBuilders()
        {
            var battle = new Battle();
            battle.Building(Blue, BuildingType.Main, -30, 0);
            var barracks = battle.Building(Blue, BuildingType.Barracks, -20, 0);
            Assert.IsFalse(battle.Accepts(new RecruitCommand(Blue, barracks, UnitType.Builders)));
        }

        [Test]
        public void Builders_NeverAttackOrChase()
        {
            var rules = new CombatRules();
            rules[UnitType.Spearmen].Damage = 0f;
            var battle = new Battle(rules);
            var crew = battle.Spawn(Blue, UnitType.Builders, 0, 0, 2);
            var enemy = battle.Spawn(Red, UnitType.Spearmen, 1.5f, 0, 4);
            battle.Stance(enemy, Stance.Hold);
            var full = battle.Health(enemy);
            battle.Stance(crew, Stance.Aggressive);
            battle.Run(10f);
            Assert.AreEqual(full, battle.Health(enemy));
            Assert.Less(Vector2.Distance(battle[crew].Position, Vector2.Zero), 0.1f);
        }

        [Test]
        public void Builders_RefuseAttackOrders()
        {
            var battle = new Battle();
            var crew = battle.Spawn(Blue, UnitType.Builders, -10, 0, 2);
            var enemy = battle.Spawn(Red, UnitType.Spearmen, 30, 0);
            var building = battle.Building(Red, BuildingType.Barracks, 20, 10);
            Assert.IsFalse(battle.Accepts(new AttackSquadCommand(Blue, crew, enemy)));
            Assert.IsFalse(battle.Accepts(new AttackBuildingCommand(Blue, crew, building)));
        }

        [Test]
        public void RulesAsset_HasEveryUnitType()
        {
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset");
            Assert.AreEqual(Enum.GetValues(typeof(UnitType)).Length, rules.Rules.Units.Length);
        }
    }
}
