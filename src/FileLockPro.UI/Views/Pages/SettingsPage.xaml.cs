using System.Windows;
using System.Windows.Controls;
using FileLockPro.Core.Services;

namespace FileLockPro.UI.Views.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        RefreshMenuStatus();
    }

    private void ChangePwd_Click(object sender, RoutedEventArgs e)
    {
        var oldPwd = OldPwd.Password;
        var newPwd = NewPwd.Password;
        var confirmPwd = ConfirmPwd.Password;

        if (string.IsNullOrEmpty(oldPwd))
        {
            MessageBox.Show("请输入当前密码。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!App.VerifyPassword(oldPwd))
        {
            MessageBox.Show("当前密码错误。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (string.IsNullOrEmpty(newPwd))
        {
            MessageBox.Show("请输入新密码。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (newPwd != confirmPwd)
        {
            MessageBox.Show("两次输入的新密码不一致。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        App.SavePassword(newPwd);
        OldPwd.Clear();
        NewPwd.Clear();
        ConfirmPwd.Clear();
        MessageBox.Show("密码已更改。", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void RegisterMenu_Click(object sender, RoutedEventArgs e)
    {
        if (ShellMenuService.RegisterMenu())
        {
            MessageBox.Show("右键菜单已注册！\n现在可以在文件夹上点右键选择「FileLock Pro - 锁定」。", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show("注册失败，请以管理员身份运行本程序。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshMenuStatus();
    }

    private void UnregisterMenu_Click(object sender, RoutedEventArgs e)
    {
        if (ShellMenuService.UnregisterMenu())
        {
            MessageBox.Show("右键菜单已取消注册。", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show("取消注册失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshMenuStatus();
    }

    private void RefreshMenuStatus()
    {
        if (ShellMenuService.IsRegistered())
        {
            RegisterMenuBtn.Content = "已注册 ✓";
            RegisterMenuBtn.IsEnabled = false;
            UnregisterMenuBtn.IsEnabled = true;
        }
        else
        {
            RegisterMenuBtn.Content = "注册右键菜单";
            RegisterMenuBtn.IsEnabled = true;
            UnregisterMenuBtn.IsEnabled = false;
        }
    }
}
