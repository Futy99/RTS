using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class CommandTests
    {
        static readonly Command[] Samples =
        {
            new SpawnSquadCommand(new PlayerId(3), new Vector2(1.5f, -2), Vector2.UnitX, 40, UnitType.Cavalry),
            new MoveSquadCommand(new PlayerId(1), new SquadId(7), new Vector2(-4, 9.25f), Vector2.UnitX),
            new SetFormationCommand(new PlayerId(2), new SquadId(3), FormationType.Wedge),
            new AttackSquadCommand(new PlayerId(1), new SquadId(4), new SquadId(9)),
            new SetStanceCommand(new PlayerId(0), new SquadId(2), Stance.Hold),
            new SpawnBuildingCommand(new PlayerId(1), BuildingType.Main, new Vector2(3, -8)),
            new PlaceBuildingCommand(new PlayerId(0), BuildingType.Barracks, new Vector2(-6, 2)),
            new RecruitCommand(new PlayerId(1), 3, UnitType.Archers),
            new AttackBuildingCommand(new PlayerId(0), new SquadId(5), 1),
            new BuildCommand(new PlayerId(1), new SquadId(6), 2),
            new BuyWagonCommand(new PlayerId(1), 4),
            new AttackWagonCommand(new PlayerId(0), new SquadId(8), 2),
        };

        [Test]
        public void Serialize_EveryCommandType_HasASample()
        {
            var all = typeof(Command).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(Command).IsAssignableFrom(t));
            CollectionAssert.AreEquivalent(all.ToArray(), Samples.Select(c => c.GetType()).ToArray());
        }

        [Test]
        public void Serialize_RoundTrip_PreservesData()
        {
            foreach (var command in Samples)
            {
                var bytes = CommandSerializer.Serialize(command);
                var copy = CommandSerializer.Deserialize(bytes);
                Assert.AreEqual(command.GetType(), copy.GetType());
                Assert.AreEqual(command.Player, copy.Player);
                CollectionAssert.AreEqual(bytes, CommandSerializer.Serialize(copy));
            }
            var move = (MoveSquadCommand)CommandSerializer.Deserialize(CommandSerializer.Serialize(Samples[1]));
            Assert.AreEqual(7, move.Squad.Value);
            Assert.AreEqual(new Vector2(-4, 9.25f), move.Destination);
        }
    }
}
