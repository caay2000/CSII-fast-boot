using System.Collections.Generic;
using System.Linq;
using FastBoot.Core;
using Xunit;

namespace FastBoot.Tests
{
    public class DiskReportTests
    {
        static Playsets Sets() => new Playsets
        {
            Enabled = new HashSet<string> { "1" },
            Active = new HashSet<string> { "1", "2" },
            Any = new HashSet<string> { "1", "2", "3" },
        };

        [Fact]
        public void CachedModsAreClassifiedByPlaysetAndOldVersionsAreStale()
        {
            var mods = ModCache.Classify(new[] { ("1_3", 10L, 1), ("1_5", 20L, 1), ("2_1", 5L, 1), ("3_1", 5L, 1), ("4_2", 5L, 1), ("backtrace", 1L, 1) }, Sets());

            Assert.True(mods.Single(m => m.Folder == "1_3").Stale);
            Assert.False(mods.Single(m => m.Folder == "1_5").Stale);
            Assert.Equal(CacheStatus.Enabled, mods.Single(m => m.Folder == "1_5").Status);
            Assert.Equal(CacheStatus.DisabledInActivePlayset, mods.Single(m => m.Folder == "2_1").Status);
            Assert.Equal(CacheStatus.OtherPlayset, mods.Single(m => m.Folder == "3_1").Status);
            Assert.Equal(CacheStatus.NoPlayset, mods.Single(m => m.Folder == "4_2").Status);
            Assert.Equal(CacheStatus.NotAMod, mods.Single(m => m.Folder == "backtrace").Status);
        }

        [Fact]
        public void VersionsAreComparedAsNumbers()
        {
            var mods = ModCache.Classify(new[] { ("7_9", 1L, 1), ("7_10", 1L, 1) }, Sets());

            Assert.True(mods.Single(m => m.Folder == "7_9").Stale);
            Assert.False(mods.Single(m => m.Folder == "7_10").Stale);
        }

        [Fact]
        public void DuplicatesAreFilesWithTheSameNameAndSizeAboveTheMinimum()
        {
            var files = new[]
            {
                ("Tex.png", 5_000_000L, "pdx_mods", "a/Tex.png"),
                ("tex.PNG", 5_000_000L, "ModsData/ExtraAssetsImporter", "b/tex.PNG"),
                ("Tex.png", 4_000_000L, "pdx_mods", "c/Tex.png"),
                ("small.png", 10L, "pdx_mods", "d/small.png"),
                ("small.png", 10L, "ModsData", "e/small.png"),
            };

            var groups = Duplicates.Find(files, 1_000_000);

            var group = Assert.Single(groups);
            Assert.Equal(5_000_000L, group.Wasted);
            var place = Assert.Single(Duplicates.ByPlaces(groups));
            Assert.Equal("ModsData/ExtraAssetsImporter + pdx_mods", place.Places);
        }

        [Fact]
        public void FrameStatsCountSlowFrames()
        {
            var stats = new FrameStats();
            stats.Add(16);
            stats.Add(250);

            Assert.Equal(2, stats.Frames);
            Assert.Contains("1 frames over 100 ms", stats.Summary());
        }
    }
}
