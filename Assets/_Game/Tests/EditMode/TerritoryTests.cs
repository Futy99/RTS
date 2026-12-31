using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class TerritoryTests
    {
        static MapDefinition Map(float x = 0f) => new MapDefinition(128, 128, new bool[128 * 128],
            zones: new[] { new ZoneDefinition(new Vector2(x, 0f), 8f) });

        static Battle Peaceful(float zoneX = 0f) => new Battle(Harmless(), Map(zoneX));

        static ZoneState Zone(Battle battle) => battle.Sim.Zone(0);

        /// <summary>Runs until the zone reads as wanted, for at most a minute.</summary>
        static void RunUntil(Battle battle, System.Func<ZoneState, bool> wanted)
        {
            for (var i = 0; i < 60 * Simulation.TicksPerSecond && !wanted(Zone(battle)); i++) battle.Sim.Step();
            Assert.IsTrue(wanted(Zone(battle)), "never got there");
        }

        /// <summary>Blue takes the zone and walks off to the west.</summary>
        static SquadId TakeAndLeave(Battle battle)
        {
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f);
            RunUntil(battle, zone => zone.Owner == 0);
            battle.Move(blue, -40f, 0f);
            battle.Run(10f);
            return blue;
        }

        [Test]
        public void Capture_OneSquad_TakesZoneIn20Seconds()
        {
            var battle = Peaceful();
            battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f);
            battle.Run(19f);
            Assert.AreEqual(-1, Zone(battle).Owner);
            Assert.AreEqual(0, Zone(battle).Capturer);
            Assert.AreEqual(0.95f, Zone(battle).Progress, 0.01f);
            battle.Run(1.5f);
            Assert.AreEqual(0, Zone(battle).Owner);
            Assert.AreEqual(0f, Zone(battle).Progress);
            Assert.AreEqual(-1, Zone(battle).Capturer);
        }

        [Test]
        public void Capture_TwoSquads_IsNoFaster()
        {
            var battle = Peaceful();
            battle.Spawn(Blue, UnitType.Spearmen, 0f, 2f);
            battle.Spawn(Blue, UnitType.Swordsmen, 0f, -2f);
            battle.Run(19f);
            Assert.AreEqual(-1, Zone(battle).Owner);
        }

        [Test]
        public void Capture_EnemyInside_Freezes()
        {
            var battle = Peaceful();
            battle.Spawn(Blue, UnitType.Spearmen, -2f, 0f);
            battle.Run(10f);
            battle.Spawn(Red, UnitType.Spearmen, 2f, 0f);
            var progress = Zone(battle).Progress;
            Assert.IsTrue(Zone(battle).Contested);
            battle.Run(15f);
            Assert.AreEqual(progress, Zone(battle).Progress);
            Assert.AreEqual(-1, Zone(battle).Owner);
        }

        [Test]
        public void Capture_Builders_NeitherTakeNorContest()
        {
            var battle = Peaceful();
            battle.Spawn(Red, UnitType.Builders, 2f, 0f, 2);
            battle.Run(30f);
            Assert.AreEqual(-1, Zone(battle).Owner);
            Assert.AreEqual(0f, Zone(battle).Progress);
            battle.Spawn(Blue, UnitType.Spearmen, -2f, 0f);
            battle.Run(20.5f);
            Assert.AreEqual(0, Zone(battle).Owner);
        }

        [Test]
        public void Capture_AttackersLeave_ProgressRunsBack()
        {
            var battle = Peaceful();
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f);
            battle.Run(10f);
            battle.Move(blue, -40f, 0f);
            battle.Run(5f);
            var left = Zone(battle).Progress;
            battle.Run(1f);
            Assert.Less(Zone(battle).Progress, left);
            battle.Run(20f);
            Assert.AreEqual(0f, Zone(battle).Progress);
            Assert.AreEqual(-1, Zone(battle).Capturer);
        }

        [Test]
        public void Capture_SquadWipedOut_ProgressRunsBack()
        {
            var battle = new Battle(map: Map());
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f, 5);
            battle.Stance(blue, Stance.Hold);
            battle.Run(5f);
            // Archers shoot from outside the zone.
            var red = battle.Spawn(Red, UnitType.Archers, 22f, 0f, 100);
            battle.Stance(red, Stance.Hold);
            battle.Attack(red, blue);
            battle.Run(25f);
            Assert.AreEqual(0, battle[blue].Alive);
            Assert.AreEqual(0f, Zone(battle).Progress);
            Assert.AreEqual(-1, Zone(battle).Owner);
        }

        [Test]
        public void Zone_OwnerLeaves_StaysOwned()
        {
            var battle = Peaceful();
            TakeAndLeave(battle);
            battle.Run(60f);
            Assert.AreEqual(0, Zone(battle).Owner);
        }

        [Test]
        public void Zone_Owned_PassesThroughNeutral()
        {
            var battle = Peaceful();
            TakeAndLeave(battle);
            battle.Spawn(Red, UnitType.Spearmen, 0f, 0f);
            battle.Run(19f);
            Assert.AreEqual(0, Zone(battle).Owner);
            battle.Run(1.5f);
            Assert.AreEqual(-1, Zone(battle).Owner);
            battle.Run(20f);
            Assert.AreEqual(1, Zone(battle).Owner);
        }

        [Test]
        public void Zone_OwnerAlone_RestoresIt()
        {
            var battle = Peaceful();
            TakeAndLeave(battle);
            var red = battle.Spawn(Red, UnitType.Spearmen, 3f, 0f);
            battle.Run(10f);
            battle.Move(red, 40f, 0f);
            battle.Spawn(Blue, UnitType.Swordsmen, -6f, 0f);
            battle.Run(20f);
            Assert.AreEqual(0, Zone(battle).Owner);
            Assert.AreEqual(0f, Zone(battle).Progress);
        }

        [Test]
        public void Placement_InsideZone_Refused()
        {
            var battle = new Battle(map: Map());
            battle.Building(Blue, BuildingType.Main, 0f, -20f);
            var edge = 8f + new EconomyRules()[BuildingType.Barracks].Size * 0.5f;
            Command Place(float y) => new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(0f, y));
            Assert.IsFalse(battle.Accepts(Place(-edge + 1f)), "into the zone");
            Assert.IsTrue(battle.Accepts(Place(-edge - 1f)), "clear of it");
        }

        static MapDefinition Skirmish2() => UnityEditor.AssetDatabase
            .LoadAssetAtPath<RTS.Content.MapAsset>("Assets/_Game/Data/SkirmishMap.asset").ToDefinition();

        [Test]
        public void SkirmishZones_AreSymmetricAndOpen()
        {
            var map = Skirmish2();
            Assert.AreEqual(3, map.Zones.Count);
            foreach (var zone in map.Zones)
            {
                var mirrored = false;
                foreach (var other in map.Zones) mirrored |= other.Centre == -zone.Centre && other.Radius == zone.Radius;
                Assert.IsTrue(mirrored, $"zone {zone.Centre}");
                Assert.IsFalse(map.IsBlocked((int)zone.Centre.X + map.Width / 2, (int)zone.Centre.Y + map.Height / 2),
                    $"zone {zone.Centre}");
            }
        }

        [Test]
        public void SkirmishMap_MiddleCrossing_IsUsed()
        {
            var battle = new Battle(map: Skirmish2());
            var blue = battle.Spawn(Blue, UnitType.Spearmen, 0f, -15f);
            battle.Move(blue, 0f, 15f);
            // The way round by a side bridge is more than twice as long.
            battle.Run(10f);
            Assert.Less(Vector2.Distance(battle[blue].Position, new Vector2(0f, 15f)), 1f);
        }

        [Test]
        public void Map_WithoutZones_HasNone()
        {
            var battle = new Battle();
            battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f);
            battle.Run(1f);
            Assert.AreEqual(0, battle.Sim.ZoneCount);
        }

        [Test]
        public void StateHash_IncludesZones()
        {
            ulong Play(float zoneX)
            {
                var battle = Peaceful(zoneX);
                battle.Spawn(Blue, UnitType.Spearmen, 0f, 0f);
                battle.Run(30f);
                return battle.Sim.StateHash();
            }

            Assert.AreEqual(Play(0f), Play(0f));
            Assert.AreNotEqual(Play(0f), Play(40f));
        }
    }
}
