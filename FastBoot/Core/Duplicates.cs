using System.Collections.Generic;
using System.Linq;

namespace FastBoot.Core
{
    public sealed class DuplicateGroup
    {
        public string Name;
        public long Size;
        public List<string> Places;
        public List<string> Paths;

        public long Wasted => Size * (Places.Count - 1);
    }

    public static class Duplicates
    {
        public static List<DuplicateGroup> Find(IEnumerable<(string Name, long Size, string Place, string Path)> files, long minBytes) =>
            files
                .Where(f => f.Size >= minBytes)
                .GroupBy(f => (Name: f.Name.ToLowerInvariant(), f.Size))
                .Where(g => g.Count() > 1)
                .Select(g => new DuplicateGroup { Name = g.First().Name, Size = g.Key.Size, Places = g.Select(f => f.Place).ToList(), Paths = g.Select(f => f.Path).ToList() })
                .OrderByDescending(g => g.Wasted)
                .ToList();

        public static IEnumerable<(string Places, int Groups, long Wasted)> ByPlaces(List<DuplicateGroup> groups) =>
            groups
                .GroupBy(g => string.Join(" + ", g.Places.Distinct().OrderBy(p => p)))
                .Select(g => (g.Key, g.Count(), g.Sum(d => d.Wasted)))
                .OrderByDescending(x => x.Item3);
    }
}
