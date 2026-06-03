using FileSnapshot.Core;
using FileSnapshot.Database;
using FileSnapshot.UI.Models;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FileSnapshot.UI;

public partial class MainWindow : Window
{
    private SnapshotRepository? _repo;
    private List<FileRecord> _currentFiles = new List<FileRecord>();
    private ObservableCollection<FileTreeNode> _treeNodes = new ObservableCollection<FileTreeNode>();

    public MainWindow()
    {
        InitializeComponent();

        // 绑定搜索框事件
        SearchBox.GotFocus += SearchBox_GotFocus;
        SearchBox.LostFocus += SearchBox_LostFocus;

        // 初始化占位符
        if (!string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchPlaceholder.Visibility = Visibility.Collapsed;
        }

        LoadSnapshots();
        SnapshotList.SelectionChanged += SnapshotList_SelectionChanged;

        // 在 InitializeComponent 之后订阅视图切换事件，避免初始化期间触发导致控件为 null
        TableViewRadio.Checked += ViewMode_Changed;
        TreeViewRadio.Checked += ViewMode_Changed;

        // 确保初始视图正确：在 Loaded 事件中执行，确保所有命名控件已创建并赋值
        this.Loaded += (s, e) =>
        {
            ViewMode_Changed(TableViewRadio, new RoutedEventArgs());
        };
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
{
    var path = FolderBox.Text;

    if (!Directory.Exists(path))
    {
        MessageBox.Show("请选择有效的文件夹路径", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    // 显示进度条区域
    var progressPanel = (StackPanel)ScanProgress.Parent;
    progressPanel.Visibility = Visibility.Visible;
    ScanProgress.Value = 0;
    ProgressText.Text = "正在扫描文件...";

    try
    {
        var scanner = new ScannerService();
        bool enableHash = EnableHashCheck.IsChecked == true;
        var progress = new Progress<ScanProgressInfo>(info =>
        {
            ScanProgress.Value = info.Percent;
            ProgressText.Text = $"正在扫描：{info.CurrentFile} ({info.Processed}/{info.Total})";
        });

        var files = await scanner.ScanAsync(path, enableHash, progress);

        // 保存快照
        string snapshotDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");

        Directory.CreateDirectory(snapshotDir);

        string folderName = new DirectoryInfo(path).Name;
        // 如果选择的是整个磁盘（如 S:\），文件夹名称会获取到空或盘符字符串，处理一下：
        if (string.IsNullOrEmpty(folderName) || path.EndsWith(":\\"))
        {
            folderName = path.TrimEnd('\\', ':');
        }

        string snapshotName = $"{folderName}_{DateTime.Now:yyyy-MM-dd_HHmmss}.db";
        string db = Path.Combine(snapshotDir, snapshotName);

        _repo = new SnapshotRepository(db);
        _repo.Initialize();
        _repo.SaveSnapshot(files);

        _currentFiles = files;
        FilesGrid.ItemsSource = files;
        LoadSnapshots();

        // 显示完成信息
        string hashInfo = enableHash ? " (含 SHA256)" : "";
        MessageBox.Show(
            $"扫描完成！\n\n文件数量：{files.Count}\n保存位置：{db}\n校验内容：{(enableHash ? "是" : "否")}",
            "创建快照完成",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
    catch (Exception ex)
    {
        MessageBox.Show($"扫描失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }
    finally
    {
        // 隐藏进度条区域
        progressPanel.Visibility = Visibility.Collapsed;
        ScanProgress.Value = 0;
        ProgressText.Text = "";
    }
}

// 辅助方法：生成进度文字
private string GetFileCountText(int percent, bool enableHash)
{
    // 这里可以根据需要显示更详细的信息
    if (enableHash)
    {
        return $"{percent}% (计算 SHA256 较慢，请耐心等待)";
    }
    return $"{percent}%";
}

    private void LoadSnapshots()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");

        if (!Directory.Exists(dir))
            return;

        SnapshotList.ItemsSource = Directory.GetFiles(dir, "*.db")
            .Select(Path.GetFileName)
            .OrderByDescending(x => x)
            .ToList();
    }

    private async void Compare_Click(object sender, RoutedEventArgs e)
{
    // 检查是否选中快照
    if (SnapshotList.SelectedItem == null)
    {
        MessageBox.Show("请先选择一个快照", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        return;
    }

    // 检查是否选择了要比较的目录
    string path = FolderBox.Text;
    if (!Directory.Exists(path))
    {
        MessageBox.Show("请先选择一个要比较的目录", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        return;
    }

    try
    {
        // 获取快照文件路径
        string snapshotDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");

        string db = Path.Combine(snapshotDir, SnapshotList.SelectedItem.ToString()!);

        // 加载快照中的文件
        var repo = new SnapshotRepository(db);
        var snapshotFiles = repo.GetAllFiles();

        // 扫描当前目录
        var scanner = new ScannerService();
        var currentFiles = await scanner.ScanAsync(path);

        // 比较差异
        var diff = new DiffService().Compare(snapshotFiles, currentFiles);

        // 显示结果
        FilesGrid.ItemsSource = diff;
        // diff 是 DiffResult 列表（非 FileRecord），因此不更新 _currentFiles（树形视图使用 FileRecord 列表）

        // 导出 CSV 到桌面
        ExportCsv(diff);

        // 统计并显示结果
        int missing = diff.Count(x => x.Status == "缺失");
        int added = diff.Count(x => x.Status == "新增");
        int modified = diff.Count(x => x.Status == "已修改");

        MessageBox.Show(
            $"""
            比较完成

            缺失：{missing}
            新增：{added}
            修改：{modified}
            """,
            "比较结果",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
    catch (Exception ex)
    {
        MessageBox.Show($"比较失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        dialog.Title = "请选择需要建立快照的目录";

        if (dialog.ShowDialog() == true)
        {
            FolderBox.Text = dialog.FolderName;
        }
    }


    private void ExportCsv(List<DiffResult> results)
{
    var dialog = new SaveFileDialog
    {
        FileName = $"Recovery_{DateTime.Now:yyyyMMddHHmmss}.csv",
        Filter = "CSV文件|*.csv|所有文件|*.*",
        Title = "保存恢复清单"
    };

    if (dialog.ShowDialog() == true)
    {
        using var writer = new StreamWriter(dialog.FileName, false, System.Text.Encoding.UTF8);

        // 写入表头（增加 LastModified）
        writer.WriteLine("FileName,RelativePath,Status,Size,LastModified");

        // 写入数据
        foreach (var item in results)
        {
            // 处理 CSV 中的特殊字符（如逗号）
            string fileName = item.FileName.Contains(",") ? $"\"{item.FileName}\"" : item.FileName;
            string relativePath = item.RelativePath.Contains(",") ? $"\"{item.RelativePath}\"" : item.RelativePath;

            writer.WriteLine($"{fileName},{relativePath},{item.Status},{item.Size},{item.LastModified:yyyy-MM-dd HH:mm:ss}");
        }

        MessageBox.Show($"导出成功！\n\n文件保存位置：\n{dialog.FileName}", "导出完成", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

private void SnapshotList_SelectionChanged(object sender, SelectionChangedEventArgs e)
{
    if (SnapshotList.SelectedItem == null) return;

    try
    {
        string selectedFile = SnapshotList.SelectedItem.ToString();
        string snapshotDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");
        string dbPath = Path.Combine(snapshotDir, selectedFile);

        // 加载快照数据
        var repo = new SnapshotRepository(dbPath);
        var files = repo.GetAllFiles();

        // 保存用于树形/表格视图的数据
        _currentFiles = files;

        // 显示在右侧表格或树形视图
        if (TableViewRadio != null && TreeViewRadio != null)
        {
            if (TableViewRadio.IsChecked == true)
            {
                TableViewRadio.IsChecked = false;
                TableViewRadio.IsChecked = true;
            }
            else if (TreeViewRadio.IsChecked == true)
            {
                TreeViewRadio.IsChecked = false;
                TreeViewRadio.IsChecked = true;
            }
            else
            {
                TableViewRadio.IsChecked = true;
            }
        }

        // 更新 _repo 以便搜索功能使用
        _repo = repo;

        // 清空搜索框
        SearchBox.Text = "";

        // 可选：显示加载的快照名称
        Title = $"FileSnapshot - {selectedFile}";
    }
    catch (Exception ex)
    {
        System.Windows.MessageBox.Show($"加载快照失败：{ex.Message}", "错误",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        SearchPlaceholder.Visibility = Visibility.Collapsed;
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SearchBox.Text))
        {
            SearchPlaceholder.Visibility = Visibility.Visible;
        }
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        SearchBox.Focus();
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        ClearSearchButton.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchPlaceholder.Visibility = Visibility.Visible;
        }
        else
        {
            SearchPlaceholder.Visibility = Visibility.Collapsed;
        }

        if (_repo == null) return;

        var results = _repo.Search(SearchBox.Text);
        _currentFiles = results;

        if (TableViewRadio.IsChecked == true)
        {
            FilesGrid.ItemsSource = results;
        }
        else
        {
            BuildTreeView(results);
        }
    }

    private void ViewMode_Changed(object sender, RoutedEventArgs e)
{
    // 安全检查
    if (FilesGrid == null || FileTreeView == null || _currentFiles == null)
    {
        System.Diagnostics.Debug.WriteLine("ViewMode_Changed: 控件未初始化");
        return;
    }

    try
    {
        if (TableViewRadio.IsChecked == true)
        {
            FilesGrid.Visibility = Visibility.Visible;
            FileTreeView.Visibility = Visibility.Collapsed;
            FilesGrid.ItemsSource = _currentFiles;
        }
        else
        {
            FilesGrid.Visibility = Visibility.Collapsed;
            FileTreeView.Visibility = Visibility.Visible;
            BuildTreeView(_currentFiles);
        }
    }
    catch (Exception ex)
    {
        Debug.WriteLine($"ViewMode_Changed 异常: {ex.Message}");
    }
}

    private void BuildTreeView(List<FileRecord> files)
    {
        _treeNodes.Clear();

        var root = new FileTreeNode { FileName = "根目录", IsDirectory = true };
        var pathMap = new Dictionary<string, FileTreeNode>();
        pathMap[""] = root;

        foreach (var file in files.OrderBy(f => f.RelativePath))
        {
            string path = file.RelativePath;
            string[] parts = path.Split('\\', '/');
            string currentPath = "";

            for (int i = 0; i < parts.Length; i++)
            {
                string prevPath = currentPath;
                currentPath = string.IsNullOrEmpty(currentPath) ? parts[i] : currentPath + "\\" + parts[i];

                if (!pathMap.ContainsKey(currentPath))
                {
                    bool isLast = (i == parts.Length - 1);
                    var node = new FileTreeNode
                    {
                        FileName = parts[i],
                        RelativePath = currentPath,
                        FullPath = currentPath,
                        Size = isLast ? file.Size : 0,
                        LastModified = isLast ? file.LastModified : DateTime.MinValue,
                        IsDirectory = !isLast
                    };

                    pathMap[prevPath].Children.Add(node);
                    pathMap[currentPath] = node;
                }
            }
        }

        FileTreeView.ItemsSource = root.Children;
        FileTreeView.ItemTemplate = (HierarchicalDataTemplate)Resources["FileTreeNodeTemplate"];
    }

private async void OpenRecoveryCenter_Click(object sender, RoutedEventArgs e)
{
    if (SnapshotList.SelectedItem == null)
    {
        MessageBox.Show("请先选择一个快照", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        return;
    }

    try
    {
        // 获取快照路径
        string snapshotDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");

        string db = Path.Combine(snapshotDir, SnapshotList.SelectedItem.ToString()!);

        // 加载快照中的所有文件
        var repo = new SnapshotRepository(db);
        var snapshotFiles = repo.GetAllFiles();

        // 获取当前目录的文件（可选，用于对比）
        string currentPath = FolderBox.Text;
        List<FileRecord> currentFiles = new List<FileRecord>();

        if (Directory.Exists(currentPath))
        {
            var scanner = new ScannerService();
            currentFiles = await scanner.ScanAsync(currentPath, false);
        }

        // 计算缺失文件
        var missingFiles = new List<RecoveryItem>();
        var currentPaths = currentFiles.Select(f => f.RelativePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var file in snapshotFiles)
        {
            if (!currentPaths.Contains(file.RelativePath))
            {
                missingFiles.Add(new RecoveryItem
                {
                    FileName = file.FileName,
                    RelativePath = file.RelativePath,
                    Size = file.Size,
                    Status = "缺失"
                });
            }
        }

        // 打开恢复窗口
        string snapshotName = Path.GetFileNameWithoutExtension(SnapshotList.SelectedItem.ToString()!);
        var recoveryWindow = new RecoveryWindow(missingFiles, snapshotName);
        recoveryWindow.Owner = this;
        recoveryWindow.ShowDialog();
    }
    catch (Exception ex)
    {
        MessageBox.Show($"打开恢复中心失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

private void FilesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
{
    var selectedFile = FilesGrid.SelectedItem as FileRecord;
    if (selectedFile == null) return;

    try
    {
        // 获取快照路径和完整文件路径
        string snapshotDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FileSnapshot");

        string? selectedSnapshot = SnapshotList.SelectedItem?.ToString();
        if (string.IsNullOrEmpty(selectedSnapshot)) return;

        string dbPath = Path.Combine(snapshotDir, selectedSnapshot);

        // 注意：这里打开的是当前目录中的文件，而不是快照中的（快照只存元数据）
        string currentDir = FolderBox.Text;
        string fullPath = Path.Combine(currentDir, selectedFile.RelativePath);

        if (File.Exists(fullPath))
        {
            // 用系统默认程序打开文件
            Process.Start(new ProcessStartInfo
            {
                FileName = fullPath,
                UseShellExecute = true
            });
        }
        else
        {
            MessageBox.Show($"文件不存在：{fullPath}\n\n请确保当前目录正确。",
                "文件不存在", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    catch (Exception ex)
    {
        MessageBox.Show($"打开文件失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

// 右键菜单：打开文件
private void OpenFile_Click(object sender, RoutedEventArgs e)
{
    var menuItem = sender as MenuItem;
    var contextMenu = menuItem?.Parent as ContextMenu;
    var stackPanel = contextMenu?.PlacementTarget as StackPanel;
    var fileRecord = stackPanel?.Tag as FileRecord;

    if (fileRecord == null) return;

    string currentDir = FolderBox.Text;
    string fullPath = Path.Combine(currentDir, fileRecord.RelativePath);

    if (File.Exists(fullPath))
    {
        Process.Start(new ProcessStartInfo { FileName = fullPath, UseShellExecute = true });
    }
}

// 右键菜单：打开所在文件夹
private void OpenFolder_Click(object sender, RoutedEventArgs e)
{
    var menuItem = sender as MenuItem;
    var contextMenu = menuItem?.Parent as ContextMenu;
    var stackPanel = contextMenu?.PlacementTarget as StackPanel;
    var fileRecord = stackPanel?.Tag as FileRecord;

    if (fileRecord == null) return;

    string currentDir = FolderBox.Text;
    string fullPath = Path.Combine(currentDir, fileRecord.RelativePath);
    string folderPath = Path.GetDirectoryName(fullPath);

    if (Directory.Exists(folderPath))
    {
        Process.Start("explorer.exe", folderPath);
    }
}

// 右键菜单：复制文件路径
private void CopyPath_Click(object sender, RoutedEventArgs e)
{
    var menuItem = sender as MenuItem;
    var contextMenu = menuItem?.Parent as ContextMenu;
    var stackPanel = contextMenu?.PlacementTarget as StackPanel;
    var fileRecord = stackPanel?.Tag as FileRecord;

    if (fileRecord == null) return;

    string currentDir = FolderBox.Text;
    string fullPath = Path.Combine(currentDir, fileRecord.RelativePath);

    Clipboard.SetText(fullPath);
    MessageBox.Show("文件路径已复制到剪贴板", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
}

// 右键菜单：复制文件夹路径
private void CopyFolderPath_Click(object sender, RoutedEventArgs e)
{
    var menuItem = sender as MenuItem;
    var contextMenu = menuItem?.Parent as ContextMenu;
    var stackPanel = contextMenu?.PlacementTarget as StackPanel;
    var fileRecord = stackPanel?.Tag as FileRecord;

    if (fileRecord == null) return;

    string currentDir = FolderBox.Text;
    string fullPath = Path.Combine(currentDir, fileRecord.RelativePath);
    string folderPath = Path.GetDirectoryName(fullPath);

    Clipboard.SetText(folderPath);
    MessageBox.Show("文件夹路径已复制到剪贴板", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
}
}
