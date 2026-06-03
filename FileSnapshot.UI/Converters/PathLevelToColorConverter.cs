using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FileSnapshot.UI.Converters;

public class PathLevelToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string path = value as string;
        if (string.IsNullOrEmpty(path)) return Brushes.Black;

        int level = path.Split('\\', '/').Length;

        // 根据层级返回不同颜色
        return level switch
        {
            1 => Brushes.DarkBlue,      // 根目录文件（深蓝色）
            2 => Brushes.DarkGreen,     // 第2层（深绿色）
            3 => Brushes.DarkOrange,    // 第3层（橙色）
            4 => Brushes.Purple,        // 第4层（紫色）
            _ => Brushes.Gray           // 更深层（灰色）
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
