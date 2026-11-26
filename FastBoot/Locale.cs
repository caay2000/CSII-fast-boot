using System.Collections.Generic;
using Colossal;
using FastBoot.Core;

namespace FastBoot
{
    public class LocaleEN : IDictionarySource
    {
        readonly FastBootSettings s;

        public LocaleEN(FastBootSettings settings) { s = settings; }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { s.GetSettingsLocaleID(), "Fast Boot" },
                { s.GetOptionTabLocaleID(FastBootSettings.Section), "Main" },
                { s.GetOptionGroupLocaleID(FastBootSettings.Loading), "Prefab loading at startup" },
                { s.GetOptionLabelLocaleID(nameof(FastBootSettings.Mode)), "Mode" },
                { s.GetOptionDescLocaleID(nameof(FastBootSettings.Mode)), "Off: the game loads its prefabs itself. Measure: same pace as the game, and the log says where the time goes and which packs are slowest. Fast: loads for a set time each frame instead of waiting 8 frames every 42 prefabs. Takes effect at the next start." },
                { s.GetEnumValueLocaleID(LoadMode.Off), "Off" },
                { s.GetEnumValueLocaleID(LoadMode.Measure), "Measure" },
                { s.GetEnumValueLocaleID(LoadMode.Fast), "Fast" },
                { s.GetOptionLabelLocaleID(nameof(FastBootSettings.FrameBudgetMs)), "Loading time per frame (ms)" },
                { s.GetOptionDescLocaleID(nameof(FastBootSettings.FrameBudgetMs)), "How long Fast mode loads prefabs before letting the game draw a frame. Higher is faster but the loading screen moves less smoothly. Takes effect at the next start." },
                { s.GetOptionLabelLocaleID(nameof(FastBootSettings.LastBoot)), "This start" },
                { s.GetOptionDescLocaleID(nameof(FastBootSettings.LastBoot)), "Time spent loading prefabs in this start. The full detail is in Logs/FastBoot.log." },
            };
        }

        public void Unload() { }
    }
}
