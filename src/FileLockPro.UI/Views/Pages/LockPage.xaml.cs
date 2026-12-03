using System.IO;
using System.Windows;
using System.Windows.Controls;
using FileLockPro.Core.Models;
using FileLockPro.Core.Services;

namespace FileLockPro.UI.Views.Pages;

public partial class LockPage : Page
{
    private readonly DatabaseService _db;
    private readonly LockService _svc = new();

    public LockPage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        RefreshGrid();

        // 右键菜单等在另一个进程中修改数据库，页面激活时自动刷新
        IsVisibleChanged += (s, e) => { if (IsVisible) RefreshGrid(); };

        // 主窗口重新获得焦点时刷新（覆盖右键解锁后切回程序的场景）
        Loaded += (s, e) =>
        {
            var window = Window.GetWindow(this);
            if (window != null)
                window.Activated += (_, _) => RefreshGrid();
        };
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var path = FolderPicker.Show("选择要锁定的文件夹");
        if (!string.IsNullOrEmpty(path)) PathBox.Text = path;
    }

    private void Lock_Click(object sender, RoutedEventArgs e)
    {
        var path = PathBox.Text.Trim();
        var pwd = PasswordBox.Password;

        if (string.IsNullOrEmpty(path) || (!Directory.Exists(path) && !File.Exists(path)))
        {
            MessageBox.Show("请选择有效的文件或文件夹路径。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrEmpty(pwd))
        {
            MessageBox.Show("请输入锁定密码。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var err = _svc.Lock(path, pwd);
        if (err == null)
        {
            PathBox.Clear();
            PasswordBox.Clear();
            RefreshGrid();
        }
        else
        {
            var msg = err.Contains("icacls") || err.Contains("拒绝")
                ? $"{err}\n\n提示：请右键程序图标，选择以管理员身份运行。"
                : err;
            MessageBox.Show(msg, "锁定失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Unlock_Click(object sender, RoutedEventArgs e)
    {
        var path = (sender as Button)?.Tag?.ToString();
        if (string.IsNullOrEmpty(path)) return;

        var dlg = new PasswordDialog(Path.GetFileName(path));
        dlg.ShowDialog();
        if (dlg.DialogResult != true) return;
        if (string.IsNullOrEmpty(dlg.Password)) return;

        if (_svc.Unlock(path, dlg.Password))
            RefreshGrid();
        else
            MessageBox.Show("密码错误或项目未锁定。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshGrid();

    private void RefreshGrid()
    {
        LockGrid.ItemsSource = _db.GetProtectedItems()
            .Where(i => i.ProtectionType == ProtectionType.Lock && i.Status == ProtectionStatus.Protected)
            .ToList();
    }
}

public class PasswordDialog : Window
{
    private readonly PasswordBox _pwd = new();
    public string Password => _pwd.Password;

    public PasswordDialog(string fileName)
    {
        Title = $"解锁：{fileName}";
        Width = 340; Height = 160;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;

        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(new TextBlock { Text = "请输入密码：", FontSize = 13, Margin = new Thickness(0,0,0,6) });
        _pwd.Height = 30; _pwd.FontSize = 13; _pwd.Padding = new Thickness(6,0,6,0);
        sp.Children.Add(_pwd);

        var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,12,0,0) };
        var ok = new Button { Content = "确定", Width = 72, Height = 28, FontSize = 12, IsDefault = true };
        ok.Click += (s, e) => DialogResult = true;
        var cancel = new Button { Content = "取消", Width = 72, Height = 28, FontSize = 12, IsCancel = true };
        p.Children.Add(ok); p.Children.Add(cancel);
        sp.Children.Add(p);
        Content = sp;
    }
}
