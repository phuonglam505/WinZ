using System.Security;

namespace WinZ.Core.Security;

public static class LongPathHelper
{
    public static string ToExtendedPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;
        string full = Path.GetFullPath(path);
        if (full.Length < 240 || full.StartsWith(@"\\?\", StringComparison.Ordinal))
            return full;

        return full.StartsWith(@"\\", StringComparison.Ordinal)
            ? @"\\?\UNC\" + full[2..]
            : @"\\?\" + full;
    }

    public static string StripExtendedPrefix(string path)
    {
        if (path.StartsWith(@"\\?\UNC\", StringComparison.Ordinal))
            return @"\\" + path[8..];
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
            return path[4..];
        return path;
    }
}

public static class ArchiveSecurity
{
    /// <summary>
    /// Validates an archive entry path against Zip Slip / Path Traversal attacks
    /// (e.g., "../../Windows/System32/evil.dll", drive-rooted paths, or alternate data streams).
    /// </summary>
    public static string GetSafeExtractPath(string destinationRoot, string entryRelativePath)
    {
        if (string.IsNullOrWhiteSpace(entryRelativePath))
            throw new ArgumentException("Đường dẫn mục nén rỗng.");

        string normalized = entryRelativePath.Replace('/', '\\').Trim();
        while (normalized.StartsWith(@".\", StringComparison.Ordinal))
            normalized = normalized[2..];

        if (normalized.StartsWith('\\') || Path.IsPathRooted(normalized) || normalized.Contains(':'))
            throw new SecurityException($"Chặn đường dẫn tuyệt đối hoặc ổ đĩa không an toàn: {entryRelativePath}");

        string cleanRoot = LongPathHelper.StripExtendedPrefix(Path.GetFullPath(destinationRoot)).TrimEnd('\\') + "\\";
        string combined = Path.GetFullPath(Path.Combine(cleanRoot, normalized));

        if (!combined.StartsWith(cleanRoot, StringComparison.OrdinalIgnoreCase))
            throw new SecurityException($"Phát hiện tấn công vượt thư mục (Zip Slip): {entryRelativePath}");

        return LongPathHelper.ToExtendedPath(combined);
    }

    public static void ValidateAllEntries(string destinationRoot, IEnumerable<string> entryPaths)
    {
        foreach (string entry in entryPaths)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            _ = GetSafeExtractPath(destinationRoot, entry);
        }
    }

    public static void ValidateEntryNotMaliciousSymlink(string entryPath, string attributes)
    {
        if (!string.IsNullOrEmpty(attributes) && attributes.Contains('L', StringComparison.OrdinalIgnoreCase))
            throw new SecurityException($"Chặn liên kết mềm (symlink) tiềm ẩn nguy cơ bảo mật: {entryPath}");
    }
}
