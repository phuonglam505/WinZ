namespace WinZ.Core.Cli;

public static class CliArgumentHandler
{
    public static string SuggestArchiveBaseName(IReadOnlyList<string> selectedPaths)
    {
        if (selectedPaths.Count == 0) return "TepNen";
        if (selectedPaths.Count == 1)
        {
            string p = selectedPaths[0].TrimEnd('\\');
            if (Directory.Exists(p)) return new DirectoryInfo(p).Name;
            string name = Path.GetFileNameWithoutExtension(p);
            return string.IsNullOrWhiteSpace(name) ? "TepNen" : name;
        }

        string? parentDir = Path.GetDirectoryName(selectedPaths[0].TrimEnd('\\'));
        if (!string.IsNullOrEmpty(parentDir))
        {
            string folderName = new DirectoryInfo(parentDir).Name.TrimEnd('\\', ':');
            if (!string.IsNullOrWhiteSpace(folderName) && folderName.Length > 1)
                return folderName;
        }
        return "TepNen";
    }
}
