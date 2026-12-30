using RTS.Sim;

namespace RTS.Tests
{
    static class TestMaps
    {
        /// <summary>A north-south band of blocked cells in the middle with one opening.</summary>
        public static MapDefinition Divided(int width, int height, int bandWidth, int openingWidth)
        {
            var blocked = new bool[width * height];
            var openingStart = (height - openingWidth) / 2;
            for (var y = 0; y < height; y++)
            {
                if (y >= openingStart && y < openingStart + openingWidth) continue;
                for (var x = (width - bandWidth) / 2; x < (width + bandWidth) / 2; x++)
                    blocked[y * width + x] = true;
            }
            return new MapDefinition(width, height, blocked);
        }
    }
}
