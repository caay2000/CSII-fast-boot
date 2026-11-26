using System.Collections.Generic;
using FastBoot.Core;
using Xunit;

namespace FastBoot.Tests
{
    public class LoadPacerTests
    {
        static List<int> Run(LoadPacer pacer, IEnumerable<double> times)
        {
            var waits = new List<int>();
            pacer.Resumed(0);
            foreach (double t in times)
            {
                int frames = pacer.FramesAfterPrefab(t);
                waits.Add(frames);
                if (frames > 0)
                {
                    pacer.Resumed(t);
                }
            }

            return waits;
        }

        [Fact]
        public void GamePaceWaitsEightFramesAfterEvery42Prefabs()
        {
            var times = new List<double>();
            for (int i = 0; i < 126; i++)
            {
                times.Add(i);
            }

            var waits = Run(LoadPacer.Game(), times);

            for (int i = 0; i < waits.Count; i++)
            {
                Assert.Equal((i + 1) % 42 == 0 ? 8 : 0, waits[i]);
            }
        }

        [Fact]
        public void GamePaceIgnoresTime()
        {
            var waits = Run(LoadPacer.Game(), new double[] { 10000, 20000, 30000 });

            Assert.Equal(new[] { 0, 0, 0 }, waits);
        }

        [Fact]
        public void BudgetYieldsOneFrameOnceTheSliceIsUsed()
        {
            var waits = Run(LoadPacer.Budget(100), new double[] { 30, 60, 99, 100, 150, 199, 230 });

            Assert.Equal(new[] { 0, 0, 0, 1, 0, 0, 1 }, waits);
        }

        [Fact]
        public void BudgetCountsFromTheResume()
        {
            var pacer = LoadPacer.Budget(50);
            pacer.Resumed(1000);

            Assert.Equal(0, pacer.FramesAfterPrefab(1049));
            Assert.Equal(1, pacer.FramesAfterPrefab(1050));
        }

        [Fact]
        public void BudgetBelowOneMillisecondIsOneMillisecond()
        {
            var pacer = LoadPacer.Budget(0);
            pacer.Resumed(0);

            Assert.Equal(0, pacer.FramesAfterPrefab(0.5));
            Assert.Equal(1, pacer.FramesAfterPrefab(1));
        }

        [Theory]
        [InlineData(LoadMode.Measure)]
        [InlineData(LoadMode.Off)]
        public void OnlyFastModeUsesTheBudget(LoadMode mode)
        {
            var pacer = LoadPacer.For(mode, 1);
            pacer.Resumed(0);

            Assert.Equal(0, pacer.FramesAfterPrefab(5000));
        }

        [Fact]
        public void FastModeUsesTheBudget()
        {
            var pacer = LoadPacer.For(LoadMode.Fast, 10);
            pacer.Resumed(0);

            Assert.Equal(1, pacer.FramesAfterPrefab(10));
        }
    }
}
