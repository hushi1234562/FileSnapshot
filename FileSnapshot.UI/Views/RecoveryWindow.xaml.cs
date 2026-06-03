using System.IO;
using System.Windows;
using System.Windows.Controls;
using FileSnapshot.Core;

namespace FileSnapshot.UI;

public partial class RecoveryWindow : Window
{
    private List<RecoveryItem> _allMissingFiles;
    private string _snapshotName;

    public RecoveryWindow(List<RecoveryItem> missingFiles, string snapshotName)
    {
        InitializeComponent();

        _allMissingFiles = missingFiles;
        _snapshotName = snapshotName;

        // 设置标题
        Title = $"恢复中心 - {_snapshotName}";

        // 显示统计
        long totalSize = missingFiles.Sum(f => f.Size);
        StatsText.Text = $"共 {missingFiles.Count} 个缺失文件，总大小: {FormatSize(totalSize)}";

        // 绑定数据
        RecoveryGrid.ItemsSource = missingFiles;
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

    private void ExportSimple_Click(object sender, RoutedEventArgs e)
{
    // 只导出状态为"缺失"的文件
    var missingFiles = _allMissingFiles.Where(f => f.Status == "缺失").ToList();

    if (missingFiles.Count == 0)
    {
        MessageBox.Show("没有缺失文件可导出", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        return;
    }

    var dialog = new Microsoft.Win32.SaveFileDialog
    {
        FileName = $"MissingFiles_{_snapshotName}_{DateTime.Now:yyyyMMddHHmmss}.csv",
        Filter = "CSV文件|*.csv|所有文件|*.*",
        Title = "导出缺失文件报告"
    };

    if (dialog.ShowDialog() == true)
    {
        using var writer = new StreamWriter(dialog.FileName, false, System.Text.Encoding.UTF8);

        // 写入表头
        writer.WriteLine("FileName,RelativePath");

        // 只写入缺失文件
        foreach (var item in missingFiles)
        {
            writer.WriteLine($"{item.FileName},{item.RelativePath}");
        }

        MessageBox.Show($"导出成功！\n\n" +
                       $"导出文件数：{missingFiles.Count}\n" +
                       $"保存位置：{dialog.FileName}",
                       "导出完成",
                       MessageBoxButton.OK,
                       MessageBoxImage.Information);
    }
}

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchPlaceholder.Visibility = Visibility.Visible;
        }
        else
        {
            SearchPlaceholder.Visibility = Visibility.Collapsed;
        }

        string keyword = SearchBox.Text.Trim();

        if (string.IsNullOrEmpty(keyword))
        {
            RecoveryGrid.ItemsSource = _allMissingFiles;
        }
        else
        {
            var filtered = _allMissingFiles
                .Where(f => f.FileName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           f.RelativePath.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();

            RecoveryGrid.ItemsSource = filtered;
            StatsText.Text = $"搜索到 {filtered.Count} / {_allMissingFiles.Count} 个文件";
        }
    }

    private void ExportDetailed_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"MissingFiles_{_snapshotName}_{DateTime.Now:yyyyMMddHHmmss}.csv",
            Filter = "CSV文件|*.csv|所有文件|*.*",
            Title = "导出缺失文件清单"
        };

        if (dialog.ShowDialog() == true)
        {
            using var writer = new StreamWriter(dialog.FileName, false, System.Text.Encoding.UTF8);

            // 写入表头
            writer.WriteLine("FileName,RelativePath,Size,Status");

            // 写入数据
            foreach (var item in _allMissingFiles)
            {
                writer.WriteLine($"{item.FileName},{item.RelativePath},{item.Size},{item.Status}");
            }

            MessageBox.Show($"导出成功！\n\n文件保存位置：\n{dialog.FileName}",
                          "导出完成",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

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
