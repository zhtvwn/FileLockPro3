using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using FileLockPro.Core.Models;
using FileLockPro.Core.Services;
using Microsoft.Win32;

namespace FileLockPro.Uninstaller;

public partial class MainWindow : Window
{
    private static readonly string InstallDir = @"C:\Program Files\FileLockPro";
    private static readonly string LocalData = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileLockPro3");
    private static readonly string PwdFile = Path.Combine(LocalData, "password.hash");
    private static readonly string DbFile = Path.Combine(LocalData, "filelockpro.db");

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        // 卸载前必须验证软件管理密码（与启动密码一致），防止他人随意卸载
        if (!File.Exists(PwdFile))
        {
            MessageBox.Show("未找到软件管理密码记录，无法验证身份。", "无法卸载", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (HashPassword(AdminPwd.Password) != File.ReadAllText(PwdFile).Trim())
        {
            MessageBox.Show("管理密码错误，卸载已取消。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Error);
            AdminPwd.Clear();
            AdminPwd.Focus();
            return;
        }

        UninstallBtn.IsEnabled = false;
        AdminPwd.IsEnabled = false;
        bool removeData = DataChk.IsChecked == true;
        var notes = new System.Collections.Generic.List<string>();

        try
        {
            // 1. 结束正在运行的程序（不含卸载器自身）
            UpdateStatus("正在关闭 FileLock Pro...", 10);
            await Task.Run(KillProcesses);

            // 2. 先解锁所有仍被锁定的项目，避免卸载后文件夹无法访问
            UpdateStatus("正在恢复被锁定项目的访问权限...", 25);
            int unlocked = await Task.Run(UnlockAllProtectedItems);
            if (unlocked > 0) notes.Add($"已恢复 {unlocked} 个项目的访问权限");

            // 3. 删除右键菜单（HKCU + HKCR）
            UpdateStatus("正在移除右键菜单...", 40);
            await Task.Run(RemoveMenu);

            // 4. 删除快捷方式
            UpdateStatus("正在删除快捷方式...", 55);
            await Task.Run(RemoveShortcuts);

            // 5. 删除用户数据（可选，含数据库与密码）
            if (removeData)
            {
                UpdateStatus("正在删除用户数据...", 70);
                await Task.Run(RemoveUserData);
            }

            // 6. 删除程序目录：卸载器自身 exe 位于其中，无法删除正在运行的文件，
            //    因此写一个临时 bat，在卸载器退出后延迟删除整个目录。
            UpdateStatus("正在清理程序文件...", 85);
            await Task.Run(() => ScheduleDirectoryRemoval(InstallDir));

            UpdateStatus("卸载完成", 100);
            string dataMsg = removeData ? "用户数据已删除。" : "用户数据已保留（未勾选删除）。";
            string noteMsg = notes.Count > 0 ? "\n\n" + string.Join("\n", notes) : "";
            MessageBox.Show(
                "FileLock Pro 已成功卸载。\n" + dataMsg +
                "\n\n程序文件将在卸载程序关闭后自动清除。如果目录仍残留，请重启后手动删除：" + InstallDir + noteMsg,
                "卸载完成", MessageBoxButton.OK, MessageBoxImage.Information);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"卸载失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            UninstallBtn.IsEnabled = true;
            AdminPwd.IsEnabled = true;
        }
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password)));
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void UpdateStatus(string text, int value)
    {
        StatusText.Text = text;
        Progress.Value = value;
    }

    private static void KillProcesses()
    {
        // 注意：不要杀 FileLockPro-Uninstaller（卸载器自身）
        foreach (var name in new[] { "FileLockPro.UI", "FileLockPro-Setup" })
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                try { p.Kill(); } catch { }
            }
        }
    }

    /// <summary>读取数据库，解除所有仍处于锁定状态的项目（含文件夹与文件）。</summary>
    private static int UnlockAllProtectedItems()
    {
        int count = 0;
        try
        {
            if (!File.Exists(DbFile)) return 0;
            using var db = new DatabaseService(DbFile);
            var lockedItems = db.GetProtectedItems()
                .Where(i => i.ProtectionType == ProtectionType.Lock && i.Status == ProtectionStatus.Protected)
                .ToList();

            foreach (var item in lockedItems)
            {
                try
                {
                    if (!File.Exists(item.Path) && !Directory.Exists(item.Path)) continue;
                    UnlockItemInternal(item.Path);
                    db.UpdateStatusByPath(item.Path, ProtectionType.Lock, ProtectionStatus.Unprotected);
                    count++;
                }
                catch { }
            }
        }
        catch { }
        return count;
    }

    private static void UnlockItemInternal(string path)
    {
        var userName = Environment.UserName;
        RunIcacls($"\"{path}\" /remove:d \"{userName}\"");
    }

    private static void RunIcacls(string args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "icacls.exe",
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi)!;
            p.StandardOutput.ReadToEnd();
            p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
        }
        catch { }
    }

    private static void RemoveMenu()
    {
        string[] paths =
        {
            @"SOFTWARE\Classes\Directory\shell\FileLockProLock",
            @"SOFTWARE\Classes\Directory\shell\FileLockProUnlock",
            @"SOFTWARE\Classes\*\shell\FileLockProLock",
            @"SOFTWARE\Classes\*\shell\FileLockProUnlock"
        };

        foreach (var path in paths)
        {
            TryDelete(Registry.CurrentUser, path);
            TryDelete(Registry.ClassesRoot, path.StartsWith("SOFTWARE\\Classes\\")
                ? path.Substring("SOFTWARE\\Classes\\".Length)
                : path);
        }
    }

    private static void TryDelete(RegistryKey root, string path)
    {
        try { root.DeleteSubKeyTree(path, false); } catch { }
    }

    private static void RemoveShortcuts()
    {
        string[] names = { "FileLock Pro.lnk", "Uninstall FileLock Pro.lnk" };
        try
        {
            var dirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
            };

            foreach (var dir in dirs)
            {
                foreach (var name in names)
                {
                    TryDeleteFile(Path.Combine(dir, name));
                    TryDeleteFile(Path.Combine(dir, "Programs", name));
                }
            }
        }
        catch { }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static void RemoveUserData()
    {
        try { if (Directory.Exists(LocalData)) Directory.Delete(LocalData, true); }
        catch { }
    }

    /// <summary>
    /// 卸载器自身 exe 位于安装目录内，Windows 不允许删除正在运行的可执行文件。
    /// 写一个临时 bat：等待卸载器进程退出后，再删除整个安装目录，然后自删除。
    /// </summary>
    private static void ScheduleDirectoryRemoval(string dir)
    {
        try
        {
            var bat = Path.Combine(Path.GetTempPath(), "flp_uninstall_cleanup.bat");
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine(":wait");
            sb.AppendLine("tasklist /FI \"IMAGENAME eq FileLockPro-Uninstaller.exe\" 2>nul | find /I \"FileLockPro-Uninstaller.exe\" >nul");
            sb.AppendLine("if not errorlevel 1 (ping -n 2 127.0.0.1 >nul & goto wait)");
            sb.AppendLine($"rmdir /s /q \"{dir}\" >nul 2>&1");
            sb.AppendLine("del \"%~f0\" >nul 2>&1");
            File.WriteAllText(bat, sb.ToString(), Encoding.ASCII);

            var psi = new ProcessStartInfo("cmd.exe", $"/c \"{bat}\"")
            {
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true
            };
            Process.Start(psi);
        }
        catch { }
    }
}
