namespace FileLockPro.Core.Models;

public enum ProtectionType { Lock, Hide, Protect, Encrypt }
public enum ProtectionStatus { Unprotected, Protected }

public class ProtectedItem
{
    public int Id { get; set; }
    public string Path { get; set; } = "";
    public string Name { get; set; } = "";
    public ProtectionType ProtectionType { get; set; }
    public ProtectionStatus Status { get; set; }
    public DateTime ProtectedAt { get; set; }
    public string? PasswordHash { get; set; }
    public bool IsFolder { get; set; }
}

public class OperationLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Operation { get; set; } = "";
    public string TargetPath { get; set; } = "";
    public string Result { get; set; } = "";
    public string? Details { get; set; }
}
