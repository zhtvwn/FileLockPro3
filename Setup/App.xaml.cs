using System.Diagnostics;
using System.Security.Principal;
using System.Windows;

namespace FileLockPro.Setup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Auto-elevate if not admin
        if (!IsAdministrator())
        {
            var exe = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            if (string.IsNullOrEmpty(exe)) { Shutdown(); return; }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Shutdown();
                return;
            }
            catch
            {
                MessageBox.Show("需要管理员权限才能安装。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                Shutdown();
                return;
            }
        }

        // Is admin - show main window
        var main = new MainWindow();
        main.Show();
    }

    private static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }
}
