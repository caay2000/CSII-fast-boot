using Colossal.IO.AssetDatabase;
using FastBoot.Core;
using Game.Modding;
using Game.Settings;
using Game.UI;

namespace FastBoot
{
    [FileLocation(nameof(FastBoot))]
    [SettingsUIGroupOrder(Loading)]
    [SettingsUIShowGroupName(Loading)]
    public class FastBootSettings : ModSetting
    {
        public const string Section = "Main";
        public const string Loading = "Loading";
        public const LoadMode DefaultMode = LoadMode.Measure;
        public const int DefaultFrameBudgetMs = 100;

        public FastBootSettings(IMod mod) : base(mod) { }

        [SettingsUISection(Section, Loading)]
        public LoadMode Mode { get; set; } = DefaultMode;

        [SettingsUISlider(min = 25, max = 500, step = 25, unit = Unit.kInteger)]
        [SettingsUISection(Section, Loading)]
        [SettingsUIHideByCondition(typeof(FastBootSettings), nameof(IsNotFast))]
        public int FrameBudgetMs { get; set; } = DefaultFrameBudgetMs;

        [SettingsUISection(Section, Loading)]
        public string LastBoot => Mod.LastBoot;

        public bool IsNotFast() => Mode != LoadMode.Fast;

        public override void SetDefaults()
        {
            Mode = DefaultMode;
            FrameBudgetMs = DefaultFrameBudgetMs;
        }
    }
}
