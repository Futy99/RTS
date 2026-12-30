using NUnit.Framework;
using RTS.Sim;
using UnityEditor;
using static RTS.Tests.Battle;
using Vector2 = System.Numerics.Vector2;

namespace RTS.Tests
{
    /// <summary>Outposts, and where each side may build.</summary>
    public class OutpostTests
    {
        static CombatRules Rich()
        {
            var rules = new CombatRules();
            rules.Economy.StartingSupply = 10000f;
            return rules;
        }

        static Battle Home(CombatRules rules = null)
        {
            var battle = new Battle(rules ?? Rich());
            battle.Building(Blue, BuildingType.Main, -30, 0);
            return battle;
        }

        static PlaceBuildingCommand Place(PlayerId player, BuildingType type, float x, float y) =>
            new PlaceBuildingCommand(player, type, new Vector2(x, y));

        [Test]
        public void Outpost_CanBePlacedFarFromHome()
        {
            var battle = Home();
            Assert.IsTrue(battle.Accepts(Place(Blue, BuildingType.Outpost, 20, 30)));
            Assert.IsFalse(battle.Sim.Building(1).Built);
            Assert.Less(battle.Sim.Supply(Blue), 10000f - 100f);
        }

        [Test]
        public void Placement_RefusedInsideEnemyMainOrFinishedOutpost()
        {
            var battle = Home();
            battle.Building(Red, BuildingType.Main, 40, 0);
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Outpost, 25, 0)), "by their main");

            battle.Building(Red, BuildingType.Outpost, 0, 30);
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Outpost, 0, 20)), "by their outpost");
            Assert.IsTrue(battle.Accepts(Place(Blue, BuildingType.Outpost, 0, 10)), "clear of both");

            battle.Building(Red, BuildingType.Outpost, -20, 17);
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Barracks, -20, 6)), "own range, but theirs too");
        }

        [Test]
        public void UnfinishedOutpost_HasNoRange()
        {
            var battle = Home();
            battle.Building(Red, BuildingType.Main, 40, -40);
            Assert.IsTrue(battle.Accepts(Place(Blue, BuildingType.Outpost, 20, 30)));
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Barracks, 28, 30)), "own");
            Assert.IsTrue(battle.Accepts(Place(Red, BuildingType.Outpost, 20, 22)), "enemy");
        }

        [Test]
        public void FinishedOutpost_AllowsBarracks()
        {
            var battle = Home();
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Barracks, 28, 30)));
            battle.Building(Blue, BuildingType.Outpost, 20, 30);
            Assert.IsTrue(battle.Accepts(Place(Blue, BuildingType.Barracks, 28, 30)));
        }

        [Test]
        public void DestroyedOutpost_EndsItsRange()
        {
            var rules = Rich();
            rules.Economy.Buildings[(int)BuildingType.Outpost].Health = 30f;
            var battle = Home(rules);
            var outpost = battle.Building(Blue, BuildingType.Outpost, 20, 30);
            var enemy = battle.Spawn(Red, UnitType.Swordsmen, 30, 30);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, outpost)));
            battle.Run(10f);
            Assert.AreEqual(0f, battle.Sim.Building(outpost).Health);
            battle.Move(enemy, 60, -60);
            battle.Run(30f);
            Assert.IsFalse(battle.Accepts(Place(Blue, BuildingType.Barracks, 14, 30)));
        }

        [Test]
        public void NewOutpost_LeavesEnemyBuildingsStanding()
        {
            var battle = Home();
            var theirs = battle.Building(Red, BuildingType.Barracks, 28, 30);
            var health = battle.Sim.Building(theirs).Health;
            Assert.IsTrue(battle.Accepts(Place(Blue, BuildingType.Outpost, 20, 30)));
            var outpost = battle.Sim.BuildingCount - 1;
            var crew = battle.Spawn(Blue, UnitType.Builders, 20, 40, 2);
            Assert.IsTrue(battle.Accepts(new BuildCommand(Blue, crew, outpost)));
            battle.Run(40f);
            Assert.IsTrue(battle.Sim.Building(outpost).Built);
            Assert.AreEqual(health, battle.Sim.Building(theirs).Health);
        }

        [Test]
        public void RulesAsset_HasEveryBuildingType()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RTS.Content.RulesAsset>("Assets/_Game/Data/CombatRules.asset");
            var types = System.Enum.GetValues(typeof(BuildingType)).Length;
            Assert.AreEqual(types, asset.Rules.Economy.Buildings.Length);
            Assert.AreEqual(15f, asset.Rules.Economy.RadiusOf(BuildingType.Outpost));
        }
    }
}
