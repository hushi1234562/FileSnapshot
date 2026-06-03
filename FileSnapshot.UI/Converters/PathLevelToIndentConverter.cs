using System;
using System.Globalization;
using System.Windows.Data;

namespace FileSnapshot.UI.Converters;

public class PathLevelToIndentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string path = value as string;
        if (string.IsNullOrEmpty(path)) return "";

        int level = path.Split('\\', '/').Length;
        // 返回对应层级的空格缩进（每个层级4个空格）
        return new string(' ', (level - 1) * 4);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
