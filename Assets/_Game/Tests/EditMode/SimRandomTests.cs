using NUnit.Framework;
using RTS.Sim;

namespace RTS.Tests
{
    public class SimRandomTests
    {
        [Test]
        public void SmallSeeds_FirstDrawsSpreadAcrossRange()
        {
            var total = 0f;
            for (uint seed = 1; seed <= 200; seed++) total += new SimRandom(seed).Range(0f, 1f);
            Assert.AreEqual(0.5f, total / 200f, 0.1f);
        }
    }
}
