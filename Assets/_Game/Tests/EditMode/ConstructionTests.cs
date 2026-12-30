using System.Numerics;
using NUnit.Framework;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    /// <summary>Foundations and the builder crews that raise them.</summary>
    public class ConstructionTests
    {
        const int Barracks = 1; // placed right after the main building

        static readonly float BuildSeconds = new EconomyRules()[BuildingType.Barracks].BuildSeconds;
        static readonly float MaxHealth = new EconomyRules()[BuildingType.Barracks].Health;

        static Battle Founded(CombatRules rules = null, MapDefinition map = null)
        {
            var battle = new Battle(rules, map);
            battle.Building(Blue, BuildingType.Main, -30, 0);
            Assert.IsTrue(battle.Accepts(new PlaceBuildingCommand(Blue, BuildingType.Barracks, new Vector2(-20, 0))));
            return battle;
        }

        static SquadId Crew(Battle battle, float x, float y) => battle.Spawn(Blue, UnitType.Builders, x, y, 2);

        static void Build(Battle battle, SquadId crew) =>
            Assert.IsTrue(battle.Accepts(new BuildCommand(Blue, crew, Barracks)));

        static int TicksToFinish(Battle battle)
        {
            // Bounded: an endless loop here freezes the Editor when construction is broken.
            for (var i = 0; i < 2000 && battle.Sim.Building(Barracks).BuildProgress <= 0f; i++) battle.Sim.Step();
            var ticks = 1;
            while (!battle.Sim.Building(Barracks).Built && ticks < 2000)
            {
                battle.Sim.Step();
                ticks++;
            }
            return ticks;
        }

        // Blue builders that survive, so only the building takes the damage.
        static CombatRules ToughBuilders()
        {
            var rules = new CombatRules();
            rules[UnitType.Builders].Health = 100000f;
            return rules;
        }

        [Test]
        public void Foundation_StartsAtOneHealthAndStaysUnbuilt()
        {
            var battle = Founded();
            battle.Run(60f);
            var building = battle.Sim.Building(Barracks);
            Assert.AreEqual(1f, building.Health);
            Assert.AreEqual(0f, building.BuildProgress);
            Assert.IsFalse(building.Built);
        }

        [Test]
        public void Crew_BuildsInBuildSeconds()
        {
            var battle = Founded();
            Build(battle, Crew(battle, -20, 10));
            Assert.AreEqual(BuildSeconds * Simulation.TicksPerSecond, TicksToFinish(battle), 2);
            Assert.AreEqual(MaxHealth, battle.Sim.Building(Barracks).Health, 1f);
        }

        [Test]
        public void TwoCrews_BuildTwiceAsFast()
        {
            var battle = Founded();
            var first = Crew(battle, -20, 6);
            var second = Crew(battle, -20, -6);
            Build(battle, first);
            Build(battle, second);
            // The crews need not arrive on the same tick.
            battle.Run(BuildSeconds * 0.5f + 3f);
            Assert.IsTrue(battle.Sim.Building(Barracks).Built);
        }

        [Test]
        public void CrewCalledAway_KeepsProgress()
        {
            var battle = Founded();
            var crew = Crew(battle, -20, 5);
            Build(battle, crew);
            battle.Run(8f);
            battle.Move(crew, -20, 30);
            battle.Sim.Step();
            var progress = battle.Sim.Building(Barracks).BuildProgress;
            Assert.Greater(progress, 0.2f);
            battle.Run(10f);
            Assert.AreEqual(progress, battle.Sim.Building(Barracks).BuildProgress);
            Assert.AreEqual(-1, battle[crew].TargetBuilding);
        }

        [Test]
        public void Damage_SurvivesFurtherBuilding()
        {
            var battle = Founded(ToughBuilders());
            var crew = Crew(battle, -20, 5);
            Build(battle, crew);
            battle.Run(10f);
            var enemy = battle.Spawn(Red, UnitType.Swordsmen, -10, 0, 4);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, Barracks)));
            battle.Run(5f);
            battle.Move(enemy, 30, 0);
            battle.Run(20f);
            var building = battle.Sim.Building(Barracks);
            Assert.IsTrue(building.Built);
            Assert.Less(building.Health, MaxHealth - 20f);
        }

        [Test]
        public void Build_RefusesWrongTargets()
        {
            var battle = Founded();
            var spears = battle.Spawn(Blue, UnitType.Spearmen, -30, 20);
            var theirs = battle.Spawn(Red, UnitType.Builders, 30, 0, 2);
            var crew = Crew(battle, -30, 12);
            Assert.IsFalse(battle.Accepts(new BuildCommand(Blue, spears, Barracks)), "not builders");
            Assert.IsFalse(battle.Accepts(new BuildCommand(Red, theirs, Barracks)), "enemy building");
            Assert.IsFalse(battle.Accepts(new BuildCommand(Blue, crew, 0)), "finished");
            Assert.IsFalse(battle.Accepts(new BuildCommand(Blue, crew, 99)), "missing");

            var enemy = battle.Spawn(Red, UnitType.Swordsmen, -14, 0, 4);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, Barracks)));
            battle.Run(5f);
            Assert.AreEqual(0f, battle.Sim.Building(Barracks).Health);
            Assert.IsFalse(battle.Accepts(new BuildCommand(Blue, crew, Barracks)), "destroyed");
        }

        [Test]
        public void FoundationDestroyed_FreesCrew()
        {
            var battle = Founded(ToughBuilders());
            var crew = Crew(battle, -20, 5);
            Build(battle, crew);
            Assert.AreEqual(Barracks, battle[crew].TargetBuilding);
            var enemy = battle.Spawn(Red, UnitType.Swordsmen, -14, 0, 20);
            Assert.IsTrue(battle.Accepts(new AttackBuildingCommand(Red, enemy, Barracks)));
            battle.Run(15f);
            Assert.AreEqual(0f, battle.Sim.Building(Barracks).Health);
            Assert.AreEqual(-1, battle[crew].TargetBuilding);
        }

        [Test]
        public void UnreachableFoundation_DoesNotStall()
        {
            // A closed pocket, 10 m across, around the foundation at (-20, 0).
            var blocked = new bool[128 * 128];
            for (var i = -5; i <= 5; i++)
            {
                blocked[(64 - 5) * 128 + 44 + i] = true;
                blocked[(64 + 5) * 128 + 44 + i] = true;
                blocked[(64 + i) * 128 + 39] = true;
                blocked[(64 + i) * 128 + 49] = true;
            }
            var battle = Founded(map: new MapDefinition(128, 128, blocked));
            var crew = Crew(battle, -20, 25);
            Build(battle, crew);
            battle.Run(30f);
            Assert.AreEqual(0f, battle.Sim.Building(Barracks).BuildProgress);
            battle.Move(crew, -20, 30);
            battle.Run(10f);
            Assert.Less(Vector2.Distance(battle[crew].Position, new Vector2(-20, 30)), 1f);
        }
    }
}
