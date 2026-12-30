using System.Numerics;
using RTS.Sim;

namespace RTS.Tests
{
    /// <summary>Helpers for matches with buildings.</summary>
    static class Skirmish
    {
        public static int Building(this Battle battle, PlayerId owner, BuildingType type, float x, float y)
        {
            battle.Sim.Enqueue(new SpawnBuildingCommand(owner, type, new Vector2(x, y)));
            battle.Sim.Step();
            return battle.Sim.BuildingCount - 1;
        }

        /// <summary>Sends one command and says whether the simulation took it.</summary>
        public static bool Accepts(this Battle battle, Command command)
        {
            var rejected = battle.Sim.RejectedCommands;
            battle.Sim.Enqueue(command);
            battle.Sim.Step();
            return battle.Sim.RejectedCommands == rejected;
        }

        public static void Wait(this Battle battle, float supply)
        {
            while (battle.Sim.Supply(Battle.Blue) < supply) battle.Sim.Step();
        }
    }
}
