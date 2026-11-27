using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Colossal.PSI.Common;
using Game.SceneFlow;
using HarmonyLib;
using UnityEngine;

namespace FastBoot
{
    public static class BootTrace
    {
        const float SampleAfterBootSeconds = 30;
        const double SlowHandlerMs = 100;

        static readonly Stopwatch Clock = new Stopwatch();
        static readonly FieldInfo WorldReadyField = AccessTools.Field(typeof(GameManager), "onWorldReady");

        public static string Phase { get; private set; } = "mods loaded";

        public static void Start(Harmony harmony)
        {
            Clock.Start();
            FrameSampler.Create();
            Mark("mods loaded");
            Patch(harmony, "InitializeThumbnails", nameof(ThumbnailsStarted), nameof(ThumbnailsDone));
            Patch(harmony, "EnableCameraRendering", nameof(BootCompleting), null);
        }

        static void Patch(Harmony harmony, string method, string prefix, string postfix)
        {
            var original = AccessTools.Method(typeof(GameManager), method);
            if (original == null)
            {
                Mod.Log.Warn($"[boot] GameManager.{method} not found, so the game has changed: that step is not measured.");
                return;
            }

            harmony.Patch(original,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(BootTrace), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(BootTrace), postfix));
        }

        public static void Mark(string phase)
        {
            Phase = phase;
            Mod.Log.Info($"[boot] {phase} at {DateTime.Now:HH:mm:ss.fff}, {Clock.Elapsed.TotalSeconds:F1} s after the mods loaded, frame {Time.frameCount}");
        }

        static void ThumbnailsStarted() => Mark("thumbnails started");

        static void ThumbnailsDone(GameManager __instance)
        {
            Mark("thumbnails done");
            WrapWorldReady(__instance);
            WatchAchievements();
        }

        static void BootCompleting()
        {
            Mark("loading screen and achievements ready, boot completes now");
            FrameSampler.StopAfter(SampleAfterBootSeconds);
            DiskReport.Start();
        }

        static void WrapWorldReady(GameManager game)
        {
            try
            {
                var handlers = (WorldReadyField?.GetValue(game) as GameManager.EventCallback)?.GetInvocationList().Cast<GameManager.EventCallback>().ToList();
                if (handlers == null || handlers.Count == 0)
                {
                    Mod.Log.Info("[boot] onWorldReady has no handlers.");
                    return;
                }

                var byAssembly = handlers
                    .GroupBy(AssemblyOf)
                    .OrderByDescending(group => group.Count())
                    .Select(group => $"{group.Key} {group.Count()}");
                Mod.Log.Info($"[boot] onWorldReady has {handlers.Count} handlers, by assembly: {string.Join(", ", byAssembly)}");
                GameManager.EventCallback timed = () =>
                {
                    Mark("onWorldReady started");
                    int fast = 0;
                    double fastMs = 0;
                    foreach (var handler in handlers)
                    {
                        var clock = Stopwatch.StartNew();
                        try
                        {
                            handler();
                        }
                        finally
                        {
                            double ms = clock.Elapsed.TotalMilliseconds;
                            if (ms >= SlowHandlerMs)
                            {
                                Mod.Log.Info($"[boot]   {NameOf(handler)}: {ms:F0} ms");
                            }
                            else
                            {
                                fast++;
                                fastMs += ms;
                            }
                        }
                    }

                    Mod.Log.Info($"[boot]   the other {fast} handlers, under {SlowHandlerMs:F0} ms each: {fastMs:F0} ms in total");
                    Mark("onWorldReady done");
                };
                WorldReadyField.SetValue(game, timed);
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"[boot] onWorldReady not measured: {e.Message}");
            }
        }

        static string NameOf(Delegate handler)
        {
            var type = OwnerOf(handler);
            return $"{type?.FullName}.{handler.Method.Name} ({type?.Assembly.GetName().Name})";
        }

        static string AssemblyOf(Delegate handler) => OwnerOf(handler)?.Assembly.GetName().Name ?? "unknown";

        static Type OwnerOf(Delegate handler) => handler.Target?.GetType() ?? handler.Method.DeclaringType;

        static void WatchAchievements()
        {
            try
            {
                var task = PlatformManager.instance?.WaitForAchievements();
                if (task == null || task.IsCompleted)
                {
                    Mod.Log.Info("[boot] achievements were already initialized.");
                    return;
                }

                Mod.Log.Info("[boot] waiting for the achievements to initialize.");
                task.ContinueWith(_ => Mod.Log.Info($"[boot] achievements initialized at {DateTime.Now:HH:mm:ss.fff}, {Clock.Elapsed.TotalSeconds:F1} s after the mods loaded"));
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"[boot] achievements not measured: {e.Message}");
            }
        }
    }
}
