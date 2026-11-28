using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using FastBoot.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FastBoot
{
    public static class DiskReport
    {
        const long DuplicateMinBytes = 1L << 20;
        const int LoggedRows = 15;
        const int WrittenDuplicates = 5000;
        const string PdxMods = ".cache/Mods/pdx_mods";
        const string Eai = "ModsData/ExtraAssetsImporter";

        static int started;

        public static void Start()
        {
            if (Interlocked.Exchange(ref started, 1) == 1)
            {
                return;
            }

            string root = Application.persistentDataPath;
            new Thread(() => Run(root)) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "FastBoot.DiskReport" }.Start();
        }

        sealed class Totals
        {
            public long Bytes;
            public int Files;
            public long DllBytes;
            public int Dlls;
        }

        sealed class Scan
        {
            public readonly Dictionary<string, Totals> Folders = new Dictionary<string, Totals>();
            public readonly List<(string Name, long Size, string Place, string Path)> Large = new List<(string, long, string, string)>();
            public int Links;
            public int Unreadable;
        }

        static void Run(string root)
        {
            try
            {
                var clock = Stopwatch.StartNew();
                Mod.Log.Info($"[disk] scanning {root} in the background.");
                var scan = new Scan();
                Walk(new DirectoryInfo(root), root, scan);
                string outDir = Path.Combine(root, "ModsData", nameof(FastBoot));
                Directory.CreateDirectory(outDir);
                var log = new List<string>();
                ReportFolders(scan, outDir, log);
                ReportMods(root, scan, outDir, log);
                ReportDuplicates(scan, outDir, log);
                log.Add($"[disk] done in {clock.Elapsed.TotalSeconds:F0} s; {scan.Links} links or junctions not followed, {scan.Unreadable} folders unreadable; tables in {outDir}.");
                Mod.Log.Info(string.Join(Environment.NewLine, log));
            }
            catch (Exception e)
            {
                Mod.Log.Warn($"[disk] report failed: {e}");
            }
        }

        static void Walk(DirectoryInfo dir, string root, Scan scan)
        {
            FileSystemInfo[] entries;
            try
            {
                entries = dir.GetFileSystemInfos();
            }
            catch (Exception)
            {
                scan.Unreadable++;
                return;
            }

            foreach (var entry in entries)
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    scan.Links++;
                    continue;
                }

                if (entry is DirectoryInfo sub)
                {
                    Walk(sub, root, scan);
                }
                else if (entry is FileInfo file)
                {
                    Add(scan, Relative(root, file.FullName), file);
                }
            }
        }

        static string Relative(string root, string path) => path.Substring(root.Length).Replace('\\', '/').TrimStart('/');

        static void Add(Scan scan, string relative, FileInfo file)
        {
            var parts = relative.Split('/');
            int depth = Math.Min(parts.Length - 1, Depth(relative));
            for (int d = 1; d <= depth; d++)
            {
                string key = string.Join("/", parts, 0, d);
                if (!scan.Folders.TryGetValue(key, out var totals))
                {
                    scan.Folders[key] = totals = new Totals();
                }

                totals.Bytes += file.Length;
                totals.Files++;
                if (file.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    totals.DllBytes += file.Length;
                    totals.Dlls++;
                }
            }

            if (file.Length >= DuplicateMinBytes && (relative.StartsWith(PdxMods + "/") || relative.StartsWith("ModsData/") || relative.StartsWith(".packages/") || relative.StartsWith("Mods/")))
            {
                scan.Large.Add((file.Name, file.Length, PlaceOf(relative), relative));
            }
        }

        static int Depth(string relative) => relative.StartsWith(PdxMods + "/") || relative.StartsWith(Eai + "/") ? 4 : 3;

        static string PlaceOf(string relative)
        {
            if (relative.StartsWith(PdxMods + "/"))
            {
                return "pdx_mods";
            }

            var parts = relative.Split('/');
            return parts.Length > 2 ? parts[0] + "/" + parts[1] : parts[0];
        }

        static void ReportFolders(Scan scan, string outDir, List<string> log)
        {
            var rows = scan.Folders.OrderByDescending(f => f.Value.Bytes).ToList();
            Write(Path.Combine(outDir, "disk-folders.tsv"), "folder\tdepth\tbytes\tfiles",
                rows.Select(f => $"{f.Key}\t{f.Key.Count(c => c == '/') + 1}\t{f.Value.Bytes}\t{f.Value.Files}"));
            log.Add("[disk] top-level folders:");
            log.AddRange(rows.Where(f => !f.Key.Contains('/')).Select(f => $"  {f.Key}: {Bytes.Format(f.Value.Bytes)}, {f.Value.Files} files"));
            log.Add($"[disk] largest subfolders (pdx_mods folders and deeper levels in the tables):");
            log.AddRange(rows.Where(f => f.Key.Count(c => c == '/') == 1 || f.Key.StartsWith(Eai + "/") && f.Key.Count(c => c == '/') == 2)
                .Take(LoggedRows).Select(f => $"  {f.Key}: {Bytes.Format(f.Value.Bytes)}, {f.Value.Files} files"));
        }

        static void ReportMods(string root, Scan scan, string outDir, List<string> log)
        {
            var folders = scan.Folders
                .Where(f => f.Key.StartsWith(PdxMods + "/") && f.Key.Count(c => c == '/') == 3)
                .Select(f => (Folder: f.Key.Substring(PdxMods.Length + 1), f.Value.Bytes, f.Value.Files));
            var mods = ModCache.Classify(folders, ReadPlaysets(Path.Combine(root, ".cache", "Mods", "playset_config.json"), log));
            Totals Dlls(CachedMod m) => scan.Folders.TryGetValue(PdxMods + "/" + m.Folder, out var t) ? t : new Totals();
            Write(Path.Combine(outDir, "disk-mods.tsv"), "folder\tid\tversion\tbytes\tfiles\tstatus\tstale\tdlls\tdll_bytes",
                mods.OrderByDescending(m => m.Bytes).Select(m => $"{m.Folder}\t{m.Id}\t{m.Version}\t{m.Bytes}\t{m.Files}\t{m.Status}\t{m.Stale}\t{Dlls(m).Dlls}\t{Dlls(m).DllBytes}"));
            log.Add("[disk] mod cache (.cache/Mods/pdx_mods):");
            log.AddRange(ModCache.Summary(mods));
        }

        static Playsets ReadPlaysets(string path, List<string> log)
        {
            var sets = new Playsets();
            try
            {
                var config = JObject.Parse(File.ReadAllText(path));
                string active = (string)config["activePlaysetId"];
                foreach (var playset in config["playsets"] ?? new JArray())
                {
                    bool isActive = (string)playset["id"] == active;
                    foreach (var mod in playset["mods"] ?? new JArray())
                    {
                        string id = (string)mod["sourceId"];
                        sets.Any.Add(id);
                        if (isActive)
                        {
                            sets.Active.Add(id);
                            if ((bool?)mod["isEnabled"] == true)
                            {
                                sets.Enabled.Add(id);
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                log.Add($"[disk] playsets not read ({e.Message}): every cached mod shows as NoPlayset.");
            }

            return sets;
        }

        static void ReportDuplicates(Scan scan, string outDir, List<string> log)
        {
            var groups = Duplicates.Find(scan.Large, DuplicateMinBytes);
            Write(Path.Combine(outDir, "disk-duplicates.tsv"), "name\tsize\tcopies\twasted\tplaces\tpaths",
                groups.Take(WrittenDuplicates).Select(g => $"{g.Name}\t{g.Size}\t{g.Places.Count}\t{g.Wasted}\t{string.Join(" | ", g.Places)}\t{string.Join(" | ", g.Paths)}"));
            log.Add($"[disk] files of 1 MB or more with the same name and size in several places: {groups.Count} groups, {Bytes.Format(groups.Sum(g => g.Wasted))} in extra copies. By places:");
            log.AddRange(Duplicates.ByPlaces(groups).Take(LoggedRows).Select(p => $"  {p.Places}: {p.Groups} files, {Bytes.Format(p.Wasted)}"));
        }

        static void Write(string path, string header, IEnumerable<string> rows)
        {
            var text = new StringBuilder().AppendLine(header);
            foreach (var row in rows)
            {
                text.AppendLine(row);
            }

            File.WriteAllText(path, text.ToString());
        }
    }
}
