using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FastBoot.Core
{
    public sealed class LoadTimings
    {
        sealed class Pack
        {
            public string Name;
            public double LoadMs;
            public double AddMs;
            public int Assets;
            public int Prefabs;
        }

        readonly Dictionary<string, Pack> packs = new Dictionary<string, Pack>();

        public int Assets { get; private set; }

        public int Prefabs { get; private set; }

        public int Failed { get; private set; }

        public double LoadMs { get; private set; }

        public double AddMs { get; private set; }

        public double WaitMs { get; private set; }

        public int Waits { get; private set; }

        public int WaitedFrames { get; private set; }

        public int PackCount => packs.Count;

        public void Loaded(string packKey, string packName, double ms, bool isPrefab)
        {
            Assets++;
            LoadMs += ms;
            if (isPrefab)
            {
                Prefabs++;
            }

            var pack = PackOf(packKey, packName);
            if (pack == null)
            {
                return;
            }

            pack.LoadMs += ms;
            pack.Assets++;
            if (isPrefab)
            {
                pack.Prefabs++;
            }
        }

        Pack PackOf(string packKey, string packName)
        {
            if (packKey == null)
            {
                return null;
            }

            if (!packs.TryGetValue(packKey, out var pack))
            {
                pack = new Pack { Name = packName };
                packs.Add(packKey, pack);
            }
            else if (string.IsNullOrEmpty(pack.Name))
            {
                pack.Name = packName;
            }

            return pack;
        }

        public void LoadFailed(string packKey, double ms)
        {
            Failed++;
            Loaded(packKey, null, ms, false);
        }

        public void Added(string packKey, double ms)
        {
            AddMs += ms;
            var pack = PackOf(packKey, null);
            if (pack != null)
            {
                pack.AddMs += ms;
            }
        }

        public void Waited(double ms, int frames)
        {
            Waits++;
            WaitMs += ms;
            WaitedFrames += frames;
        }

        public string Summary(string mode, double totalMs)
        {
            var c = CultureInfo.InvariantCulture;
            double perFrame = WaitedFrames > 0 ? WaitMs / WaitedFrames : 0;
            return string.Format(c,
                "Loaded {0} prefab assets ({1} prefabs, {2} failed) in {3:F1} s, mode {4}. Loading {5:F1} s, adding {6:F1} s, waiting {7:F1} s in {8} waits of {9} frames in total ({10:F1} ms per frame), other {11:F1} s.",
                Assets, Prefabs, Failed, totalMs / 1000, mode, LoadMs / 1000, AddMs / 1000, WaitMs / 1000, Waits, WaitedFrames, perFrame,
                (totalMs - LoadMs - AddMs - WaitMs) / 1000);
        }

        public string TopPacks(int count)
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(string.Format(c, "Slowest packs to load and add ({0} packs):", packs.Count));
            foreach (var entry in Ranked().Take(count))
            {
                sb.Append('\n').Append(string.Format(c, "  {0,8:F1} s  (load {1:F1} s, add {2:F1} s)  {3,6} assets  {4}{5}",
                    (entry.Value.LoadMs + entry.Value.AddMs) / 1000, entry.Value.LoadMs / 1000, entry.Value.AddMs / 1000, entry.Value.Assets, entry.Key,
                    string.IsNullOrEmpty(entry.Value.Name) ? string.Empty : " " + entry.Value.Name));
            }

            return sb.ToString();
        }

        IEnumerable<KeyValuePair<string, Pack>> Ranked() =>
            packs.OrderByDescending(p => p.Value.LoadMs + p.Value.AddMs).ThenBy(p => p.Key, System.StringComparer.Ordinal);

        public const string PacksHeader = "pack\tname\tassets\tprefabs\tload_ms\tadd_ms\ttotal_ms";

        public IEnumerable<string> PackRows()
        {
            var c = CultureInfo.InvariantCulture;
            foreach (var entry in Ranked())
            {
                var p = entry.Value;
                yield return string.Format(c, "{0}\t{1}\t{2}\t{3}\t{4:F0}\t{5:F0}\t{6:F0}",
                    entry.Key, Clean(p.Name), p.Assets, p.Prefabs, p.LoadMs, p.AddMs, p.LoadMs + p.AddMs);
            }
        }

        static string Clean(string text) => (text ?? string.Empty).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    }
}
