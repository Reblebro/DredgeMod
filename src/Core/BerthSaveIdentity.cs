using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DrownedLedger;

// Verify the path DREDGE itself will use, not an assumed Proton prefix or
// the presence of a copy somewhere on disk. This gates this mod's ledger;
// it does not redirect the game, its stock saves, Winch sidecars or Steam.
internal static class BerthSaveIdentity
{
    internal const string Marker = ".drowned-ledger-rehearsal-id";
    private static readonly Regex Id = new Regex(@"\A[0-9a-f]{32}\z", RegexOptions.CultureInvariant);
    private static readonly StringComparison PathComparison =
        Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static string ReadMarker(string root)
    {
        var path = Path.Combine(root, Marker);
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            return null;
        using (var stream = File.OpenRead(path))
        {
            if (stream.Length != 32) return null;
            var bytes = new byte[32];
            int total = 0;
            while (total < bytes.Length)
            {
                int read = stream.Read(bytes, total, bytes.Length-total);
                if (read == 0) return null;
                total += read;
            }
            var value = Encoding.ASCII.GetString(bytes);
            return Id.IsMatch(value) ? value : null;
        }
    }

    internal static bool Matches(string gameRoot, int slots, Func<int,string> resolve)
    {
        if (slots < 1 || slots > 32 || string.IsNullOrEmpty(gameRoot)) return false;
        try
        {
            var install = Path.GetFullPath(gameRoot);
            string id = ReadMarker(install);
            if (id == null) return false;
            string dir = null;
            for (int slot=0; slot<slots; slot++)
            {
                var native = resolve(slot);
                if (string.IsNullOrEmpty(native) || !Path.IsPathRooted(native) ||
                    !string.Equals(Path.GetExtension(native), ".bin", StringComparison.OrdinalIgnoreCase))
                    return false;
                native = Path.GetFullPath(native);
                string parent = Path.GetDirectoryName(native);
                if (parent == null || (dir != null && !string.Equals(dir, parent, PathComparison)))
                    return false;
                if (File.Exists(native) && (File.GetAttributes(native) & FileAttributes.ReparsePoint) != 0)
                    return false;
                dir = parent;
            }
            return !string.Equals(install, dir, PathComparison) &&
                string.Equals(id, ReadMarker(dir), StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                   ex is ArgumentException || ex is NotSupportedException)
        {
            return false;
        }
    }

}
