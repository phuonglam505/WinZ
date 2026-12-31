namespace WinZ.Core.Engine;

public enum OverwriteMode
{
    OverwriteAll,
    SkipExisting,
    RenameExtracted,
    RenameExisting
}

public sealed class ArchiveEntry
{
    public string FullPath { get; set; } = "";
    public string Name { get; set; } = "";
    public string DirectoryPath { get; set; } = "";
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public long PackedSize { get; set; }
    public DateTime? Modified { get; set; }
    public string Attributes { get; set; } = "";
    public string Crc32 { get; set; } = "";
    public string Method { get; set; } = "";
    public bool Encrypted { get; set; }

    public string SizeDisplay => IsDirectory ? "" : SevenZipService.FormatSize(Size);
    public string PackedSizeDisplay => IsDirectory ? "" : (PackedSize > 0 ? SevenZipService.FormatSize(PackedSize) : "");
    public string RatioDisplay
    {
        get
        {
            if (IsDirectory || Size <= 0 || PackedSize <= 0) return "";
            int pct = (int)Math.Round(100.0 * PackedSize / Size);
            return $"{pct}%";
        }
    }

    public string TypeDisplay
    {
        get
        {
            if (IsDirectory) return "Thư mục";
            string ext = Path.GetExtension(Name);
            return string.IsNullOrEmpty(ext) ? "Tệp tin" : $"Tệp {ext.TrimStart('.').ToUpperInvariant()}";
        }
    }

    public string ModifiedDisplay => Modified?.ToString("dd/MM/yyyy HH:mm") ?? "";
}

public sealed class ArchiveSummary
{
    public string FilePath { get; set; } = "";
    public string ArchiveType { get; set; } = "";
    public long PhysicalSize { get; set; }
    public string Method { get; set; } = "";
    public bool Solid { get; set; }
    public int FileCount { get; set; }
    public int FolderCount { get; set; }
    public long TotalUncompressedSize { get; set; }
    public long TotalCompressedSize { get; set; }
    public bool HasEncryptedEntries { get; set; }
}

public sealed class AddArchiveOptions
{
    public required string ArchivePath { get; init; }
    public required IReadOnlyList<string> SourcePaths { get; init; }
    public string Format { get; init; } = "7z";
    public int CompressionLevel { get; init; } = 5;
    public string? SplitVolume { get; init; }
    public string? Password { get; init; }
    public bool EncryptHeaders { get; init; }
    public bool SolidArchive { get; init; } = true;
    public bool DeleteAfterArchiving { get; init; }
    public string? WorkingDirectory { get; init; }
}

public sealed class ExtractOptions
{
    public required string ArchivePath { get; init; }
    public required string OutputDirectory { get; init; }
    public IReadOnlyList<string>? SpecificEntries { get; init; }
    public bool KeepFullPaths { get; init; } = true;
    public OverwriteMode Overwrite { get; init; } = OverwriteMode.OverwriteAll;
    public string? Password { get; init; }
    public long ExpectedTotalBytes { get; init; }
}

public sealed record TransferProgress(
    int Percent,
    string StatusText,
    double SpeedMBps = 0,
    TimeSpan? Eta = null);

public sealed record OperationResult(bool Success, int ExitCode, string Output, string ErrorMessage);
