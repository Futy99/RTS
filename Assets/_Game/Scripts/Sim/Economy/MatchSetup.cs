using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>The opening of a 1v1 skirmish: player 0 in the south, player 1 in the north.</summary>
    public static class MatchSetup
    {
        public const float BaseDistance = 45f;

        public static IEnumerable<Command> Opening(CombatRules rules)
        {
            for (byte i = 0; i < 2; i++)
            {
                var player = new PlayerId(i);
                var north = i == 0 ? -1f : 1f;
                yield return new SpawnBuildingCommand(player, BuildingType.Main,
                    new Vector2(0f, north * BaseDistance));
                var facing = new Vector2(0f, -north);
                yield return new SpawnSquadCommand(player, new Vector2(north * 6f, north * (BaseDistance - 10f)), facing,
                    rules[UnitType.Spearmen].SquadSize, UnitType.Spearmen);
                yield return new SpawnSquadCommand(player, new Vector2(-north * 6f, north * (BaseDistance - 10f)), facing,
                    rules[UnitType.Swordsmen].SquadSize, UnitType.Swordsmen);
                yield return new SpawnSquadCommand(player, new Vector2(north * 13f, north * BaseDistance), facing,
                    rules[UnitType.Builders].SquadSize, UnitType.Builders);
            }
        }
    }
}
