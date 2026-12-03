using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using FileLockPro.Core.Models;

namespace FileLockPro.Core.Services;

public class LockService
{
    public string? Lock(string path, string password)
    {
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path))
                return "Path does not exist";

            var err = LockInternal(path);
            if (err != null) return err;

            var db = new DatabaseService(GetDbPath());
            db.DeleteByPath(path, ProtectionType.Lock);
            db.AddProtectedItem(new ProtectedItem
            {
                Path = path,
                Name = Path.GetFileName(path.TrimEnd('\\')),
                ProtectionType = ProtectionType.Lock,
                Status = ProtectionStatus.Protected,
                ProtectedAt = DateTime.Now,
                PasswordHash = HashPassword(password),
                IsFolder = Directory.Exists(path)
            });
            db.Dispose();
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>右键菜单锁定（输入项目密码）</summary>
    public string? LockWithPassword(string path, string password)
    {
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path))
                return "Path does not exist";

            var err = LockInternal(path);
            if (err != null) return err;

            var db = new DatabaseService(GetDbPath());
            db.DeleteByPath(path, ProtectionType.Lock);
            db.AddProtectedItem(new ProtectedItem
            {
                Path = path,
                Name = Path.GetFileName(path.TrimEnd('\\')),
                ProtectionType = ProtectionType.Lock,
                Status = ProtectionStatus.Protected,
                ProtectedAt = DateTime.Now,
                PasswordHash = HashPassword(password),
                IsFolder = Directory.Exists(path)
            });
            db.Dispose();
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>检查路径是否处于已锁定状态</summary>
    public bool IsLocked(string path)
    {
        try
        {
            var normalized = NormalizePath(path);
            using var db = new DatabaseService(GetDbPath());
            return db.GetProtectedItems().Any(i =>
                i.ProtectionType == ProtectionType.Lock &&
                i.Status == ProtectionStatus.Protected &&
                NormalizePath(i.Path) == normalized);
        }
        catch { return false; }
    }

    private static string NormalizePath(string path)
    {
        return path.Trim().TrimEnd('\\', '/').ToLowerInvariant();
    }

    private static string? LockInternal(string path)
    {
        var isFolder = Directory.Exists(path);
        var userName = Environment.UserName;
        var inheritFlags = isFolder ? "(OI)(CI)" : "";
        var args = $"\"{path}\" /deny \"{userName}:{inheritFlags}F\"";

        var (exitCode, _, error) = RunIcacls(args);
        if (exitCode != 0)
            return $"icacls failed (code {exitCode}): {error}";
        return null;
    }

    public bool Unlock(string path, string password)
    {
        try
        {
            var db = new DatabaseService(GetDbPath());
            var item = db.GetProtectedItems()
                .FirstOrDefault(i => i.Path == path && i.ProtectionType == ProtectionType.Lock);
            if (item == null || item.PasswordHash != HashPassword(password))
            {
                db.Dispose();
                return false;
            }

            UnlockInternal(path);
            db.UpdateStatusByPath(path, ProtectionType.Lock, ProtectionStatus.Unprotected);
            db.Dispose();
            return true;
        }
        catch { return false; }
    }

    /// <summary>右键菜单解锁（验证项目密码）</summary>
    public bool UnlockWithItemPassword(string path, string password)
    {
        return Unlock(path, password);
    }

    private static void UnlockInternal(string path)
    {
        var userName = Environment.UserName;
        RunIcacls($"\"{path}\" /remove:d \"{userName}\"");
    }

    private static string GetDbPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FileLockPro3", "filelockpro.db");

    private static (int, string, string) RunIcacls(string args)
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
            var out32 = p.StandardOutput.ReadToEnd();
            var err32 = p.StandardError.ReadToEnd();
            p.WaitForExit(10000);
            return (p.ExitCode, out32, err32);
        }
        catch (Exception ex) { return (-1, "", ex.Message); }
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password)));
    }
}
