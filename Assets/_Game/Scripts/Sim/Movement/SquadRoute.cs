using System;
using System.Collections.Generic;
using System.Numerics;

namespace RTS.Sim
{
    /// <summary>
    /// Where a squad ends up and how it stands there. The simulation and the client's order preview both use this,
    /// so they can't disagree.
    /// </summary>
    public static class SquadRoute
    {
        /// <summary>The path a move order gives a squad. See <see cref="Pathfinder.Find"/>.</summary>
        public static bool Find(Pathfinder pathfinder, Vector2 from, Vector2 to, FormationType formation, int count,
            List<Vector2> path)
        {
            var width = Formation.Width(formation, count, MovementSettings.Spacing);
            return pathfinder.Find(from, to, width * 0.5f + 0.5f, path);
        }

        /// <summary>The widest the formation can be with this much room on each side.</summary>
        public static int Columns(float clearance, FormationType formation) =>
            Math.Max(1, (int)(2f * clearance / Formation.Spacing(formation, MovementSettings.Spacing)) + 1);

        public static Vector2 Slot(Vector2 position, Vector2 facing, FormationType formation, int index, int count,
            int maxColumns)
        {
            var local = Formation.Slot(formation, index, count, maxColumns, MovementSettings.Spacing);
            var right = new Vector2(facing.Y, -facing.X);
            return position + right * local.X + facing * local.Y;
        }

        /// <summary>The facing a squad has after walking a path, when the order didn't give one.</summary>
        public static Vector2 FacingAfter(Vector2 from, IReadOnlyList<Vector2> path, Vector2 facing)
        {
            foreach (var waypoint in path)
            {
                var offset = waypoint - from;
                if (offset.LengthSquared() > 0.01f) facing = Vector2.Normalize(offset);
                from = waypoint;
            }
            return facing;
        }
    }
}
