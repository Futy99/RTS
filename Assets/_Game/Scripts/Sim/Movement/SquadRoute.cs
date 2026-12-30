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
        const float ProbeStep = 0.25f;

        /// <summary>The path a move order gives a squad. See <see cref="Pathfinder.Find"/>.</summary>
        public static bool Find(Pathfinder pathfinder, Vector2 from, Vector2 to, FormationType formation, int count,
            List<Vector2> path)
        {
            var width = Formation.Width(formation, count, MovementSettings.Spacing);
            return pathfinder.Find(from, to, width * 0.5f + 0.5f, path);
        }

        /// <summary>
        /// How wide the formation can be here, and where its centre goes. Room is measured across the facing, so a
        /// squad beside water or a wall shifts away from it and keeps its width.
        /// </summary>
        /// <param name="stationary">Also shift forward or back to keep the ranks out of obstacles.</param>
        public static void Layout(NavGrid grid, Vector2 position, Vector2 facing, FormationType formation, int count,
            bool stationary, out int columns, out Vector2 centre)
        {
            var spacing = Formation.Spacing(formation, MovementSettings.Spacing);
            var preferred = Formation.PreferredColumns(formation, count);
            var right = new Vector2(facing.Y, -facing.X);
            var reach = (preferred - 1) * spacing + ProbeStep;
            var toRight = Free(grid, position, right, reach);
            var toLeft = Free(grid, position, -right, reach);
            columns = Math.Max(1, Math.Min(preferred, (int)((toLeft + toRight) / spacing) + 1));
            centre = position + right * Shift((columns - 1) * spacing * 0.5f, toRight, toLeft);
            if (!stationary || count == 0) return;

            var halfDepth = ((count + columns - 1) / columns - 1) * spacing * 0.5f;
            var ahead = Free(grid, centre, facing, halfDepth * 2f + ProbeStep);
            var behind = Free(grid, centre, -facing, halfDepth * 2f + ProbeStep);
            centre += facing * Shift(halfDepth, ahead, behind);
        }

        static float Free(NavGrid grid, Vector2 from, Vector2 direction, float max)
        {
            for (var distance = ProbeStep; distance <= max; distance += ProbeStep)
                if (!grid.IsWalkable(from + direction * distance))
                    return distance - ProbeStep;
            return max;
        }

        // How far to move towards the positive side so that "half" fits on both sides.
        static float Shift(float half, float positive, float negative)
        {
            if (positive + negative < half * 2f) return (positive - negative) * 0.5f;
            if (half > negative) return half - negative;
            return half > positive ? positive - half : 0f;
        }

        public static Vector2 Slot(Vector2 centre, Vector2 facing, FormationType formation, int index, int count,
            int maxColumns)
        {
            var local = Formation.Slot(formation, index, count, maxColumns, MovementSettings.Spacing);
            var right = new Vector2(facing.Y, -facing.X);
            return centre + right * local.X + facing * local.Y;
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
