using NUnit.Framework;
using RTS.Content;
using RTS.Sim;
using UnityEditor;
using static RTS.Tests.Battle;
using Vector2 = System.Numerics.Vector2;

namespace RTS.Tests
{
    /// <summary>Resource sites and the depots on them.</summary>
    public class DepotTests
    {
        static readonly Vector2 Near = new Vector2(-20, 10);
        static readonly Vector2 Far = new Vector2(20, 30);

        static CombatRules Rich()
        {
            var rules = new CombatRules();
            rules.Economy.StartingSupply = 10000f;
            return rules;
        }

        static Battle Home(CombatRules rules = null)
        {
            var map = new MapDefinition(128, 128, new bool[128 * 128], new[] { Near, Far });
            var battle = new Battle(rules ?? Rich(), map);
            battle.Building(Blue, BuildingType.Main, -30, 0);
            return battle;
        }

        static PlaceBuildingCommand Place(BuildingType type, float x, float y) =>
            new PlaceBuildingCommand(Blue, type, new Vector2(x, y));

        static float Earned(Battle battle)
        {
            var start = battle.Sim.Supply(Blue);
            battle.Run(10f);
            return battle.Sim.Supply(Blue) - start;
        }

        [Test]
        public void Depot_SnapsToSiteWithin3m()
        {
            var battle = Home();
            Assert.IsTrue(battle.Accepts(Place(BuildingType.Depot, -18, 11)));
            Assert.AreEqual(Near, battle.Sim.Building(1).Position);
        }

        [Test]
        public void Depot_RefusedOffSiteOrOutOfRange()
        {
            var battle = Home();
            Assert.IsFalse(battle.Accepts(Place(BuildingType.Depot, -20, -10)), "no site");
            Assert.IsFalse(battle.Accepts(Place(BuildingType.Depot, Far.X, Far.Y)), "out of range");
        }

        [Test]
        public void Depot_PaysOnlyWhenBuilt()
        {
            var battle = Home();
            Assert.IsTrue(battle.Accepts(Place(BuildingType.Depot, Near.X, Near.Y)));
            Assert.AreEqual(40f, Earned(battle), 0.5f, "a foundation");
            var crew = battle.Spawn(Blue, UnitType.Builders, -20, 18, 2);
            Assert.IsTrue(battle.Accepts(new BuildCommand(Blue, crew, 1)));
            battle.Run(30f);
            Assert.IsTrue(battle.Sim.Building(1).Built);
            Assert.AreEqual(70f, Earned(battle), 0.5f);
        }

        [Test]
        public void Depot_StopsWithoutRangeAndResumes()
        {
            var rules = Rich();
            rules.Economy.Buildings[(int)BuildingType.Outpost].Health = 30f;
            var battle = Home(rules);
            var outpost = battle.Building(Blue, BuildingType.Outpost, 20, 40);
            battle.Building(Blue, BuildingType.Depot, Far.X, Far.Y);
            Assert.AreEqual(70f, Earned(battle), 0.5f);

            var enemy = battle.Spawn(Red, UnitType.Swordsmen, 30, 40);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, outpost)));
            battle.Run(10f);
            Assert.AreEqual(0f, battle.Sim.Building(outpost).Health);
            Assert.AreEqual(40f, Earned(battle), 0.5f);

            battle.Building(Blue, BuildingType.Outpost, 10, 30);
            Assert.AreEqual(70f, Earned(battle), 0.5f);
        }

        [Test]
        public void Site_HoldsOneDepot()
        {
            var battle = Home();
            var rejected = battle.Sim.RejectedCommands;
            battle.Sim.Enqueue(Place(BuildingType.Depot, Near.X, Near.Y));
            battle.Sim.Enqueue(Place(BuildingType.Depot, Near.X + 2, Near.Y));
            battle.Sim.Step();
            Assert.AreEqual(rejected + 1, battle.Sim.RejectedCommands);
            Assert.AreEqual(2, battle.Sim.BuildingCount);
            var cost = new EconomyRules()[BuildingType.Depot].Cost;
            Assert.AreEqual(10000f - cost, battle.Sim.Supply(Blue), 1f);
        }

        [Test]
        public void OtherBuildings_CannotCoverSite()
        {
            var battle = Home();
            Assert.IsFalse(battle.Accepts(Place(BuildingType.Barracks, Near.X, Near.Y)), "on it");
            Assert.IsFalse(battle.Accepts(Place(BuildingType.Barracks, Near.X + 4, Near.Y)), "over its edge");
            Assert.IsFalse(battle.Accepts(Place(BuildingType.Outpost, Far.X, Far.Y)), "outpost");
            Assert.IsTrue(battle.Accepts(Place(BuildingType.Barracks, Near.X + 8, Near.Y)), "beside it");
            Assert.IsTrue(battle.Accepts(Place(BuildingType.Depot, Near.X, Near.Y)), "still buildable");
        }

        [Test]
        public void SkirmishSites_AreSymmetricAndBuildable()
        {
            var map = AssetDatabase.LoadAssetAtPath<MapAsset>("Assets/_Game/Data/SkirmishMap.asset").ToDefinition();
            var rules = AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset").Rules;
            Assert.AreEqual(6, map.Sites.Count);
            foreach (var site in map.Sites)
            {
                CollectionAssert.Contains(map.Sites, -site);
                // The footprint and the free metre around it.
                for (var y = -3; y < 3; y++)
                for (var x = -3; x < 3; x++)
                    Assert.IsFalse(map.IsBlocked((int)site.X + map.Width / 2 + x, (int)site.Y + map.Height / 2 + y),
                        $"site {site}");
            }

            // Each side has a site it can take from the first second.
            var sim = new Simulation(1, map, rules);
            foreach (var command in MatchSetup.Opening(rules)) sim.Enqueue(command);
            sim.Step();
            for (byte player = 0; player < 2; player++)
            {
                var free = 0;
                for (var i = 0; i < sim.SiteCount; i++)
                    if (sim.CanPlace(new PlayerId(player), BuildingType.Depot, sim.Site(i))) free++;
                Assert.AreEqual(1, free, $"player {player}");
            }
        }

        [Test]
        public void RulesAsset_HasDepotNumbers()
        {
            var rules = AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/_Game/Data/CombatRules.asset").Rules;
            Assert.AreEqual(150f, rules.Economy[BuildingType.Depot].Cost);
            Assert.AreEqual(3f, rules.Economy.DepotIncomePerSecond);
        }
    }
}
