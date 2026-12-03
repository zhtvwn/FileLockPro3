using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Windows;
using Microsoft.Win32;

namespace FileLockPro.Setup;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (s, e) => CheckRuntime();
    }

    /// <summary>
    /// 安装前自动检测 .NET Framework 运行时版本。
    /// 4.8 的 Release 号为 528040（Win10 1903+）/ 528049（其他系统）。
    /// </summary>
    private void CheckRuntime()
    {
        int release = GetDotNetRelease();

        if (release >= 528040)
            return; // 已安装 .NET Framework 4.8 或更高，直接进入安装

        if (release >= 461808)
        {
            // 有 4.7.1/4.7.2，程序大概率能跑，但提示建议升级到 4.8
            var r = MessageBox.Show(
                "检测到本机 .NET Framework 版本较低（4.7.x）。\n\n" +
                "FileLock Pro 推荐 .NET Framework 4.8，当前版本可能存在兼容风险。\n\n" +
                "是否立即打开官方下载页面安装 .NET Framework 4.8？\n" +
                "（也可以选择\"否\"继续安装，遇到问题再来升级）",
                "运行时检测", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r == MessageBoxResult.Yes) OpenDotNetDownload();
            return;
        }

        // 没有可用的 4.x 运行时：提示并引导下载
        var choice = MessageBox.Show(
            "未检测到可用的 .NET Framework 运行时。\n\n" +
            "FileLock Pro 需要 .NET Framework 4.8 运行时才能运行（Win7 需 SP1）。\n" +
            "运行时为微软官方免费组件，约 70MB，安装后需重启一次电脑。\n\n" +
            "是否立即打开官方下载页面？\n" +
            "（下载安装完成后，请重新运行本安装程序）",
            "需要安装 .NET Framework 4.8", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (choice == MessageBoxResult.Yes)
            OpenDotNetDownload();
        Application.Current.Shutdown();
    }

    /// <summary>读取 .NET Framework 4.x 的 Release 注册表值（兼容 64 位系统注册表重定向）</summary>
    private static int GetDotNetRelease()
    {
        // 依次尝试 64 位视图和 32 位视图（x86 进程默认读到 32 位视图）
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
                var v = key?.GetValue("Release");
                if (v is int i) return i;
                if (v != null && int.TryParse(v.ToString(), out var r)) return r;
            }
            catch { }
        }
        return 0;
    }

    private static void OpenDotNetDownload()
    {
        try
        {
            // .NET Framework 4.8 Runtime 官方下载页
            Process.Start(new ProcessStartInfo("https://dotnet.microsoft.com/download/dotnet-framework/net48")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法打开浏览器，请手动访问：\nhttps://dotnet.microsoft.com/download/dotnet-framework/net48\n\n{ex.Message}",
                "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var path = FileLockPro.Core.Services.FolderPicker.Show("选择安装目录");
        if (!string.IsNullOrEmpty(path)) PathBox.Text = path;
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        InstallBtn.IsEnabled = false;
        try
        {
            if (!IsAdmin())
            {
                MessageBox.Show("需要管理员权限运行安装程序。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Capture UI values on UI thread BEFORE background work
            string installDir = PathBox.Text.Trim();
            string exePath = Path.Combine(installDir, "FileLockPro.UI.exe");
            string iconPath = Path.Combine(installDir, "lock.ico");
            string pkgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FileLockPro-Package.zip");
            string srcIcoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lock.ico");
            bool registerMenu = MenuChk.IsChecked == true;
            bool createDesktop = DesktopChk.IsChecked == true;

            if (!File.Exists(pkgPath))
            {
                MessageBox.Show($"找不到安装包文件：{pkgPath}\n请确保 FileLockPro-Package.zip 和 lock.ico 与安装程序在同一目录。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Step 1: Create directory
            UpdateStatus("创建安装目录...", 10);
            if (!Directory.Exists(installDir))
                Directory.CreateDirectory(installDir);

            // Step 1.5: 清理旧版本（.NET 10 部署）残留文件
            UpdateStatus("清理旧版本文件...", 20);
            await Task.Run(() => CleanOldFiles(installDir));

            // Step 2: Extract zip (background)
            UpdateStatus("解压文件...", 30);
            await Task.Run(() => ExtractZipOverwrite(pkgPath, installDir));

            // Step 3: Copy icon
            UpdateStatus("复制图标...", 50);
            if (File.Exists(srcIcoPath))
                File.Copy(srcIcoPath, iconPath, true);

            // Step 4: Register right-click menu (background, no UI access)
            if (registerMenu)
            {
                UpdateStatus("注册右键菜单...", 70);
                await Task.Run(() => RegisterMenu(exePath, iconPath));
            }

            // Step 5: Create shortcuts (background, no UI access)
            if (createDesktop)
            {
                UpdateStatus("创建快捷方式...", 90);
                await Task.Run(() => CreateShortcuts(exePath, iconPath, installDir));
            }

            // Done
            UpdateStatus("安装完成！", 100);
            // 安装完成后：安装按钮禁用，退出按钮变为"完成"
            InstallBtn.Content = "已完成";
            InstallBtn.IsEnabled = false;
            ExitBtn.Content = "完成";
            ExitBtn.Background = System.Windows.Media.Brushes.CornflowerBlue;
            ExitBtn.Foreground = System.Windows.Media.Brushes.White;
            ExitBtn.Focus();
            MessageBox.Show($"安装完成！\n\n安装目录：{installDir}\n右键菜单：已注册\n桌面快捷方式：已创建", "FileLock Pro 安装程序", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"安装失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            InstallBtn.IsEnabled = true;
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void UpdateStatus(string text, int value)
    {
        StatusText.Text = text;
        Progress.Value = value;
    }

    private static bool IsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private static void RegisterMenu(string exe, string ico)
    {
        ico = File.Exists(ico) ? ico : exe;

        // Folder: Lock
        using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Classes\Directory\shell\FileLockProLock"))
        {
            key.SetValue(null, "FileLock Pro 锁定");
            key.SetValue("Icon", ico);
            using var cmd = key.CreateSubKey("command");
            cmd.SetValue(null, $"\"{exe}\" --lock \"%1\"");
        }

        // Folder: Unlock
        using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Classes\Directory\shell\FileLockProUnlock"))
        {
            key.SetValue(null, "FileLock Pro 解锁");
            key.SetValue("Icon", ico);
            using var cmd = key.CreateSubKey("command");
            cmd.SetValue(null, $"\"{exe}\" --unlock \"%1\"");
        }

        // File: Lock
        using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Classes\*\shell\FileLockProLock"))
        {
            key.SetValue(null, "FileLock Pro 锁定");
            key.SetValue("Icon", ico);
            using var cmd = key.CreateSubKey("command");
            cmd.SetValue(null, $"\"{exe}\" --lock \"%1\"");
        }

        // File: Unlock
        using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Classes\*\shell\FileLockProUnlock"))
        {
            key.SetValue(null, "FileLock Pro 解锁");
            key.SetValue("Icon", ico);
            using var cmd = key.CreateSubKey("command");
            cmd.SetValue(null, $"\"{exe}\" --unlock \"%1\"");
        }
    }

    private static void CreateShortcuts(string exe, string ico, string installDir)
    {
        ico = File.Exists(ico) ? ico : exe;

        // Desktop
        try
        {
            var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var lnkPath = Path.Combine(desktopDir, "FileLock Pro.lnk");
            CreateShortcut(lnkPath, exe, installDir, ico);
        }
        catch { }

        // Start Menu
        try
        {
            var startDir = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
            var programs = Path.Combine(startDir, "Programs");
            CreateShortcut(Path.Combine(programs, "FileLock Pro.lnk"), exe, installDir, ico);

            // Uninstaller shortcut
            var uninst = Path.Combine(installDir, "FileLockPro-Uninstaller.exe");
            if (File.Exists(uninst))
                CreateShortcut(Path.Combine(programs, "Uninstall FileLock Pro.lnk"), uninst, installDir, ico);
        }
        catch { }
    }

    /// <summary>清理旧版本（.NET 10 部署）残留的文件，避免与新版本混杂</summary>
    private static void CleanOldFiles(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir, "*.deps.json")) TryDeleteFile(f);
            foreach (var f in Directory.GetFiles(dir, "*.runtimeconfig.json")) TryDeleteFile(f);
            foreach (var f in Directory.GetFiles(dir, "*.pdb")) TryDeleteFile(f);
            TryDeleteFile(Path.Combine(dir, "SQLitePCLRaw.provider.e_sqlite3.dll"));
            try
            {
                var rt = Path.Combine(dir, "runtimes");
                if (Directory.Exists(rt)) Directory.Delete(rt, true);
            }
            catch { }
        }
        catch { }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    /// <summary>解压 zip 并覆盖同名文件（兼容 .NET Framework 4.8）</summary>
    private static void ExtractZipOverwrite(string zipPath, string destDir)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            var full = Path.Combine(destDir, entry.FullName);
            // 防止路径穿越
            var destFull = Path.GetFullPath(full);
            var rootFull = Path.GetFullPath(destDir) + Path.DirectorySeparatorChar;
            if (!destFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) && destFull != Path.GetFullPath(destDir))
                continue;

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destFull);
                continue;
            }
            var dir = Path.GetDirectoryName(destFull);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(destFull)) File.Delete(destFull);
            entry.ExtractToFile(destFull);
        }
    }

    private static void CreateShortcut(string lnkPath, string target, string workDir, string icon)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return;
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(lnkPath);
        shortcut.TargetPath = target;
        shortcut.WorkingDirectory = workDir;
        shortcut.IconLocation = icon;
        shortcut.Save();
    }
}
