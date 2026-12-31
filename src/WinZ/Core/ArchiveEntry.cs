namespace WinZ.Core;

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
    public string Crc { get; set; } = "";
    public string Method { get; set; } = "";
    public bool Encrypted { get; set; }

    public string TypeDescription
    {
        get
        {
            if (IsDirectory) return "File folder";
            string ext = Path.GetExtension(Name);
            if (string.IsNullOrEmpty(ext)) return "File";
            return $"{ext.TrimStart('.').ToUpperInvariant()} File";
        }
    }
}

public sealed class ArchiveSummary
{
    public string FilePath { get; set; } = "";
    public string ArchiveType { get; set; } = "";
    public long PhysicalSize { get; set; }
    public long HeadersSize { get; set; }
    public string Method { get; set; } = "";
    public bool Solid { get; set; }
    public int FileCount { get; set; }
    public int FolderCount { get; set; }
    public long TotalUncompressedSize { get; set; }
    public long TotalCompressedSize { get; set; }
    public bool HasEncryptedEntries { get; set; }
}
