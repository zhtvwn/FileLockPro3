using System.IO;
using System.Windows;
using System.Windows.Controls;
using FileLockPro.Core.Models;
using FileLockPro.Core.Services;

namespace FileLockPro.UI.Views.Pages;

public partial class HidePage : Page
{
    private readonly DatabaseService _db;
    private readonly HideService _svc = new();

    public HidePage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        RefreshGrid();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var path = FolderPicker.Show("选择要隐藏的文件夹");
        if (!string.IsNullOrEmpty(path)) PathBox.Text = path;
    }

    private void Hide_Click(object sender, RoutedEventArgs e)
    {
        var path = PathBox.Text.Trim();
        if (string.IsNullOrEmpty(path) || (!Directory.Exists(path) && !File.Exists(path)))
        {
            MessageBox.Show("请选择有效的文件或文件夹路径。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var err = _svc.Hide(path);
        if (err == null)
        {
            PathBox.Clear();
            RefreshGrid();
        }
        else
        {
            MessageBox.Show(err, "隐藏失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Unhide_Click(object sender, RoutedEventArgs e)
    {
        var path = (sender as Button)?.Tag?.ToString();
        if (string.IsNullOrEmpty(path)) return;

        if (_svc.Unhide(path))
            RefreshGrid();
        else
            MessageBox.Show("取消隐藏失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void RefreshGrid()
    {
        HideGrid.ItemsSource = _db.GetProtectedItems()
            .Where(i => i.ProtectionType == ProtectionType.Hide && i.Status == ProtectionStatus.Protected)
            .ToList();
    }
}
