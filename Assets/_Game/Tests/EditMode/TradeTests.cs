using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;
using Vector2 = System.Numerics.Vector2;

namespace RTS.Tests
{
    /// <summary>Roads and the wagons on them.</summary>
    public class TradeTests
    {
        static CombatRules Rich()
        {
            var rules = new CombatRules();
            rules.Economy.StartingSupply = 10000f;
            return rules;
        }

        static Vector2 First(Battle battle, int building) => battle.Sim.RoadPoint(building, 0);

        static Vector2 Last(Battle battle, int building) =>
            battle.Sim.RoadPoint(building, battle.Sim.RoadLength(building) - 1);

        static void AssertPasses(Battle battle, int building, System.Predicate<Vector2> allowed)
        {
            for (var i = 1; i < battle.Sim.RoadLength(building); i++)
            for (var t = 0f; t <= 1f; t += 0.02f)
            {
                var point = Vector2.Lerp(battle.Sim.RoadPoint(building, i - 1), battle.Sim.RoadPoint(building, i), t);
                Assert.IsTrue(allowed(point), $"road passes {point}");
            }
        }

        [Test]
        public void Main_HasRoadToNearestEdge()
        {
            var battle = new Battle(Rich());
            var main = battle.Building(Blue, BuildingType.Main, 0, -45);
            Assert.GreaterOrEqual(battle.Sim.RoadLength(main), 2);
            Assert.AreEqual(-63.5f, First(battle, main).Y, 0.01f, "the south edge");
            Assert.AreEqual(0f, First(battle, main).X, 1f, "straight out");
            Assert.Less(Vector2.Distance(Last(battle, main), new Vector2(0, -45)), 5f);
        }

        [Test]
        public void Road_GoesAroundBlockedGround()
        {
            // A wall south of the base, open only far to the east.
            var blocked = new bool[128 * 128];
            for (var y = 6; y < 9; y++)
            for (var x = 20; x < 100; x++)
                blocked[y * 128 + x] = true;
            var map = new MapDefinition(128, 128, blocked);
            var battle = new Battle(Rich(), map);
            var main = battle.Building(Blue, BuildingType.Main, 0, -45);
            Assert.GreaterOrEqual(battle.Sim.RoadLength(main), 2);
            AssertPasses(battle, main,
                p => !map.IsBlocked((int)System.Math.Floor(p.X + 64), (int)System.Math.Floor(p.Y + 64)));
        }

        [Test]
        public void Outpost_GetsRoadOnlyWhenFinished()
        {
            var battle = new Battle(Rich());
            var main = battle.Building(Blue, BuildingType.Main, 0, -45);
            Assert.IsTrue(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Outpost, new Vector2(30, -10))));
            var outpost = battle.Sim.BuildingCount - 1;
            Assert.AreEqual(0, battle.Sim.RoadLength(outpost), "a foundation");
            var crew = battle.Spawn(Blue, UnitType.Builders, 30, -2, 2);
            Assert.IsTrue(battle.Accepts(new BuildCommand(Blue, crew, outpost)));
            battle.Run(40f);
            Assert.IsTrue(battle.Sim.Building(outpost).Built);
            Assert.AreEqual(First(battle, main), First(battle, outpost), "by way of the main road");
            Assert.Less(Vector2.Distance(Last(battle, outpost), new Vector2(30, -10)), 4f);
        }

        [Test]
        public void EnclosedOutpost_HasNoRoad()
        {
            // A ring of blocked cells with the outpost inside.
            var blocked = new bool[128 * 128];
            for (var y = 74; y <= 94; y++)
            for (var x = 74; x <= 94; x++)
                blocked[y * 128 + x] = y == 74 || y == 94 || x == 74 || x == 94;
            var battle = new Battle(Rich(), new MapDefinition(128, 128, blocked));
            battle.Building(Blue, BuildingType.Main, 0, -45);
            var outpost = battle.Building(Blue, BuildingType.Outpost, 20, 20);
            Assert.AreEqual(0, battle.Sim.RoadLength(outpost));
        }

        [Test]
        public void Road_CannotBeBuiltOn()
        {
            var battle = new Battle(Rich());
            battle.Building(Blue, BuildingType.Main, 0, -30);
            Assert.IsFalse(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(0, -45))),
                "on the road");
            Assert.IsTrue(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(8, -45))),
                "beside it");
        }

        [Test]
        public void Road_RunsStraightInTheOpen()
        {
            var battle = new Battle(Rich());
            battle.Building(Blue, BuildingType.Main, 0, -45);
            var outpost = battle.Building(Blue, BuildingType.Outpost, 31, -10);
            // The main road as far as the turn-off, then one straight run.
            Assert.LessOrEqual(battle.Sim.RoadLength(outpost), 4);
        }

        [Test]
        public void Road_LeavesSitesFree()
        {
            var site = new Vector2(0, -52);
            var battle = new Battle(Rich(), new MapDefinition(128, 128, new bool[128 * 128], new[] { site }));
            var main = battle.Building(Blue, BuildingType.Main, 0, -40);
            AssertPasses(battle, main,
                p => System.Math.Abs(p.X - site.X) > 2f || System.Math.Abs(p.Y - site.Y) > 2f);
            Assert.IsTrue(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Depot, site)));
        }

        static PlaceBuildingCommand Place(BuildingType type, float x, float y) =>
            new PlaceBuildingCommand(Blue, type, new Vector2(x, y));

        static Battle Home(out int main, CombatRules rules = null, float y = -45f)
        {
            var battle = new Battle(rules ?? Rich());
            main = battle.Building(Blue, BuildingType.Main, 0, y);
            return battle;
        }

        static float Earned(Battle battle, float seconds)
        {
            var start = battle.Sim.Supply(Blue);
            battle.Run(seconds);
            return battle.Sim.Supply(Blue) - start;
        }

        static CombatRules NoIncome()
        {
            var rules = Rich();
            rules.Economy.IncomePerSecond = 0f;
            return rules;
        }

        [Test]
        public void BuyWagon_ChargesAndStartsAtTheEdge()
        {
            var battle = Home(out var main, NoIncome());
            Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, main)));
            Assert.AreEqual(9900f, battle.Sim.Supply(Blue), 0.01f);
            Assert.AreEqual(1, battle.Sim.WagonCount);
            var wagon = battle.Sim.Wagon(0);
            Assert.AreEqual(200f, wagon.Health);
            Assert.AreEqual(main, wagon.Building);
            Assert.Less(Vector2.Distance(wagon.Position, First(battle, main)), 0.5f);
        }

        [Test]
        public void BuyWagon_Refused()
        {
            var battle = Home(out var main);
            var barracks = battle.Building(Blue, BuildingType.Barracks, 12, -45);
            var theirs = battle.Building(Red, BuildingType.Main, 0, 45);
            Assert.IsTrue(battle.Accepts(Place(BuildingType.Outpost, 30, 0)));
            var foundation = battle.Sim.BuildingCount - 1;
            Assert.IsFalse(battle.Accepts(new BuyWagonCommand(Blue, barracks)), "barracks");
            Assert.IsFalse(battle.Accepts(new BuyWagonCommand(Blue, theirs)), "enemy's");
            Assert.IsFalse(battle.Accepts(new BuyWagonCommand(Blue, foundation)), "unfinished");
            Assert.IsFalse(battle.Accepts(new BuyWagonCommand(Blue, 99)), "no such building");
            for (var i = 0; i < 3; i++) Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, main)));
            Assert.IsFalse(battle.Sim.CanBuyWagon(Blue, main));
            Assert.IsFalse(battle.Accepts(new BuyWagonCommand(Blue, main)), "a fourth");

            var rules = Rich();
            rules.Economy.StartingSupply = 50f;
            rules.Economy.IncomePerSecond = 0f;
            var poor = Home(out var home, rules);
            Assert.IsFalse(poor.Accepts(new BuyWagonCommand(Blue, home)), "too poor");
        }

        [Test]
        public void Delivery_PaysOncePerRoundTrip()
        {
            var battle = Home(out var main, NoIncome());
            var length = Vector2.Distance(First(battle, main), Last(battle, main));
            var oneWay = length / 4f;
            var load = 1.5f * 2f * oneWay;
            Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, main)));
            Assert.AreEqual(0f, Earned(battle, oneWay - 0.5f), 0.01f, "on the way");
            Assert.AreEqual(load, Earned(battle, 1f), 0.01f, "on arrival");
            Assert.AreEqual(0f, Earned(battle, oneWay * 2f - 1f), 0.01f, "going back and coming again");
            Assert.AreEqual(load, Earned(battle, 1f), 0.01f, "second arrival");
        }

        [Test]
        public void LongAndShortRoads_EarnTheSame()
        {
            var near = Home(out var a, NoIncome());
            var far = Home(out var b, NoIncome(), 0f);
            Assert.IsTrue(near.Accepts(new BuyWagonCommand(Blue, a)));
            Assert.IsTrue(far.Accepts(new BuyWagonCommand(Blue, b)));
            Assert.AreEqual(1.5f, Earned(near, 600f) / 600f, 0.1f);
            Assert.AreEqual(1.5f, Earned(far, 600f) / 600f, 0.1f);
        }

        [Test]
        public void ShortRoad_DoesNotPayEveryTick()
        {
            var battle = Home(out var main, NoIncome(), -61f);
            Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, main)));
            Assert.AreEqual(1.5f, Earned(battle, 100f) / 100f, 0.1f);
        }

        [Test]
        public void DestroyedBuilding_LosesItsWagons()
        {
            var rules = Rich();
            rules.Economy.Buildings[(int)BuildingType.Outpost].Health = 30f;
            var battle = Home(out _, rules);
            var outpost = battle.Building(Blue, BuildingType.Outpost, 30, 0);
            Assert.IsTrue(battle.Accepts(new BuyWagonCommand(Blue, outpost)));
            var enemy = battle.Spawn(Red, UnitType.Swordsmen, 40, 0);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, outpost)));
            battle.Run(10f);
            Assert.AreEqual(0f, battle.Sim.Building(outpost).Health);
            Assert.AreEqual(0f, battle.Sim.Wagon(0).Health);
        }

        [Test]
        public void RulesAsset_HasWagonNumbers()
        {
            var economy = UnityEditor.AssetDatabase
                .LoadAssetAtPath<RTS.Content.RulesAsset>("Assets/_Game/Data/CombatRules.asset").Rules.Economy;
            Assert.AreEqual(100f, economy.WagonCost);
            Assert.AreEqual(200f, economy.WagonHealth);
            Assert.AreEqual(4f, economy.WagonSpeed);
            Assert.AreEqual(1.5f, economy.WagonIncomePerSecond);
            Assert.AreEqual(3, economy.MaxWagons);
        }
    }
}
