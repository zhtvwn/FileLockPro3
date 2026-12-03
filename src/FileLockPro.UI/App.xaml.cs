using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using FileLockPro.Core.Services;

namespace FileLockPro.UI;

public partial class App : Application
{
    private static readonly string PwdFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FileLockPro3", "password.hash");

    private void App_Startup(object sender, StartupEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PwdFile)!);

            // 命令行模式：右键菜单触发
            if (e.Args.Length > 0)
            {
                HandleCommandLine(e.Args);
                Shutdown();
                return;
            }

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            if (!File.Exists(PwdFile))
            {
                var setup = new SetupWindow();
                setup.ShowDialog();
                if (setup.DialogResult != true) { Shutdown(); return; }
            }
            else
            {
                var login = new LoginWindow();
                login.ShowDialog();
                if (login.DialogResult != true) { Shutdown(); return; }
            }

            var main = new Views.MainWindow();
            MainWindow = main;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "Fatal Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    /// <summary>处理命令行参数（右键菜单触发）</summary>
    private static void HandleCommandLine(string[] args)
    {
        if (args.Length < 2) return;

        var command = args[0].ToLower();
        var targetPath = args[1].Trim('"').Trim();

        if (targetPath.EndsWith("\\") && targetPath.Length > 3)
            targetPath = targetPath.TrimEnd('\\');

        if (!Directory.Exists(targetPath) && !File.Exists(targetPath))
        {
            MessageBox.Show($"路径不存在：{targetPath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (command == "--lock")
        {
            // 已锁定的项目直接提示，不再要求重复输入密码
            var svc = new LockService();
            if (svc.IsLocked(targetPath))
            {
                MessageBox.Show($"该文件夹已锁定：{Path.GetFileName(targetPath.TrimEnd('\\'))}\n\n如需解锁，请右键选择“解锁”。",
                    "FileLock Pro", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // 右键锁定：弹出密码输入框
            var dlg = new PasswordPromptDialog(targetPath, "锁定");
            dlg.ShowDialog();
        }
        else if (command == "--unlock")
        {
            // 未锁定的项目直接提示，不再要求输入密码
            var svc = new LockService();
            if (!svc.IsLocked(targetPath))
            {
                MessageBox.Show($"该文件夹未锁定：{Path.GetFileName(targetPath.TrimEnd('\\'))}\n\n无需解锁。",
                    "FileLock Pro", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // 右键解锁：弹出密码输入框
            var dlg = new PasswordPromptDialog(targetPath, "解锁");
            dlg.ShowDialog();
        }
    }

    public static void SavePassword(string password)
    {
        File.WriteAllText(PwdFile, HashPassword(password));
    }

    public static bool VerifyPassword(string password)
    {
        if (!File.Exists(PwdFile)) return true;
        return File.ReadAllText(PwdFile) == HashPassword(password);
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password)));
    }
}

/// <summary>右键菜单密码输入对话框（锁定/解锁通用）</summary>
public class PasswordPromptDialog : Window
{
    private readonly PasswordBox _pwd = new();
    private readonly string _path;
    private readonly string _mode; // "锁定" or "解锁"

    public PasswordPromptDialog(string path, string mode)
    {
        _path = path;
        _mode = mode;
        Title = $"FileLock Pro - {mode}";
        Height = 220; Width = 380;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;

        var sp = new StackPanel { Margin = new Thickness(24) };
        sp.Children.Add(new TextBlock
        {
            Text = $"请输入{_mode}密码：",
            FontSize = 14, FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        });

        _pwd.Height = 32; _pwd.FontSize = 13; _pwd.Padding = new Thickness(6, 0, 6, 0);
        sp.Children.Add(_pwd);

        var p = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0)
        };
        var ok = new Button { Content = _mode, Width = 80, Height = 32, FontSize = 13, IsDefault = true };
        ok.Click += (s, e) =>
        {
            var svc = new LockService();
            if (_mode == "锁定")
            {
                var err = svc.LockWithPassword(_path, _pwd.Password);
                if (err == null)
                {
                    MessageBox.Show($"已锁定：{Path.GetFileName(_path.TrimEnd('\\'))}", "FileLock Pro", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                {
                    MessageBox.Show($"锁定失败：{err}\n\n请以管理员身份运行。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else // 解锁
            {
                if (svc.UnlockWithItemPassword(_path, _pwd.Password))
                {
                    MessageBox.Show($"已解锁：{Path.GetFileName(_path.TrimEnd('\\'))}", "FileLock Pro", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                {
                    MessageBox.Show("密码错误或项目未锁定。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        };
        var cancel = new Button { Content = "取消", Width = 80, Height = 32, FontSize = 13, IsCancel = true };
        p.Children.Add(ok); p.Children.Add(cancel);
        sp.Children.Add(p);
        Content = sp;
    }
}
