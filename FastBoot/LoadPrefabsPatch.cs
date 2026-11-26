using System.Threading.Tasks;
using Colossal.IO.AssetDatabase;
using FastBoot.Core;
using Game.SceneFlow;

namespace FastBoot
{
    public static class LoadPrefabsPatch
    {
        public static bool Prefix(GameManager __instance, IAssetDatabase assetDatabase, ref Task __result)
        {
            var settings = Mod.Settings;
            if (settings == null || settings.Mode == LoadMode.Off)
            {
                return true;
            }

            __result = PrefabLoader.Run(__instance, assetDatabase, settings.Mode, settings.FrameBudgetMs);
            return false;
        }
    }
}
