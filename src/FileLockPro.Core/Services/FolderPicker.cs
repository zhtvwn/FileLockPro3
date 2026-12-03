using System.Runtime.InteropServices;
using System.Text;

namespace FileLockPro.Core.Services;

/// <summary>
/// 调用 Windows 原生文件夹选择对话框（SHBrowseForFolder）。
/// 兼容 Win7/Win8/Win10/Win11，不依赖 WPF 或 WinForms 的文件夹对话框实现。
/// </summary>
public static class FolderPicker
{
    private const uint BIF_RETURNONLYFSDIRS = 0x00000001;
    private const uint BIF_NEWDIALOGSTYLE = 0x00000040;
    private const uint BIF_EDITBOX = 0x00000010;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BROWSEINFO
    {
        public IntPtr hwndOwner;
        public IntPtr pidlRoot;
        public IntPtr pszDisplayName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszTitle;
        public uint ulFlags;
        public IntPtr lpfn;
        public IntPtr lParam;
        public int iImage;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHBrowseForFolder(ref BROWSEINFO lpbi);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SHGetPathFromIDList(IntPtr pidl, StringBuilder pszPath);

    [DllImport("ole32.dll")]
    private static extern void CoTaskMemFree(IntPtr pv);

    /// <summary>显示文件夹选择对话框，返回选中路径；取消返回 null。</summary>
    public static string? Show(string title)
    {
        var bi = new BROWSEINFO
        {
            hwndOwner = IntPtr.Zero,
            pidlRoot = IntPtr.Zero,
            lpszTitle = title,
            ulFlags = BIF_RETURNONLYFSDIRS | BIF_NEWDIALOGSTYLE | BIF_EDITBOX,
            pszDisplayName = Marshal.AllocHGlobal(260 * 2)
        };
        try
        {
            var pidl = SHBrowseForFolder(ref bi);
            if (pidl == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(260);
                return SHGetPathFromIDList(pidl, sb) ? sb.ToString() : null;
            }
            finally
            {
                CoTaskMemFree(pidl);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(bi.pszDisplayName);
        }
    }
}
