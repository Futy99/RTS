using System;
using System.Numerics;

namespace RTS.Sim
{
    public enum FormationType : byte
    {
        Line,
        Loose,
        Wedge,
        Square,
        ShieldWall,
        SpearWall,
    }

    /// <summary>Formation shapes. Slots are local: x to the right, y forward, centred on the squad.</summary>
    public static class Formation
    {
        public static float Spacing(FormationType type, float spacing) =>
            type == FormationType.Loose ? spacing * 2f : IsWall(type) ? spacing * 0.75f : spacing;

        public static bool IsWall(FormationType type) =>
            type == FormationType.ShieldWall || type == FormationType.SpearWall;

        public static int PreferredColumns(FormationType type, int count)
        {
            switch (type)
            {
                case FormationType.Square:
                    return (int)Math.Ceiling(Math.Sqrt(count));
                case FormationType.ShieldWall:
                case FormationType.SpearWall:
                    return (int)Math.Ceiling(count * 0.5f);
                case FormationType.Wedge:
                    return 2 * (int)Math.Ceiling(Math.Sqrt(count)) - 1;
                default:
                    return (int)Math.Ceiling(Math.Sqrt(count * 2));
            }
        }

        public static float Width(FormationType type, int count, float spacing) =>
            (PreferredColumns(type, count) - 1) * Spacing(type, spacing);

        public static Vector2 Slot(FormationType type, int index, int count, int maxColumns, float spacing)
        {
            var columns = Math.Max(1, Math.Min(maxColumns, PreferredColumns(type, count)));
            int row, inRow, column, rows;
            if (type == FormationType.Wedge)
            {
                // Rows of 1, 3, 5... up to the column limit.
                rows = 0;
                row = inRow = column = 0;
                for (var placed = 0; placed < count; rows++)
                {
                    var size = Math.Min(Math.Min(2 * rows + 1, columns), count - placed);
                    if (index >= placed && index < placed + size)
                    {
                        row = rows;
                        inRow = size;
                        column = index - placed;
                    }
                    placed += size;
                }
            }
            else
            {
                rows = (count + columns - 1) / columns;
                row = index / columns;
                column = index % columns;
                inRow = Math.Min(columns, count - row * columns);
            }

            var gap = Spacing(type, spacing);
            return new Vector2((column - (inRow - 1) * 0.5f) * gap, ((rows - 1) * 0.5f - row) * gap);
        }
    }
}
