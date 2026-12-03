using System.Windows;

namespace FileLockPro.UI;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (App.VerifyPassword(PwdBox.Password))
            DialogResult = true;
        else
            MessageBox.Show("密码错误。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
