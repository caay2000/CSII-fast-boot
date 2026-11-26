using System.Globalization;

namespace FastBoot.Core
{
    public static class Bytes
    {
        public static string Format(long bytes) =>
            bytes >= 1L << 30 ? (bytes / (double)(1L << 30)).ToString("F2", CultureInfo.InvariantCulture) + " GB"
            : bytes >= 1L << 20 ? (bytes / (double)(1L << 20)).ToString("F1", CultureInfo.InvariantCulture) + " MB"
            : (bytes / 1024.0).ToString("F0", CultureInfo.InvariantCulture) + " KB";
    }
}
