using System.Runtime.InteropServices;
using FileLockPro.Core.Models;

namespace FileLockPro.Core.Services;

public class HideService
{
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetFileAttributes(string lpFileName, uint dwFileAttributes);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint GetFileAttributes(string lpFileName);

    private const uint FILE_ATTRIBUTE_HIDDEN = 0x00000002;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

    public string? Hide(string path)
    {
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path))
                return "Path does not exist";

            if (!SetFileAttributes(path, GetFileAttributes(path) | FILE_ATTRIBUTE_HIDDEN))
                return "Failed to set hidden attribute";

            var db = new DatabaseService(GetDbPath());
            db.AddProtectedItem(new ProtectedItem
            {
                Path = path,
                Name = Path.GetFileName(path.TrimEnd('\\')),
                ProtectionType = ProtectionType.Hide,
                Status = ProtectionStatus.Protected,
                ProtectedAt = DateTime.Now,
                IsFolder = Directory.Exists(path)
            });
            db.Dispose();
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    public bool Unhide(string path)
    {
        try
        {
            SetFileAttributes(path, FILE_ATTRIBUTE_NORMAL);
            var db = new DatabaseService(GetDbPath());
            var item = db.GetProtectedItems()
                .FirstOrDefault(i => i.Path == path && i.ProtectionType == ProtectionType.Hide);
            if (item != null)
                db.UpdateStatus(item.Id, ProtectionStatus.Unprotected);
            db.Dispose();
            return true;
        }
        catch { return false; }
    }

    private static string GetDbPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FileLockPro3", "filelockpro.db");
}
