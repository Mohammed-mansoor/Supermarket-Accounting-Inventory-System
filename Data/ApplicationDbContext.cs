using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Models;
//الخاصه بتسجيل النشاطات نضام التسجيل التلقائي 
using Microsoft.AspNetCore.Http;

using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using System.Security.Claims;
using System.Text.Json;

namespace Suppermaket.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
       //  الحقول التاليه داخل الكلاسع  عشان التسجيل التلقائى

        private readonly IHttpContextAccessor? _httpContextAccessor;

        private bool _auditInProgress;
        //public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        //    : base(options)
        //{
        //}
        public ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IHttpContextAccessor? httpContextAccessor = null)
    : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }
        public DbSet<AccountingPeriod> accountingPeriods { get; set; }
        public DbSet<ApplicationUser> applicationUsers { get; set; }
        public DbSet<Capital> capitals { get; set; }
        public DbSet<CashSession> cashSessions { get; set; }
        public DbSet<Category> categories { get; set; }
        public DbSet<ChartOfAccount> chartOfAccounts { get; set; }
        public DbSet<CloseEntry> closeEntries { get; set; }
        public DbSet<Customer> customers { get; set; }
        public DbSet<Inventory> inventories { get; set; }
        public DbSet<JournalDetail> journalDetails { get; set; }
        public DbSet<JournalEntry> journalEntries { get; set; }
        public DbSet<Payment> payments { get; set; }
        public DbSet<PaymentAllocation> paymentAllocations { get; set; }
        public DbSet<PostingRule> postingRules { get; set; }
        public DbSet<Product> products { get; set; }
        public DbSet<Purchase> purchases { get; set; }
        public DbSet<PurchaseDetail> purchaseDetails { get; set; }
        public DbSet<Return> returns { get; set; }
        public DbSet<Sale> sales{ get; set; }
        public DbSet<SaleDetail> saleDetails { get; set; }
        public DbSet<StockMovement> stockMovements { get; set; }
        public DbSet<Supplier> suppliers { get; set; }
        public DbSet<Unit> units { get; set; }
        public DbSet<UnitConversion> unitConversions { get; set; }
        public DbSet<CashSessionTransaction> CashSessionTransactions { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---------------- PostingRule ↔ ChartOfAccount ----------------
            modelBuilder.Entity<PostingRule>()
                .HasOne(pr => pr.DebitAccount)
                .WithMany(coa => coa.DebitPostingRules)
                .HasForeignKey(pr => pr.DebitAccountID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PostingRule>()
                .HasOne(pr => pr.CreditAccount)
                .WithMany(coa => coa.CreditPostingRules)
                .HasForeignKey(pr => pr.CreditAccountID)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------------- UnitConversion ↔ Unit ----------------
            modelBuilder.Entity<UnitConversion>()
                .HasOne(uc => uc.FromUnit)
                .WithMany(u => u.UnitConversionsFrom)
                .HasForeignKey(uc => uc.FromUnitID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UnitConversion>()
                .HasOne(uc => uc.ToUnit)
                .WithMany(u => u.UnitConversionsTo)
                .HasForeignKey(uc => uc.ToUnitID)
                .OnDelete(DeleteBehavior.Restrict);
            // ---------------- UnitConversion ↔ product ----------------

            modelBuilder.Entity<UnitConversion>()
              .HasOne(uc => uc.Product)
              .WithMany(p => p.UnitConversionsFrom)
              .HasForeignKey(uc => uc.ProductID)
              .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<CashSessionTransaction>()
    .HasOne(t => t.Session)
    .WithMany(s => s.CashSessionTransactions)
    .HasForeignKey(t => t.SessionID)
    .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CashSessionTransaction>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserID)
                .OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ChartOfAccount>().
                Property(x => x.AccountID).ValueGeneratedNever();

        }
        public DbSet<RegisterUserViewModel>? RegisterUserViewModel { get; set; }
        public DbSet<Expense> Expense { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }
        DbSet<InventoryAdjustment> inventoryAdjustments { get; set; }

        //هذا كله منشان تسجيل النشاطات 
        // ============================================================
        // التحقق هل يمكن تسجيل النشاط
        // ============================================================

        private bool ShouldAudit()
        {
            return !_auditInProgress &&
                   _httpContextAccessor?.HttpContext != null;
        }

        // ============================================================
        // SaveChanges
        // ============================================================

        public override int SaveChanges(
            bool acceptAllChangesOnSuccess)
        {
            if (!ShouldAudit())
                return base.SaveChanges(
                    acceptAllChangesOnSuccess);

            return SaveChangesWithAudit(
                acceptAllChangesOnSuccess);
        }

        // ============================================================
        // SaveChangesAsync
        // ============================================================

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return SaveChangesAsync(
                true,
                cancellationToken);
        }

        public override async Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            if (!ShouldAudit())
            {
                return await base.SaveChangesAsync(
                    acceptAllChangesOnSuccess,
                    cancellationToken);
            }

            return await SaveChangesAsyncWithAudit(
                acceptAllChangesOnSuccess,
                cancellationToken);
        }

        // ============================================================
        // SaveChanges الداخلي
        // ============================================================

        private int SaveChangesWithAudit(
            bool acceptAllChangesOnSuccess)
        {
            var candidates = PrepareAuditCandidates();

            if (candidates.Count == 0)
            {
                return base.SaveChanges(
                    acceptAllChangesOnSuccess);
            }

            IDbContextTransaction? ownTransaction = null;

            try
            {
                if (Database.CurrentTransaction == null)
                {
                    ownTransaction =
                        Database.BeginTransaction();
                }

                var result =
                    base.SaveChanges(
                        acceptAllChangesOnSuccess);

                _auditInProgress = true;

                var logs =
                    candidates
                        .Select(CreateAuditLog)
                        .ToList();

                if (logs.Count > 0)
                {
                    AuditLogs.AddRange(logs);

                    base.SaveChanges(
                        acceptAllChangesOnSuccess);
                }

                _auditInProgress = false;

                ownTransaction?.Commit();

                return result;
            }
            catch
            {
                _auditInProgress = false;

                ownTransaction?.Rollback();

                throw;
            }
            finally
            {
                ownTransaction?.Dispose();
            }
        }

        // ============================================================
        // SaveChangesAsync الداخلي
        // ============================================================

        private async Task<int> SaveChangesAsyncWithAudit(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken)
        {
            var candidates =
                PrepareAuditCandidates();

            if (candidates.Count == 0)
            {
                return await base.SaveChangesAsync(
                    acceptAllChangesOnSuccess,
                    cancellationToken);
            }

            IDbContextTransaction? ownTransaction = null;

            try
            {
                if (Database.CurrentTransaction == null)
                {
                    ownTransaction =
                        await Database.BeginTransactionAsync(
                            cancellationToken);
                }

                var result =
                    await base.SaveChangesAsync(
                        acceptAllChangesOnSuccess,
                        cancellationToken);

                _auditInProgress = true;

                var logs =
                    candidates
                        .Select(CreateAuditLog)
                        .ToList();

                if (logs.Count > 0)
                {
                    AuditLogs.AddRange(logs);

                    await base.SaveChangesAsync(
                        acceptAllChangesOnSuccess,
                        cancellationToken);
                }

                _auditInProgress = false;

                if (ownTransaction != null)
                {
                    await ownTransaction.CommitAsync(
                        cancellationToken);
                }

                return result;
            }
            catch
            {
                _auditInProgress = false;

                if (ownTransaction != null)
                {
                    await ownTransaction.RollbackAsync(
                        cancellationToken);
                }

                throw;
            }
            finally
            {
                ownTransaction?.Dispose();
            }
        }

        // ============================================================
        // تجهيز العمليات التي ستسجل
        // ============================================================

        private List<AuditCandidate> PrepareAuditCandidates()
        {
            var result =
                new List<AuditCandidate>();

            var entries =
                ChangeTracker.Entries()
                    .Where(e =>
                        e.Entity is not AuditLog &&
                        (e.State == EntityState.Added ||
                         e.State == EntityState.Modified ||
                         e.State == EntityState.Deleted))
                    .ToList();

            foreach (var entry in entries)
            {
                result.Add(
                    new AuditCandidate
                    {
                        Entry = entry,

                        EntityName =
                            entry.Metadata.ClrType.Name,

                        State =
                            entry.State,

                        EntityIdBefore =
                            GetEntityId(entry),

                        OldValues =
                            entry.State == EntityState.Added
                                ? null
                                : GetValues(entry),

                        NewValues =
                            entry.State == EntityState.Deleted
                                ? null
                                : GetValues(entry)
                    });
            }

            return result;
        }

        // ============================================================
        // إنشاء سجل AuditLog
        // ============================================================

        private AuditLog CreateAuditLog(
            AuditCandidate candidate)
        {
            var http =
                _httpContextAccessor?.HttpContext;

            var routeValues =
                http?.Request.RouteValues;

            var controllerName =
                routeValues?["controller"]?.ToString();

            var actionName =
                routeValues?["action"]?.ToString();

            var userId =
                http?.User?.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            var userName =
                http?.User?.Identity?.Name;

            var entityId =
                candidate.State == EntityState.Added
                    ? GetEntityId(candidate.Entry)
                    : candidate.EntityIdBefore;

            var actionType =
                ResolveActionType(candidate);

            return new AuditLog
            {
                Date = DateTime.Now,

                ActionType = actionType,

                EntityName = candidate.EntityName,

                EntityId = entityId,

                Description =
                    BuildDescription(
                        actionType,
                        candidate.EntityName,
                        entityId),

                UserId = userId,

                UserName = userName,

                ControllerName = controllerName,

                ActionName = actionName,

                HttpMethod =
                    http?.Request.Method,

                RequestPath =
                    http?.Request.Path.Value,

                IpAddress =
                    http?.Connection.RemoteIpAddress?
                        .ToString(),

                UserAgent =
                    http?.Request.Headers["User-Agent"]
                        .ToString(),

                OldValues =
                    candidate.OldValues,

                NewValues =
                    candidate.NewValues,

                ExtraData =
                    null
            };
        }

        // ============================================================
        // تحديد نوع العملية
        // ============================================================

        private string ResolveActionType(
            AuditCandidate candidate)
        {
            var entity =
                candidate.EntityName;

            // المرتجع
            if (candidate.State == EntityState.Added &&
                entity.Equals(
                    "Return",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "مرتجع";
            }

            // إقفال الفترة
            if (entity.Equals(
                    "CloseEntry",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "إقفال فترة";
            }

            if (entity.Equals(
                    "AccountingPeriod",
                    StringComparison.OrdinalIgnoreCase) &&
                candidate.State == EntityState.Modified)
            {
                if (candidate.NewValues != null &&
                    (
                        candidate.NewValues.Contains(
                            "\"Status\":\"Closed\"",
                            StringComparison.OrdinalIgnoreCase)
                        ||
                        candidate.NewValues.Contains(
                            "\"Status\":\"مغلقة\"",
                            StringComparison.OrdinalIgnoreCase)
                    ))
                {
                    return "إقفال فترة";
                }
            }

            // المصروفات
            if (candidate.State == EntityState.Added &&
                entity.Equals(
                    "Expense",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "إضافة مصروف";
            }

            // رأس المال
            if (candidate.State == EntityState.Added &&
                entity.Equals(
                    "Capital",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "رأس مال / سحب";
            }

            // المبيعات
            if (candidate.State == EntityState.Added &&
                entity.Equals(
                    "Sale",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "بيع";
            }

            // المشتريات
            if (candidate.State == EntityState.Added &&
                entity.Equals(
                    "Purchase",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "شراء";
            }

            return candidate.State switch
            {
                EntityState.Added => "إضافة",
                EntityState.Modified => "تعديل",
                EntityState.Deleted => "حذف",
                _ => "عملية"
            };
        }

        // ============================================================
        // الوصف
        // ============================================================

        private string BuildDescription(
            string actionType,
            string entityName,
            string? entityId)
        {
            if (string.IsNullOrWhiteSpace(entityId))
            {
                return $"{actionType} في {entityName}";
            }

            return
                $"{actionType} في {entityName} - الرقم {entityId}";
        }

        // ============================================================
        // القيم الآمنة
        // ============================================================

        private string GetValues(
            EntityEntry entry)
        {
            var values =
                new Dictionary<string, object?>();

            foreach (var property in entry.Properties)
            {
                var propertyName =
                    property.Metadata.Name;

                // عدم تسجيل المعلومات الحساسة
                if (IsSensitiveProperty(propertyName))
                    continue;

                values[propertyName] =
                    property.CurrentValue;
            }

            return JsonSerializer.Serialize(
                values,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });
        }

        // ============================================================
        // الحقول الحساسة
        // ============================================================

        private bool IsSensitiveProperty(
            string propertyName)
        {
            var sensitiveNames =
                new[]
                {
            "PasswordHash",
            "SecurityStamp",
            "ConcurrencyStamp",
            "AuthenticatorKey",
            "RecoveryCodes",
            "TwoFactorRecoveryCodes",
            "AccessToken",
            "RefreshToken"
                };

            return sensitiveNames.Contains(
                propertyName,
                StringComparer.OrdinalIgnoreCase);
        }

        // ============================================================
        // الحصول على المفتاح
        // ============================================================

        private string? GetEntityId(
            EntityEntry entry)
        {
            var primaryKey =
                entry.Metadata.FindPrimaryKey();

            if (primaryKey == null)
                return null;

            var values =
                primaryKey.Properties
                    .Select(p =>
                        $"{p.Name}={entry.Property(p.Name).CurrentValue}");

            return string.Join(",", values);
        }

        // ============================================================
        // كلاس داخلي
        // ============================================================

        private sealed class AuditCandidate
        {
            public EntityEntry Entry { get; set; } = null!;

            public string EntityName { get; set; } = string.Empty;

            public EntityState State { get; set; }

            public string? EntityIdBefore { get; set; }

            public string? OldValues { get; set; }

            public string? NewValues { get; set; }
        }


    }
}
