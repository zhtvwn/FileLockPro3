using System.IO;
using System.Windows;
using System.Windows.Controls;
using FileLockPro.Core.Services;
using FileLockPro.UI.Views.Pages;

namespace FileLockPro.UI.Views;

public partial class MainWindow : Window
{
    private readonly DatabaseService _db = new(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FileLockPro3", "filelockpro.db"));

    public MainWindow()
    {
        InitializeComponent();
        NavLock.IsChecked = true;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (PageTitle == null || ContentFrame == null) return;
        PageTitle.Text = (sender as RadioButton)?.Content?.ToString() ?? "";

        if (NavLock.IsChecked == true)
            ContentFrame.Navigate(new LockPage(_db));
        else if (NavHide.IsChecked == true)
            ContentFrame.Navigate(new HidePage(_db));
        else if (NavSettings.IsChecked == true)
            ContentFrame.Navigate(new SettingsPage());
    }
}
