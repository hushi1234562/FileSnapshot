using System.Collections.ObjectModel;

namespace FileSnapshot.UI.Models;

/// <summary>
/// 文件树节点模型
/// </summary>
public class FileTreeNode
{
    /// <summary>
    /// 文件名或文件夹名
    /// </summary>
    public string FileName { get; set; } = "";

    /// <summary>
    /// 相对路径
    /// </summary>
    public string RelativePath { get; set; } = "";

    /// <summary>
    /// 完整路径
    /// </summary>
    public string FullPath { get; set; } = "";

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// 是否是文件夹
    /// </summary>
    public bool IsDirectory { get; set; }

    /// <summary>
    /// 子节点集合
    /// </summary>
    public ObservableCollection<FileTreeNode> Children { get; set; } = new ObservableCollection<FileTreeNode>();

    /// <summary>
    /// 显示名称（TreeView 中显示的内容）
    /// </summary>
    public string DisplayName => FileName;
}
