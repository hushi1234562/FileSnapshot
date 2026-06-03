namespace FileSnapshot.Core;

 // 定义进度信息类
public class ScanProgressInfo
{
    public int Percent { get; set; }
    public string CurrentFile { get; set; } = "";
    public int Processed { get; set; }
    public int Total { get; set; }
    public string Sha256 { get; set; } = "";
}

public class ScannerService
{
    public bool EnableHash { get; set; } = false;


// 修改方法签名
public async Task<List<FileRecord>> ScanAsync(
    string rootPath,
    bool enableHash = false,
    IProgress<ScanProgressInfo>? progress = null)  // 改为详细进度类型
{
    return await Task.Run(() =>
    {
        var result = new List<FileRecord>();
        bool useHash = EnableHash || enableHash;

        var allFiles = new List<string>();
        int processed = 0;
        int total = 0;

        // 手动递归获取文件，跳过无权限或系统目录
        void GetFilesRecursive(string dir)
        {
            try
            {
                var dirInfo = new DirectoryInfo(dir);

                // 仅过滤根目录或受保护属性影响的系统文件时更保守
                bool isRoot = string.Equals(dir.TrimEnd('\\', '/'), rootPath.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
                if (isRoot)
                {
                    // 仅当目标是个单独的不可访问盘符但仍然能够被 Enumerate 探测时进行处理
                }
                else
                {
                    // 使用更加严格的目录跳过判定 (通常隐藏+系统共同组成的保护才需要跳过)
                    if ((dirInfo.Attributes & FileAttributes.System) == FileAttributes.System && 
                        (dirInfo.Attributes & FileAttributes.Hidden) == FileAttributes.Hidden)
                    {
                        return; // 跳过系统隐藏保护目录（例如 System Volume Information）
                    }
                }

                // 添加当前目录的文件
                allFiles.AddRange(Directory.EnumerateFiles(dir));

                // 递归子目录
                foreach (var subDir in Directory.EnumerateDirectories(dir))
                {
                    GetFilesRecursive(subDir);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // 跳过无访问权限的目录
            }
            catch (Exception)
            {
                // 忽略其他可能导致中断的异常
            }
        }

        GetFilesRecursive(rootPath);
        total = allFiles.Count;

        foreach (var file in allFiles)
        {
            try
            {
                var info = new FileInfo(file);

                var record = new FileRecord
                {
                    FileName = info.Name,
                    RelativePath = Path.GetRelativePath(rootPath, file),
                    Size = info.Length,
                    LastModified = info.LastWriteTimeUtc
                };

                if (useHash)
                {
                    record.Sha256 = HashService.ComputeSHA256(file);
                }

                result.Add(record);
            }
            catch { }

            processed++;
            progress?.Report(new ScanProgressInfo
            {
                Percent = total > 0 ? (processed * 100) / total : 100,
                CurrentFile = Path.GetFileName(file),
                Processed = processed,
                Total = total
            });
        }

        return result;
    });
}
}
