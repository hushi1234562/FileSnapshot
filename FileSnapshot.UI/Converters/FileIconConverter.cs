using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FileSnapshot.UI.Converters;

public class FileIconConverter : IValueConverter
{
    // Windows API 获取文件图标
    [DllImport("shell32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    private const uint SHGFI_ICON = 0x100;
    private const uint SHGFI_LARGEICON = 0x0;
    private const uint SHGFI_SMALLICON = 0x1;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x10;

    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value == null) return null;

        string fileName = "";
        bool isDirectory = false;

        if (value is Models.FileTreeNode node)
        {
            fileName = node.FileName;
            isDirectory = node.IsDirectory;
        }
        else if (value is Core.FileRecord record) // 根据实际命名空间调整
        {
            fileName = record.FileName;
            // 如果记录中有标识是否为目录则赋值，没有则默认当作文件
            isDirectory = false; 
        }
        else if (value is string s)
        {
            fileName = s;
        }

        if (string.IsNullOrEmpty(fileName))
            return null;

        try
        {
            // 获取文件扩展名对应的图标
            SHFILEINFO shfi = new SHFILEINFO();
            uint flags = SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES;

            uint fileAttributes = 0x80; // FILE_ATTRIBUTE_NORMAL
            string pathForIcon = ".file";

            if (isDirectory)
            {
                fileAttributes = 0x10; // FILE_ATTRIBUTE_DIRECTORY
                pathForIcon = "Folder";
            }
            else
            {
                // 使用扩展名获取图标（不需要文件存在）
                string extension = Path.GetExtension(fileName);
                if (string.IsNullOrEmpty(extension))
                {
                    pathForIcon = ".file"; // 无扩展名时使用默认文件图标
                }
                else
                {
                    pathForIcon = extension;
                }
            }

            SHGetFileInfo(pathForIcon, fileAttributes, ref shfi, (uint)Marshal.SizeOf(shfi), flags);

            if (shfi.hIcon != IntPtr.Zero)
            {
                // 转换为 WPF 可用的 ImageSource
                ImageSource source = Imaging.CreateBitmapSourceFromHIcon(
                    shfi.hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());

                // 销毁原生图标（避免内存泄漏）
                DestroyIcon(shfi.hIcon);

                return source;
            }
        }
        catch
        {
            // 获取图标失败，返回默认图标
        }

        return null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool DestroyIcon(IntPtr hIcon);

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
