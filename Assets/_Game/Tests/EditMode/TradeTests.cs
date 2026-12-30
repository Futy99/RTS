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
        public void Road_LeavesSitesFree()
        {
            var site = new Vector2(0, -52);
            var battle = new Battle(Rich(), new MapDefinition(128, 128, new bool[128 * 128], new[] { site }));
            var main = battle.Building(Blue, BuildingType.Main, 0, -40);
            AssertPasses(battle, main,
                p => System.Math.Abs(p.X - site.X) > 2f || System.Math.Abs(p.Y - site.Y) > 2f);
            Assert.IsTrue(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Depot, site)));
        }
    }
}
