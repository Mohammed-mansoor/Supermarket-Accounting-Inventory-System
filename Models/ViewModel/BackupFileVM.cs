public class BackupFileVM
{
    public string FileName { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime LastWriteTime { get; set; }

    public string SizeFormatted =>
        Size < 1024 * 1024
            ? $"{Size / 1024.0:N1} KB"
            : $"{Size / (1024.0 * 1024.0):N2} MB";
}
