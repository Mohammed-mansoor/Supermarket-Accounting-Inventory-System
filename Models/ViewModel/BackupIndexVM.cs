public class BackupIndexVM
{
    public string DatabaseName { get; set; } = string.Empty;

    public List<BackupFileVM> Backups { get; set; }
        = new();
}