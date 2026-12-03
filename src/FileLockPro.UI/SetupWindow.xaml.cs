using System.Windows;

namespace FileLockPro.UI;

public partial class SetupWindow : Window
{
    public SetupWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(Pwd1.Password))
        {
            MessageBox.Show("密码不能为空。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (Pwd1.Password != Pwd2.Password)
        {
            MessageBox.Show("两次输入的密码不一致。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        App.SavePassword(Pwd1.Password);
        DialogResult = true;
    }
}
