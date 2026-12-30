using System.Collections.Generic;
using NUnit.Framework;
using RTS.AI;
using RTS.Sim;
using static RTS.Tests.Battle;

namespace RTS.Tests
{
    public class OpponentTests
    {
        static (Battle battle, SquadId blue, SquadId red) Setup()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Spearmen, -40, 0);
            var red = battle.Spawn(Red, UnitType.Swordsmen, 40, 0);
            return (battle, blue, red);
        }

        static List<Command> Play(SimpleOpponent opponent, Battle battle, float seconds)
        {
            var issued = new List<Command>();
            for (var t = 0; t < seconds * Simulation.TicksPerSecond; t++)
            {
                opponent.Think(battle.Sim, command =>
                {
                    issued.Add(command);
                    battle.Sim.Enqueue(command);
                });
                battle.Sim.Step();
            }
            return issued;
        }

        [Test]
        public void Opponent_WaitsThenAttacks()
        {
            var (battle, blue, red) = Setup();
            var opponent = new SimpleOpponent(Red);
            Assert.IsEmpty(Play(opponent, battle, SimpleOpponent.GraceSeconds - 1f));
            Assert.IsNotEmpty(Play(opponent, battle, 3f));
            Assert.AreEqual(blue.Value, battle[red].Target);
        }

        [Test]
        public void Opponent_OnlyCommandsOwnSquads_AndBeatsIdlePlayer()
        {
            var battle = new Battle();
            var blue = battle.Spawn(Blue, UnitType.Archers, -40, 0);
            battle.Spawn(Red, UnitType.Swordsmen, 40, -10);
            battle.Spawn(Red, UnitType.Cavalry, 40, 10, 12);
            var issued = Play(new SimpleOpponent(Red), battle, 90f);
            foreach (var command in issued) Assert.AreEqual(Red, command.Player);
            Assert.AreEqual(0, battle[blue].Alive);
            Assert.AreEqual(0, battle.Sim.RejectedCommands);
        }
    }
}
