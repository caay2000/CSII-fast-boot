using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using Game.Assets;
using Game.UI.Menu;
using HarmonyLib;

namespace FastBoot
{
    public static class MenuTrace
    {
        const double SlowCallMs = 100;

        public static void Start(Harmony harmony)
        {
            var updateMeta = AccessTools.Method(typeof(MenuHelpers), nameof(MenuHelpers.UpdateMeta));
            Patch(harmony, updateMeta?.MakeGenericMethod(typeof(MapInfo)), "MenuHelpers.UpdateMeta<MapInfo> (maps list)");
            Patch(harmony, updateMeta?.MakeGenericMethod(typeof(SaveInfo)), "MenuHelpers.UpdateMeta<SaveInfo> (saves list)");
            Patch(harmony, AccessTools.Method(typeof(MenuHelpers), nameof(MenuHelpers.GetAvailableCloudTargets)), "MenuHelpers.GetAvailableCloudTargets");
            Patch(harmony, AccessTools.Method(typeof(MenuUISystem), "GetAvailableMapFilters"), "MenuUISystem.GetAvailableMapFilters");
            Patch(harmony, AccessTools.Method(AccessTools.TypeByName("Game.UI.AppBindings"), "UpdateOwnedPrerequisiteBinding"), "AppBindings.UpdateOwnedPrerequisiteBinding");
            Patch(harmony, AccessTools.Method(AccessTools.TypeByName("Game.UI.AppBindings"), "UpdateCanContinueBinding"), "AppBindings.UpdateCanContinueBinding");
        }

        static void Patch(Harmony harmony, MethodInfo method, string name)
        {
            if (method == null)
            {
                Mod.Log.Warn($"[menu] {name} not found, so the game has changed: it is not measured.");
                return;
            }

            try
            {
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(MenuTrace), nameof(Before)), postfix: new HarmonyMethod(typeof(MenuTrace), nameof(After)));
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"[menu] {name} not measured: {e.Message}");
            }
        }

        static void Before(out Stopwatch __state) => __state = Stopwatch.StartNew();

        static void After(MethodBase __originalMethod, object[] __args, Stopwatch __state)
        {
            double ms = __state.Elapsed.TotalMilliseconds;
            if (ms < SlowCallMs)
            {
                return;
            }

            Mod.Log.Info($"[menu] {Describe(__originalMethod)}: {ms:F0} ms{Items(__args)}, during '{BootTrace.Phase}'");
        }

        static string Describe(MethodBase method)
        {
            string generic = method.IsGenericMethod ? $"<{string.Join(", ", Array.ConvertAll(method.GetGenericArguments(), t => t.Name))}>" : string.Empty;
            return $"{method.DeclaringType?.Name}.{method.Name}{generic}";
        }

        static string Items(object[] args)
        {
            if (args == null || args.Length == 0 || args[0] == null)
            {
                return string.Empty;
            }

            var value = args[0].GetType().GetProperty("value")?.GetValue(args[0]) as ICollection;
            return value == null ? string.Empty : $", {value.Count} items";
        }
    }
}
