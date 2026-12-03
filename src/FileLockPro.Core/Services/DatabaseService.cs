using System.IO;
using Microsoft.Data.Sqlite;
using FileLockPro.Core.Models;

namespace FileLockPro.Core.Services;

public class DatabaseService : IDisposable
{
    private readonly SqliteConnection _conn;

    public DatabaseService(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        _conn = new SqliteConnection($"Data Source={dbPath};");
        _conn.Open();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS ProtectedItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Path TEXT NOT NULL,
                Name TEXT NOT NULL,
                ProtectionType INTEGER NOT NULL,
                Status INTEGER NOT NULL DEFAULT 1,
                ProtectedAt TEXT NOT NULL,
                PasswordHash TEXT,
                IsFolder INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS OperationLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                Operation TEXT NOT NULL,
                TargetPath TEXT NOT NULL,
                Result TEXT NOT NULL,
                Details TEXT
            );";
        cmd.ExecuteNonQuery();
    }

    public List<ProtectedItem> GetProtectedItems()
    {
        var items = new List<ProtectedItem>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM ProtectedItems";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new ProtectedItem
            {
                Id = reader.GetInt32(0),
                Path = reader.GetString(1),
                Name = reader.GetString(2),
                ProtectionType = (ProtectionType)reader.GetInt32(3),
                Status = (ProtectionStatus)reader.GetInt32(4),
                ProtectedAt = DateTime.Parse(reader.GetString(5)),
                PasswordHash = reader.IsDBNull(6) ? null : reader.GetString(6),
                IsFolder = reader.GetInt32(7) == 1
            });
        }
        return items;
    }

    public void AddProtectedItem(ProtectedItem item)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"INSERT OR REPLACE INTO ProtectedItems (Path,Name,ProtectionType,Status,ProtectedAt,PasswordHash,IsFolder)
                           VALUES (@p,@n,@t,@s,@d,@h,@f)";
        cmd.Parameters.AddWithValue("@p", item.Path);
        cmd.Parameters.AddWithValue("@n", item.Name);
        cmd.Parameters.AddWithValue("@t", (int)item.ProtectionType);
        cmd.Parameters.AddWithValue("@s", (int)item.Status);
        cmd.Parameters.AddWithValue("@d", item.ProtectedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@h", (object?)item.PasswordHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@f", item.IsFolder ? 1 : 0);
        cmd.ExecuteNonQuery();
    }

    public void UpdateStatus(int id, ProtectionStatus status)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "UPDATE ProtectedItems SET Status=@s WHERE Id=@i";
        cmd.Parameters.AddWithValue("@s", (int)status);
        cmd.Parameters.AddWithValue("@i", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>按路径更新所有记录状态（兼容历史重复数据）</summary>
    public void UpdateStatusByPath(string path, ProtectionType type, ProtectionStatus status)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "UPDATE ProtectedItems SET Status=@s WHERE Path=@p AND ProtectionType=@t";
        cmd.Parameters.AddWithValue("@s", (int)status);
        cmd.Parameters.AddWithValue("@p", path);
        cmd.Parameters.AddWithValue("@t", (int)type);
        cmd.ExecuteNonQuery();
    }

    /// <summary>删除指定路径的所有记录（锁定前清理旧记录，避免重复）</summary>
    public void DeleteByPath(string path, ProtectionType type)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ProtectedItems WHERE Path=@p AND ProtectionType=@t";
        cmd.Parameters.AddWithValue("@p", path);
        cmd.Parameters.AddWithValue("@t", (int)type);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() { _conn.Close(); _conn.Dispose(); }
}
