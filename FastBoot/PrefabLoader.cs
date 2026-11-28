using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Colossal.Core;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using FastBoot.Core;
using Game.Prefabs;
using Game.SceneFlow;
using HarmonyLib;
using UnityEngine;

namespace FastBoot
{
    public static class PrefabLoader
    {
        const int ProgressSteps = 10;
        const int SlowestPacks = 30;

        static readonly FieldInfo PrefabSystemField = AccessTools.Field(typeof(GameManager), "m_PrefabSystem");
        static readonly FieldInfo GameLogField = AccessTools.Field(typeof(GameManager), "log");
        static readonly MethodInfo ReportProgressMethod = AccessTools.Method(typeof(GameManager), "ReportBootProgress", new[] { typeof(float) });

        public static string MissingMember =>
            PrefabSystemField == null ? "GameManager.m_PrefabSystem"
            : ReportProgressMethod == null ? "GameManager.ReportBootProgress(float)"
            : null;

        public static async Task Run(GameManager game, IAssetDatabase assetDatabase, LoadMode mode, int frameBudgetMs)
        {
            var token = game.terminationToken;
            var prefabSystem = (PrefabSystem)PrefabSystemField.GetValue(game);
            var reportProgress = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), game, ReportProgressMethod);
            var pacer = LoadPacer.For(mode, frameBudgetMs);
            var timings = new LoadTimings();
            var batch = new List<PrefabBase>(LoadPacer.GameBatchSize);
            var batchPacks = new List<string>(LoadPacer.GameBatchSize);
            var clock = Stopwatch.StartNew();
            List<PrefabAsset> assets = assetDatabase.GetAssets(default(SearchFilter<PrefabAsset>)).ToList();
            int total = assets.Count;
            int count = 0;
            int nextProgress = 1;
            BootTrace.Mark("loading prefabs");
            Mod.Log.Info(mode == LoadMode.Fast
                ? $"Loading {total} prefab assets, mode {mode}, {frameBudgetMs} ms per frame."
                : $"Loading {total} prefab assets, mode {mode}: the game's pace ({LoadPacer.GameBatchSize} prefabs, then {LoadPacer.GameWaitFrames} frames).");
            pacer.Resumed(Now(clock));
            try
            {
                foreach (PrefabAsset asset in assets)
                {
                    token.ThrowIfCancellationRequested();
                    count++;
                    var pack = PackOf(asset);
                    double started = Now(clock);
                    PrefabBase prefab;
                    try
                    {
                        prefab = asset.Load() as PrefabBase;
                    }
                    catch (Exception e)
                    {
                        timings.LoadFailed(pack.Key, Now(clock) - started);
                        GameLog?.Error(e);
                        Mod.Log.Warn($"Could not load {asset}: {e}");
                        continue;
                    }

                    timings.Loaded(pack.Key, pack.Name, Now(clock) - started, prefab != null);
                    if (prefab == null)
                    {
                        continue;
                    }

                    batch.Add(prefab);
                    batchPacks.Add(pack.Key);
                    int frames = pacer.FramesAfterPrefab(Now(clock));
                    if (frames == 0)
                    {
                        continue;
                    }

                    try
                    {
                        AddAll(prefabSystem, batch, batchPacks, timings, clock);
                        reportProgress(0.3f + (float)count / total * 0.69f);
                    }
                    catch (Exception e)
                    {
                        GameLog?.Error(e);
                        Mod.Log.Warn($"Could not add a batch of prefabs: {e}");
                    }

                    if (count * ProgressSteps >= nextProgress * total)
                    {
                        Mod.Log.Info(string.Format(CultureInfo.InvariantCulture, "[progress] {0}% ({1}/{2} assets) at {3:F1} s",
                            count * 100 / total, count, total, Now(clock) / 1000));
                        nextProgress = count * ProgressSteps / total + 1;
                    }

                    double waitStarted = Now(clock);
                    await MainThreadDispatcher.WaitXFrames(frames);
                    timings.Waited(Now(clock) - waitStarted, frames);
                    pacer.Resumed(Now(clock));
                }

                AddAll(prefabSystem, batch, batchPacks, timings, clock);
            }
            finally
            {
                Report(timings, mode, Now(clock));
            }
        }

        static void WritePacks(LoadTimings timings)
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "ModsData", nameof(FastBoot));
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "prefab-packs.tsv");
                File.WriteAllLines(path, new[] { LoadTimings.PacksHeader }.Concat(timings.PackRows()));
                Mod.Log.Info($"Time per pack written to {path}.");
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"Could not write the time per pack: {e.Message}");
            }
        }

        static ILog GameLog => GameLogField?.GetValue(null) as ILog;

        static double Now(Stopwatch clock) => clock.Elapsed.TotalMilliseconds;

        static void AddAll(PrefabSystem prefabSystem, List<PrefabBase> batch, List<string> packs, LoadTimings timings, Stopwatch clock)
        {
            if (batch.Count == 0)
            {
                return;
            }

            int added = 0;
            double started = Now(clock);
            try
            {
                for (; added < batch.Count; added++)
                {
                    prefabSystem.AddPrefab(batch[added]);
                    double now = Now(clock);
                    timings.Added(packs[added], now - started);
                    started = now;
                }
            }
            finally
            {
                if (added < batch.Count)
                {
                    timings.Added(packs[added], Now(clock) - started);
                }

                batch.Clear();
                packs.Clear();
            }
        }

        static (string Key, string Name) PackOf(PrefabAsset asset)
        {
            try
            {
                var meta = asset.GetMeta();
                return (PackKey.Of(asset.database?.name, meta.platformID, meta.path), meta.displayName);
            }
            catch (Exception)
            {
                return ("unknown", null);
            }
        }

        static void Report(LoadTimings timings, LoadMode mode, double totalMs)
        {
            Mod.Log.Info(timings.Summary(mode.ToString(), totalMs));
            BootTrace.Mark("prefabs loaded");
            Mod.Log.Info(timings.TopPacks(SlowestPacks));
            WritePacks(timings);

            GameLog?.InfoFormat("Loaded {1} prefabs in {0}s (Fast Boot, mode {2})", totalMs / 1000, timings.Assets, mode);
        }
    }
}
