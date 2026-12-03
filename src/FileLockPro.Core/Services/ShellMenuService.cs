using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace FileLockPro.Core.Services;

/// <summary>注册表右键菜单服务（写入 HKCU，无需管理员权限）</summary>
public class ShellMenuService
{
    private static string ExePath => Process.GetCurrentProcess().MainModule?.FileName ?? "";
    private static string IconPath => Path.Combine(Path.GetDirectoryName(ExePath)!, "lock.ico");

    private const string DirLock = @"SOFTWARE\Classes\Directory\shell\FileLockProLock";
    private const string DirUnlock = @"SOFTWARE\Classes\Directory\shell\FileLockProUnlock";
    private const string FileLock = @"SOFTWARE\Classes\*\shell\FileLockProLock";
    private const string FileUnlock = @"SOFTWARE\Classes\*\shell\FileLockProUnlock";

    /// <summary>注册右键菜单（锁定 + 解锁）</summary>
    public static bool RegisterMenu()
    {
        try
        {
            RegisterMenu(DirLock, "FileLock Pro 锁定", "--lock");
            RegisterMenu(DirUnlock, "FileLock Pro 解锁", "--unlock");
            RegisterMenu(FileLock, "FileLock Pro 锁定", "--lock");
            RegisterMenu(FileUnlock, "FileLock Pro 解锁", "--unlock");
            return true;
        }
        catch { return false; }
    }

    private static void RegisterMenu(string path, string display, string cmd)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        key.SetValue(null, display);
        key.SetValue("Icon", File.Exists(IconPath) ? IconPath : ExePath);
        using var cmdKey = key.CreateSubKey("command");
        cmdKey.SetValue(null, $"\"{ExePath}\" {cmd} \"%1\"");
    }

    /// <summary>取消注册右键菜单</summary>
    public static bool UnregisterMenu()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(DirLock, false);
            Registry.CurrentUser.DeleteSubKeyTree(DirUnlock, false);
            Registry.CurrentUser.DeleteSubKeyTree(FileLock, false);
            Registry.CurrentUser.DeleteSubKeyTree(FileUnlock, false);
            return true;
        }
        catch { return false; }
    }

    /// <summary>检查右键菜单是否已注册</summary>
    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(DirLock);
            return key != null;
        }
        catch { return false; }
    }
}
