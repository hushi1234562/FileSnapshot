namespace FileSnapshot.Core;

public class DiffService
{
    public List<DiffResult> Compare(
    List<FileRecord> snapshotFiles,
    List<FileRecord> currentFiles)
{
    var result = new List<DiffResult>();

    var currentMap = currentFiles.ToDictionary(
        x => x.RelativePath,
        StringComparer.OrdinalIgnoreCase);

    var snapshotMap = snapshotFiles.ToDictionary(
        x => x.RelativePath,
        StringComparer.OrdinalIgnoreCase);

    // 缺失文件
    foreach (var file in snapshotFiles)
    {
        if (!currentMap.ContainsKey(file.RelativePath))
        {
            result.Add(new DiffResult
            {
                FileName = file.FileName,
                RelativePath = file.RelativePath,
                Size = file.Size,
                Status = "缺失",
                LastModified = file.LastModified
            });
        }
    }

    // 新增文件
    foreach (var file in currentFiles)
    {
        if (!snapshotMap.ContainsKey(file.RelativePath))
        {
            result.Add(new DiffResult
            {
                FileName = file.FileName,
                RelativePath = file.RelativePath,
                Size = file.Size,
                Status = "新增",
                LastModified = file.LastModified
            });
        }
    }

    // 修改文件 - 智能比对
    foreach (var file in snapshotFiles)
    {
        if (!currentMap.TryGetValue(file.RelativePath, out var current))
        {
            continue;
        }

        bool isModified = false;

        // 优先使用 SHA256 比对（如果存在）
        if (!string.IsNullOrEmpty(file.Sha256) && !string.IsNullOrEmpty(current.Sha256))
        {
            if (file.Sha256 != current.Sha256)
            {
                isModified = true;
            }
        }
        // 降级使用大小+时间比对
        else if (file.Size != current.Size || file.LastModified != current.LastModified)
        {
            isModified = true;
        }

        if (isModified)
        {
            result.Add(new DiffResult
            {
                FileName = file.FileName,
                RelativePath = file.RelativePath,
                Size = current.Size,
                Status = "已修改",
                LastModified = current.LastModified
            });
        }
    }

    return result
        .OrderBy(x => x.Status)
        .ThenBy(x => x.RelativePath)
        .ToList();
}
}
