using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    [Authorize(Roles = "Admin,SystemManager")]
    public class BackupController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly IServiceScopeFactory _scopeFactory;

        public BackupController(
            IConfiguration configuration,
            IWebHostEnvironment environment,
            IServiceScopeFactory scopeFactory)
        {
            _configuration = configuration;
            _environment = environment;
            _scopeFactory = scopeFactory;
        }

        // =========================================================
        // مجلد النسخ
        // =========================================================
        private string BackupFolder =>
            Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "Backups");

        // =========================================================
        // الصفحة
        // =========================================================
        [HttpGet]
        public IActionResult Index()
        {
            Directory.CreateDirectory(
                BackupFolder);

            var connectionString =
                GetConnectionString();

            var builder =
                new SqlConnectionStringBuilder(
                    connectionString);

            var files =
                Directory
                    .GetFiles(
                        BackupFolder,
                        "*.bak")
                    .Select(
                        path =>
                        {
                            var file =
                                new FileInfo(path);

                            return new BackupFileVM
                            {
                                FileName =
                                    file.Name,

                                Size =
                                    file.Length,

                                LastWriteTime =
                                    file.LastWriteTime
                            };
                        })
                    .OrderByDescending(
                        x => x.LastWriteTime)
                    .ToList();

            var model =
                new BackupIndexVM
                {
                    DatabaseName =
                        builder.InitialCatalog,

                    Backups =
                        files
                };

            return View(model);
        }

        // =========================================================
        // إنشاء Backup
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Backup()
        {
            try
            {
                var backupPath =
                    await CreateBackupFileAsync(
                        "ManualBackup");

                var fileName =
                    Path.GetFileName(
                        backupPath);

                await LogAuditAsync(
                    "نسخة احتياطية",
                    $"تم إنشاء نسخة احتياطية بنجاح: {fileName}",
                    "Database",
                    null,
                    fileName);

                return PhysicalFile(
                    backupPath,
                    "application/octet-stream",
                    fileName);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    $"فشل إنشاء النسخة الاحتياطية: {ex.Message}";

                return RedirectToAction(
                    nameof(Index));
            }
        }

        // =========================================================
        // تنزيل Backup
        // =========================================================
        [HttpGet]
        public IActionResult Download(
            string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return BadRequest();

            fileName =
                Path.GetFileName(
                    fileName);

            if (!fileName.EndsWith(
                    ".bak",
                    StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "الملف غير صالح.");
            }

            var path =
                Path.Combine(
                    BackupFolder,
                    fileName);

            if (!System.IO.File.Exists(path))
                return NotFound();

            return PhysicalFile(
                path,
                "application/octet-stream",
                fileName);
        }

        // =========================================================
        // Restore
        // =========================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(2L * 1024L * 1024L * 1024L)]
        public async Task<IActionResult> Restore(
            IFormFile backupFile)
        {
            if (backupFile == null ||
                backupFile.Length == 0)
            {
                TempData["ErrorMessage"] =
                    "الرجاء اختيار ملف Backup صالح.";

                return RedirectToAction(
                    nameof(Index));
            }

            var extension =
                Path.GetExtension(
                    backupFile.FileName);

            if (!string.Equals(
                    extension,
                    ".bak",
                    StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "يجب اختيار ملف بامتداد .bak فقط.";

                return RedirectToAction(
                    nameof(Index));
            }

            Directory.CreateDirectory(
                BackupFolder);

            var tempFileName =
                $"UploadedRestore_{Guid.NewGuid():N}.bak";

            var tempPath =
                Path.Combine(
                    BackupFolder,
                    tempFileName);

            try
            {
                // =================================================
                // حفظ الملف
                // =================================================
                await using (
                    var stream =
                        new FileStream(
                            tempPath,
                            FileMode.CreateNew,
                            FileAccess.Write,
                            FileShare.None,
                            1024 * 64,
                            useAsync: true))
                {
                    await backupFile.CopyToAsync(
                        stream);
                }

                // =================================================
                // فحص النسخة
                // =================================================
                await VerifyBackupAsync(
                    tempPath);

                // =================================================
                // نسخة أمان قبل Restore
                // =================================================
                var safetyBackup =
                    await CreateBackupFileAsync(
                        "PreRestore");

                // =================================================
                // Restore
                // =================================================
                await RestoreDatabaseAsync(
                    tempPath);

                SqlConnection.ClearAllPools();

                // =================================================
                // Audit بعد نجاح الاستعادة
                // =================================================
                await LogAuditAfterRestoreAsync(
                    safetyBackup,
                    backupFile.FileName);

                TempData["SuccessMessage"] =
                    "تمت استعادة قاعدة البيانات بنجاح، مع الاحتفاظ بنسخة أمان قبل الاستعادة.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    $"فشلت استعادة قاعدة البيانات: {ex.Message}";

                return RedirectToAction(
                    nameof(Index));
            }
            finally
            {
                try
                {
                    if (System.IO.File.Exists(
                            tempPath))
                    {
                        System.IO.File.Delete(
                            tempPath);
                    }
                }
                catch
                {
                }
            }
        }

        // =========================================================
        // Connection String
        // =========================================================
        private string GetConnectionString()
        {
            var connectionString =
                _configuration.GetConnectionString(
                    "DefaultConnection");

            if (string.IsNullOrWhiteSpace(
                    connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection غير موجود.");
            }

            return connectionString;
        }

        // =========================================================
        // إنشاء Backup
        // =========================================================
        private async Task<string>
            CreateBackupFileAsync(
                string prefix)
        {
            Directory.CreateDirectory(
                BackupFolder);

            var connectionString =
                GetConnectionString();

            var builder =
                new SqlConnectionStringBuilder(
                    connectionString);

            var databaseName =
                builder.InitialCatalog;

            if (string.IsNullOrWhiteSpace(
                    databaseName))
            {
                throw new InvalidOperationException(
                    "اسم قاعدة البيانات غير موجود.");
            }

            var fileName =
                $"{databaseName}_{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.bak";

            var filePath =
                Path.Combine(
                    BackupFolder,
                    fileName);

            var masterConnection =
                CreateMasterConnectionString(
                    connectionString);

            await using var connection =
                new SqlConnection(
                    masterConnection);

            await connection.OpenAsync();

            var sql =
                $@"
                BACKUP DATABASE {QuoteIdentifier(databaseName)}
                TO DISK = @backupPath
                WITH INIT,
                     COPY_ONLY,
                     CHECKSUM,
                     STATS = 5;
                ";

            await using var command =
                new SqlCommand(
                    sql,
                    connection);

            command.Parameters.Add(
                new SqlParameter(
                    "@backupPath",
                    System.Data.SqlDbType.NVarChar,
                    4000)
                {
                    Value =
                        filePath
                });

            await command.ExecuteNonQueryAsync();

            return filePath;
        }

        // =========================================================
        // التحقق من Backup
        // =========================================================
        private async Task VerifyBackupAsync(
            string backupPath)
        {
            var connectionString =
                CreateMasterConnectionString(
                    GetConnectionString());

            await using var connection =
                new SqlConnection(
                    connectionString);

            await connection.OpenAsync();

            const string sql =
                @"
                RESTORE VERIFYONLY
                FROM DISK = @backupPath;
                ";

            await using var command =
                new SqlCommand(
                    sql,
                    connection);

            command.Parameters.Add(
                new SqlParameter(
                    "@backupPath",
                    System.Data.SqlDbType.NVarChar,
                    4000)
                {
                    Value =
                        backupPath
                });

            await command.ExecuteNonQueryAsync();
        }

        // =========================================================
        // Restore
        // =========================================================
        private async Task RestoreDatabaseAsync(
            string backupPath)
        {
            var connectionString =
                GetConnectionString();

            var builder =
                new SqlConnectionStringBuilder(
                    connectionString);

            var databaseName =
                builder.InitialCatalog;

            var masterConnection =
                CreateMasterConnectionString(
                    connectionString);

            await using var connection =
                new SqlConnection(
                    masterConnection);

            await connection.OpenAsync();

            var backupFiles =
                await GetBackupFilesAsync(
                    connection,
                    backupPath);

            var currentFiles =
                await GetCurrentDatabaseFilesAsync(
                    connection,
                    databaseName);

            var backupDataFiles =
                backupFiles
                    .Where(x => x.Type == "D")
                    .ToList();

            var backupLogFiles =
                backupFiles
                    .Where(x => x.Type == "L")
                    .ToList();

            var currentDataFiles =
                currentFiles
                    .Where(x => x.Type == 0)
                    .ToList();

            var currentLogFiles =
                currentFiles
                    .Where(x => x.Type == 1)
                    .ToList();

            if (backupDataFiles.Count !=
                currentDataFiles.Count)
            {
                throw new InvalidOperationException(
                    "عدد ملفات البيانات في النسخة لا يطابق قاعدة البيانات الحالية.");
            }

            if (backupLogFiles.Count !=
                currentLogFiles.Count)
            {
                throw new InvalidOperationException(
                    "عدد ملفات Log في النسخة لا يطابق قاعدة البيانات الحالية.");
            }

            var moveClauses =
                new List<string>();

            for (
                int i = 0;
                i < backupDataFiles.Count;
                i++)
            {
                moveClauses.Add(
                    $"MOVE N'{EscapeSqlString(backupDataFiles[i].LogicalName)}' " +
                    $"TO N'{EscapeSqlString(currentDataFiles[i].PhysicalName)}'");
            }

            for (
                int i = 0;
                i < backupLogFiles.Count;
                i++)
            {
                moveClauses.Add(
                    $"MOVE N'{EscapeSqlString(backupLogFiles[i].LogicalName)}' " +
                    $"TO N'{EscapeSqlString(currentLogFiles[i].PhysicalName)}'");
            }

            var moveSql =
                string.Join(
                    ",",
                    moveClauses);

            var databaseIdentifier =
                QuoteIdentifier(
                    databaseName);

            await ExecuteNonQueryAsync(
                connection,
                $@"
                ALTER DATABASE {databaseIdentifier}
                SET SINGLE_USER
                WITH ROLLBACK IMMEDIATE;
                ");

            try
            {
                var restoreSql =
                    $@"
                    RESTORE DATABASE {databaseIdentifier}
                    FROM DISK = @backupPath
                    WITH REPLACE,
                         RECOVERY,
                         STATS = 5,
                         {moveSql};
                    ";

                await using var restoreCommand =
                    new SqlCommand(
                        restoreSql,
                        connection);

                restoreCommand.Parameters.Add(
                    new SqlParameter(
                        "@backupPath",
                        System.Data.SqlDbType.NVarChar,
                        4000)
                    {
                        Value =
                            backupPath
                    });

                await restoreCommand.ExecuteNonQueryAsync();
            }
            finally
            {
                try
                {
                    await ExecuteNonQueryAsync(
                        connection,
                        $@"
                        ALTER DATABASE {databaseIdentifier}
                        SET MULTI_USER;
                        ");
                }
                catch
                {
                }
            }
        }

        // =========================================================
        // FILELISTONLY
        // =========================================================
        private async Task<List<BackupFileInfo>>
            GetBackupFilesAsync(
                SqlConnection connection,
                string backupPath)
        {
            var result =
                new List<BackupFileInfo>();

            const string sql =
                @"
                RESTORE FILELISTONLY
                FROM DISK = @backupPath;
                ";

            await using var command =
                new SqlCommand(
                    sql,
                    connection);

            command.Parameters.Add(
                new SqlParameter(
                    "@backupPath",
                    System.Data.SqlDbType.NVarChar,
                    4000)
                {
                    Value =
                        backupPath
                });

            await using var reader =
                await command.ExecuteReaderAsync();

            var logicalName =
                reader.GetOrdinal(
                    "LogicalName");

            var type =
                reader.GetOrdinal(
                    "Type");

            while (await reader.ReadAsync())
            {
                result.Add(
                    new BackupFileInfo
                    {
                        LogicalName =
                            reader.GetString(
                                logicalName),

                        Type =
                            reader
                                .GetString(type)
                                .Trim()
                    });
            }

            return result;
        }

        // =========================================================
        // ملفات قاعدة البيانات الحالية
        // =========================================================
        private async Task<List<CurrentDbFileInfo>>
            GetCurrentDatabaseFilesAsync(
                SqlConnection connection,
                string databaseName)
        {
            var result =
                new List<CurrentDbFileInfo>();

            const string sql =
                @"
                SELECT
                    type,
                    physical_name
                FROM sys.master_files
                WHERE database_id = DB_ID(@databaseName)
                ORDER BY type, file_id;
                ";

            await using var command =
                new SqlCommand(
                    sql,
                    connection);

            command.Parameters.Add(
                new SqlParameter(
                    "@databaseName",
                    System.Data.SqlDbType.NVarChar,
                    128)
                {
                    Value =
                        databaseName
                });

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(
                    new CurrentDbFileInfo
                    {
                        Type =
                            reader.GetByte(0),

                        PhysicalName =
                            reader.GetString(1)
                    });
            }

            return result;
        }

        // =========================================================
        // Helpers
        // =========================================================
        private static string
            CreateMasterConnectionString(
                string connectionString)
        {
            var builder =
                new SqlConnectionStringBuilder(
                    connectionString);

            builder.InitialCatalog =
                "master";

            return builder.ConnectionString;
        }

        private static async Task
            ExecuteNonQueryAsync(
                SqlConnection connection,
                string sql)
        {
            await using var command =
                new SqlCommand(
                    sql,
                    connection);

            await command.ExecuteNonQueryAsync();
        }

        private static string
            QuoteIdentifier(
                string value)
        {
            return
                "[" +
                value.Replace(
                    "]",
                    "]]") +
                "]";
        }

        private static string
            EscapeSqlString(
                string value)
        {
            return value.Replace(
                "'",
                "''");
        }

        // =========================================================
        // Audit
        // =========================================================
        private async Task
            LogAuditAsync(
                string actionType,
                string description,
                string entityName,
                string? entityId,
                string? extraData)
        {
            using var scope =
                _scopeFactory.CreateScope();

            var audit =
                scope.ServiceProvider
                    .GetRequiredService<IAuditService>();

            await audit.LogAsync(
                actionType,
                description,
                entityName,
                entityId,
                extraData);
        }

        private async Task
            LogAuditAfterRestoreAsync(
                string safetyBackup,
                string uploadedFileName)
        {
            using var scope =
                _scopeFactory.CreateScope();

            var audit =
                scope.ServiceProvider
                    .GetRequiredService<IAuditService>();

            await audit.LogAsync(
                "استعادة نسخة",
                $"تمت استعادة قاعدة البيانات من النسخة {uploadedFileName}. " +
                $"نسخة الأمان قبل الاستعادة: {Path.GetFileName(safetyBackup)}",
                "Database",
                null,
                uploadedFileName);
        }

        // =========================================================
        // DTOs
        // =========================================================
        private sealed class BackupFileInfo
        {
            public string LogicalName { get; set; }
                = string.Empty;

            public string Type { get; set; }
                = string.Empty;
        }

        private sealed class CurrentDbFileInfo
        {
            public byte Type { get; set; }

            public string PhysicalName { get; set; }
                = string.Empty;
        }
    }
}

