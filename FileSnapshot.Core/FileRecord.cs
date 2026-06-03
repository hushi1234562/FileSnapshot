namespace FileSnapshot.Core;

public class FileRecord
{
    public string FileName { get; set; } = "";

    public string RelativePath { get; set; } = "";

    public long Size { get; set; }

    public DateTime LastModified { get; set; }

    public string Sha256 { get; set; } = "";
}
