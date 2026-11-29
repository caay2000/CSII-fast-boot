using FastBoot.Core;
using Xunit;

namespace FastBoot.Tests
{
    public class LoadTimingsTests
    {
        [Fact]
        public void SummaryAddsUpTheParts()
        {
            var t = new LoadTimings();
            t.Loaded("pdx:1", "A", 1000, true);
            t.Loaded("pdx:1", "A", 500, false);
            t.LoadFailed("pdx:2", 500);
            t.Added(1000);
            t.Waited(4000, 80);

            string summary = t.Summary("Measure", 10000);

            Assert.Equal(3, t.Assets);
            Assert.Equal(1, t.Prefabs);
            Assert.Equal(1, t.Failed);
            Assert.Contains("Loaded 3 prefab assets (1 prefabs, 1 failed) in 10.0 s, mode Measure.", summary);
            Assert.Contains("Loading 2.0 s, adding 1.0 s, waiting 4.0 s in 1 waits of 80 frames in total (50.0 ms per frame), other 3.0 s.", summary);
        }

        [Fact]
        public void SummaryWithoutWaitsHasNoFrameTime()
        {
            Assert.Contains("(0.0 ms per frame)", new LoadTimings().Summary("Fast", 0));
        }

        [Fact]
        public void TopPacksAreTheSlowestFirst()
        {
            var t = new LoadTimings();
            t.Loaded("pdx:1", "Fast pack", 100, true);
            t.Loaded("pdx:2", "Slow pack", 3000, true);
            t.Loaded("pdx:2", null, 1000, true);
            t.Loaded("game", null, 2000, true);

            var lines = t.TopPacks(2).Split('\n');

            Assert.Equal(3, lines.Length);
            Assert.Contains("(3 packs, loading time only)", lines[0]);
            Assert.Contains("4.0 s", lines[1]);
            Assert.Contains("2 assets  pdx:2 Slow pack", lines[1]);
            Assert.EndsWith("game", lines[2]);
        }

        [Fact]
        public void LaterNameFillsAMissingOne()
        {
            var t = new LoadTimings();
            t.Loaded("pdx:3", null, 10, true);
            t.Loaded("pdx:3", "Named", 10, true);

            Assert.EndsWith("pdx:3 Named", t.TopPacks(1).Split('\n')[1]);
        }

        [Fact]
        public void FailuresCountInTheirPack()
        {
            var t = new LoadTimings();
            t.LoadFailed("pdx:4", 2000);
            t.Loaded("pdx:5", "Other", 10, true);

            Assert.Equal(1, t.Failed);
            Assert.Equal(1, t.Prefabs);
            Assert.Contains("1 assets  pdx:4", t.TopPacks(1).Split('\n')[1]);
        }

        [Fact]
        public void AssetsWithoutPackCountOnlyInTotals()
        {
            var t = new LoadTimings();
            t.Loaded(null, null, 10, true);

            Assert.Equal(0, t.PackCount);
            Assert.Equal(1, t.Assets);
        }
    }
}
