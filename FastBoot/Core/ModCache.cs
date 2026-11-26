using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FastBoot.Core
{
    public enum CacheStatus
    {
        Enabled,
        DisabledInActivePlayset,
        OtherPlayset,
        NoPlayset,
        NotAMod,
    }

    public sealed class Playsets
    {
        public HashSet<string> Enabled = new HashSet<string>();
        public HashSet<string> Active = new HashSet<string>();
        public HashSet<string> Any = new HashSet<string>();
    }

    public sealed class CachedMod
    {
        public string Folder;
        public string Id;
        public int Version;
        public long Bytes;
        public int Files;
        public CacheStatus Status;
        public bool Stale;
    }

    public static class ModCache
    {
        static readonly Regex FolderName = new Regex(@"^(\d+)_(\d+)$", RegexOptions.Compiled);

        public static bool TryParse(string folder, out string id, out int version)
        {
            var m = FolderName.Match(folder ?? string.Empty);
            id = m.Success ? m.Groups[1].Value : null;
            version = m.Success ? int.Parse(m.Groups[2].Value) : 0;
            return m.Success;
        }

        public static List<CachedMod> Classify(IEnumerable<(string Folder, long Bytes, int Files)> folders, Playsets playsets)
        {
            var mods = folders.Select(f =>
            {
                bool parsed = TryParse(f.Folder, out var id, out var version);
                return new CachedMod { Folder = f.Folder, Id = id, Version = version, Bytes = f.Bytes, Files = f.Files, Status = parsed ? StatusOf(id, playsets) : CacheStatus.NotAMod };
            }).ToList();
            foreach (var group in mods.Where(m => m.Id != null).GroupBy(m => m.Id))
            {
                int newest = group.Max(m => m.Version);
                foreach (var m in group.Where(m => m.Version < newest))
                {
                    m.Stale = true;
                }
            }

            return mods;
        }

        static CacheStatus StatusOf(string id, Playsets playsets) =>
            playsets.Enabled.Contains(id) ? CacheStatus.Enabled
            : playsets.Active.Contains(id) ? CacheStatus.DisabledInActivePlayset
            : playsets.Any.Contains(id) ? CacheStatus.OtherPlayset
            : CacheStatus.NoPlayset;

        public static IEnumerable<string> Summary(List<CachedMod> mods)
        {
            string Line(string label, IEnumerable<CachedMod> set)
            {
                var list = set.ToList();
                return $"  {label}: {list.Count} folders, {Bytes.Format(list.Sum(m => m.Bytes))}, {list.Sum(m => m.Files)} files";
            }

            yield return Line("all cached mods", mods);
            yield return Line("old versions with a newer one beside them", mods.Where(m => m.Stale));
            foreach (CacheStatus status in System.Enum.GetValues(typeof(CacheStatus)))
            {
                yield return Line($"current versions, {status}", mods.Where(m => !m.Stale && m.Status == status));
            }
        }
    }
}
