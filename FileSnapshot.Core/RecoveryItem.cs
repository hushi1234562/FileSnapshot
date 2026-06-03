namespace FileSnapshot.Core;

public class RecoveryItem
{
    public string FileName { get; set; } = "";
    public string RelativePath { get; set; } = "";
    public long Size { get; set; }
    public string Status { get; set; } = "";

    // 辅助属性：显示文件大小
    public string SizeFormatted => FormatSize(Size);

    private string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
