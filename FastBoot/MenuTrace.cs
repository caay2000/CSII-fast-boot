using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Game.UI.Menu;
using HarmonyLib;

namespace FastBoot
{
    public static class MenuTrace
    {
        const double SlowCallMs = 100;
        const int SlowestSaves = 5;

        static readonly Stopwatch SinceLastSave = new Stopwatch();
        static readonly List<(string Save, double Ms)> Saves = new List<(string, double)>();

        public static void Start(Harmony harmony)
        {
            var appBindings = AccessTools.TypeByName("Game.UI.AppBindings");
            Timed(harmony, AccessTools.Method(typeof(MenuUISystem), "UpdateMaps", Type.EmptyTypes), "MenuUISystem.UpdateMaps (maps list)");
            Timed(harmony, AccessTools.Method(typeof(MenuUISystem), "UpdateSaves", Type.EmptyTypes), "MenuUISystem.UpdateSaves (saves list)", nameof(BeforeSaves), nameof(AfterSaves));
            Timed(harmony, AccessTools.Method(typeof(MenuUISystem), "GetAvailableMapFilters"), "MenuUISystem.GetAvailableMapFilters");
            Timed(harmony, AccessTools.Method(typeof(MenuHelpers), nameof(MenuHelpers.GetAvailableCloudTargets)), "MenuHelpers.GetAvailableCloudTargets");
            Timed(harmony, AccessTools.Method(appBindings, "UpdateOwnedPrerequisiteBinding"), "AppBindings.UpdateOwnedPrerequisiteBinding");
            Timed(harmony, AccessTools.Method(appBindings, "UpdateCanContinueBinding"), "AppBindings.UpdateCanContinueBinding");
            Patch(harmony, AccessTools.Method(typeof(MenuUISystem), "FilterSaves"), "MenuUISystem.FilterSaves", new HarmonyMethod(typeof(MenuTrace), nameof(OnSave)), null);
        }

        static void Timed(Harmony harmony, MethodInfo method, string name, string before = nameof(Before), string after = nameof(After)) =>
            Patch(harmony, method, name, new HarmonyMethod(typeof(MenuTrace), before), new HarmonyMethod(typeof(MenuTrace), after));

        static void Patch(Harmony harmony, MethodInfo method, string name, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            if (method == null)
            {
                Mod.Log.Warn($"[menu] {name} not found, so the game has changed: it is not measured.");
                return;
            }

            if (method.IsGenericMethod || method.DeclaringType?.IsGenericType == true)
            {
                Mod.Log.Warn($"[menu] {name} is generic: it is not measured, patching shared generic code mixes its instantiations.");
                return;
            }

            try
            {
                harmony.Patch(method, prefix: prefix, postfix: postfix);
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"[menu] {name} not measured: {e.Message}");
            }
        }

        static void Before(out Stopwatch __state) => __state = Stopwatch.StartNew();

        static void After(MethodBase __originalMethod, Stopwatch __state)
        {
            double ms = __state.Elapsed.TotalMilliseconds;
            if (ms >= SlowCallMs)
            {
                Mod.Log.Info($"[menu] {Describe(__originalMethod)}: {ms:F0} ms, during '{BootTrace.Phase}'");
            }
        }

        static void BeforeSaves(out Stopwatch __state)
        {
            Saves.Clear();
            SinceLastSave.Restart();
            __state = Stopwatch.StartNew();
        }

        static void AfterSaves(MethodBase __originalMethod, Stopwatch __state)
        {
            double tail = SinceLastSave.Elapsed.TotalMilliseconds;
            SinceLastSave.Reset();
            double ms = __state.Elapsed.TotalMilliseconds;
            if (ms < SlowCallMs)
            {
                return;
            }

            var slowest = Saves.OrderByDescending(s => s.Ms).Take(SlowestSaves).Select(s => $"{s.Save} {s.Ms:F0} ms");
            Mod.Log.Info($"[menu] {Describe(__originalMethod)}: {ms:F0} ms for {Saves.Count} saves, {tail:F0} ms after the last one, during '{BootTrace.Phase}'. "
                + $"Time to reach each save, slowest first: {string.Join("; ", slowest)}");
        }

        static void OnSave(object metadata)
        {
            if (!SinceLastSave.IsRunning)
            {
                return;
            }

            Saves.Add((metadata?.ToString() ?? "null", SinceLastSave.Elapsed.TotalMilliseconds));
            SinceLastSave.Restart();
        }

        static string Describe(MethodBase method) => $"{method.DeclaringType?.Name}.{method.Name}";
    }
}
