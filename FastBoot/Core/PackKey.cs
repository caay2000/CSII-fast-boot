using System;
using System.Text.RegularExpressions;

namespace FastBoot.Core
{
    public static class PackKey
    {
        static readonly Regex PdxFolder = new Regex(@"pdx_mods/(\d+)_", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex ModsFolder = new Regex(@"/Mods/([^/]+)/", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Of(string database, string platformId, string path)
        {
            if (!string.IsNullOrEmpty(platformId) && platformId != "0")
            {
                return "pdx:" + platformId;
            }

            string normalized = string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');
            var pdx = PdxFolder.Match(normalized);
            if (pdx.Success)
            {
                return "pdx:" + pdx.Groups[1].Value;
            }

            var local = ModsFolder.Match(normalized);
            if (local.Success && !local.Groups[1].Value.Equals("pdx_mods", StringComparison.OrdinalIgnoreCase))
            {
                return "local:" + local.Groups[1].Value;
            }

            if (string.Equals(database, "Game", StringComparison.OrdinalIgnoreCase))
            {
                return "game";
            }

            return string.IsNullOrEmpty(database) ? "unknown" : database;
        }
    }
}
