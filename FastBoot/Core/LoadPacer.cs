namespace FastBoot.Core
{
    public enum LoadMode
    {
        Off,
        Measure,
        Fast,
    }

    public abstract class LoadPacer
    {
        public const int GameBatchSize = 42;
        public const int GameWaitFrames = 8;

        public static LoadPacer Game() => new BatchPacer(GameBatchSize, GameWaitFrames);

        public static LoadPacer Budget(double frameBudgetMs) => new BudgetPacer(frameBudgetMs);

        public static LoadPacer For(LoadMode mode, double frameBudgetMs) => mode == LoadMode.Fast ? Budget(frameBudgetMs) : Game();

        public abstract int FramesAfterPrefab(double nowMs);

        public virtual void Resumed(double nowMs)
        {
        }

        sealed class BatchPacer : LoadPacer
        {
            readonly int batchSize;
            readonly int waitFrames;
            int queued;

            public BatchPacer(int batchSize, int waitFrames)
            {
                this.batchSize = batchSize;
                this.waitFrames = waitFrames;
            }

            public override int FramesAfterPrefab(double nowMs)
            {
                if (++queued < batchSize)
                {
                    return 0;
                }

                queued = 0;
                return waitFrames;
            }
        }

        sealed class BudgetPacer : LoadPacer
        {
            readonly double budgetMs;
            double sliceStartMs;

            public BudgetPacer(double budgetMs)
            {
                this.budgetMs = budgetMs < 1 ? 1 : budgetMs;
            }

            public override int FramesAfterPrefab(double nowMs) => nowMs - sliceStartMs >= budgetMs ? 1 : 0;

            public override void Resumed(double nowMs) => sliceStartMs = nowMs;
        }
    }
}
