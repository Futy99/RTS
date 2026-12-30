using System.Numerics;
using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class NavGridTests
    {
        [Test]
        public void FromRows_OrientsNorthUp()
        {
            var grid = new NavGrid(MapDefinition.FromRows("#.", ".."));
            Assert.IsFalse(grid.IsWalkable(new Vector2(-0.5f, 0.5f)));
            Assert.IsTrue(grid.IsWalkable(new Vector2(-0.5f, -0.5f)));
        }

        [Test]
        public void Clearance_GrowsAwayFromWalls()
        {
            var grid = new NavGrid(MapDefinition.Open(20, 20));
            Assert.Greater(grid.Clearance(Vector2.Zero), grid.Clearance(new Vector2(-9.5f, 0)));
        }

        [Test]
        public void OutsideMap_NotWalkable()
        {
            var grid = new NavGrid(MapDefinition.Open(4, 4));
            Assert.IsFalse(grid.IsWalkable(new Vector2(10, 0)));
        }

        [Test]
        public void NearestWalkable_FromWater_ReturnsShore()
        {
            var grid = new NavGrid(MapDefinition.FromRows(".##..", ".##..", ".##.."));
            var point = grid.NearestWalkable(new Vector2(0.2f, 0));
            Assert.IsTrue(grid.IsWalkable(point));
            Assert.Less(Vector2.Distance(point, new Vector2(0.2f, 0)), 1.5f);
        }
    }
}
