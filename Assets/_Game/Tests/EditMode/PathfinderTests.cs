using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class PathfinderTests
    {
        static List<Vector2> Find(MapDefinition map, Vector2 from, Vector2 to, bool expected = true, float clearance = 0)
        {
            var path = new List<Vector2>();
            var found = new Pathfinder(new NavGrid(map)).Find(from, to, clearance, path);
            Assert.AreEqual(expected, found);
            return path;
        }

        static void AssertWalkable(MapDefinition map, Vector2 from, List<Vector2> path)
        {
            var grid = new NavGrid(map);
            foreach (var point in path)
            {
                for (var t = 0f; t <= 1f; t += 0.01f)
                    Assert.IsTrue(grid.IsWalkable(Vector2.Lerp(from, point, t)), $"blocked between {from} and {point}");
                from = point;
            }
        }

        [Test]
        public void Find_CrossesBridge()
        {
            var map = TestMaps.Divided(40, 40, 6, 4);
            var from = new Vector2(-12, 14);
            var path = Find(map, from, new Vector2(12, 14));
            Assert.AreEqual(new Vector2(12, 14), path[path.Count - 1]);
            AssertWalkable(map, from, path);
        }

        [Test]
        public void Find_NoCornerCutting()
        {
            var map = MapDefinition.FromRows(".#", "#.");
            Find(map, new Vector2(-0.5f, 0.5f), new Vector2(0.5f, -0.5f), false);
        }

        [Test]
        public void Find_PrefersWideRoute()
        {
            // A 2 m gap straight ahead and a 10 m gap a little to the north.
            var rows = new string[30];
            for (var i = 0; i < rows.Length; i++)
            {
                var open = i == 14 || i == 15 || (i >= 1 && i <= 10);
                rows[i] = "..............." + (open ? "." : "#") + "..............";
            }
            var path = Find(MapDefinition.FromRows(rows), new Vector2(-10, 0), new Vector2(10, 0), true, 4);
            Assert.IsTrue(path.Exists(p => p.Y > 3), "should detour through the wide gap");
        }

        [Test]
        public void Find_Unreachable_EndsNearest()
        {
            var map = TestMaps.Divided(20, 20, 2, 0);
            var path = Find(map, new Vector2(-6, 0), new Vector2(6, 0), false);
            Assert.Less(path[path.Count - 1].X, -0.9f);
            Assert.Greater(path[path.Count - 1].X, -2.5f);
        }

        [Test]
        public void Find_SameInput_SamePath()
        {
            var map = TestMaps.Divided(40, 40, 6, 4);
            CollectionAssert.AreEqual(Find(map, new Vector2(-12, 9), new Vector2(12, -9)),
                Find(map, new Vector2(-12, 9), new Vector2(12, -9)));
        }
    }
}
