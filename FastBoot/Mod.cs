using System;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using FastBoot.Core;
using Game;
using Game.Modding;
using Game.SceneFlow;
using HarmonyLib;

namespace FastBoot
{
    public class Mod : IMod
    {
        public const string HarmonyId = "caay2000.FastBoot";

        public static ILog Log = CreateLog();

        public static FastBootSettings Settings { get; private set; }

        public static string Version { get; } = typeof(Mod).Assembly.GetName().Version is System.Version v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

        Harmony harmony;

        static ILog CreateLog()
        {
            var log = LogManager.GetLogger(nameof(FastBoot)).SetShowsErrorsInUI(false);
            log.effectivenessLevel = Level.Info;
            return log;
        }

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info($"[session] Fast Boot v{Version}, game {UnityEngine.Application.version}, {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            try
            {
                Settings = new FastBootSettings(this);
                Settings.RegisterInOptionsUI();
                GameManager.instance.localizationManager.AddSource("en-US", new LocaleEN(Settings));
                AssetDatabase.global.LoadSettings(nameof(FastBoot), Settings, new FastBootSettings(this));
                Log.Info($"Mode {Settings.Mode}, {Settings.FrameBudgetMs} ms per frame in Fast mode.");
                Patch();
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
        }

        void Patch()
        {
            if (Settings.Mode == LoadMode.Off)
            {
                Log.Info("Mode Off: the game loads its prefabs itself.");
                return;
            }

            string missing = PrefabLoader.MissingMember;
            var original = AccessTools.Method(typeof(GameManager), nameof(GameManager.LoadPrefabs));
            if (missing != null || original == null)
            {
                Log.Warn($"{missing ?? "GameManager.LoadPrefabs"} not found, so the game has changed: it loads its prefabs itself.");
                return;
            }

            harmony = new Harmony(HarmonyId);
            harmony.Patch(original, prefix: new HarmonyMethod(typeof(LoadPrefabsPatch), nameof(LoadPrefabsPatch.Prefix)));
            Log.Info("GameManager.LoadPrefabs patched.");
            BootTrace.Start(harmony);
            try
            {
                MenuTrace.Start(harmony);
            }
            catch (Exception e)
            {
                Log.Warn($"[menu] menu steps not measured: {e.Message}");
            }
        }

        public void OnDispose()
        {
            Log.Info(nameof(OnDispose));
            harmony?.UnpatchAll(HarmonyId);
            harmony = null;
            if (Settings != null)
            {
                Settings.UnregisterInOptionsUI();
                Settings = null;
            }
        }
    }
}
