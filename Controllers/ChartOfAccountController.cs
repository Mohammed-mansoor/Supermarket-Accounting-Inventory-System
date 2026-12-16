using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.Accounting;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModels;

namespace Suppermaket.Controllers
{
  // [Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class ChartOfAccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        // =========================================================
        // حسابات النظام المحمية
        // =========================================================
        private static readonly HashSet<string> SystemAccountCodes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "1000",
                "1100",
                "1110",
                "1120",
                "1200",
                "1300",
                "1400",

                "2000",
                "2100",
                "2200",
                "2300",
                "2400",
                "2500",

                "3000",
                "3100",
                "3200",
                "3300",

                "4000",
                "4100",

                "5000",
                "5100",
                "5200",
                "5300",

                "6000",
                "6100",
                "6200",
                "6300",

                "7000",
                "7100",
                "7110",
                "7120",
                "7130",
                "7140",
                "7150",
                "7200",
                "7210",
                "7220"
            };

        public ChartOfAccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // الصفحة الرئيسية - الدليل المحاسبي
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? type,
            string? status,
            string? structure)
        {
            search = search?.Trim() ?? string.Empty;
            type = type?.Trim() ?? string.Empty;

            status = string.IsNullOrWhiteSpace(status)
                ? "all"
                : status.Trim().ToLowerInvariant();

            structure = string.IsNullOrWhiteSpace(structure)
                ? "all"
                : structure.Trim().ToLowerInvariant();

            // -----------------------------------------------------
            // جلب الحسابات
            // -----------------------------------------------------
            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .OrderBy(x => x.Code)
                    .ToListAsync();

            // -----------------------------------------------------
            // أرصدة الحسابات من القيود
            // -----------------------------------------------------
            var balanceRows =
                await _context.journalDetails
                    .AsNoTracking()
                    .GroupBy(x => x.AccountID)
                    .Select(g => new
                    {
                        AccountID = g.Key,

                        Debit = g.Sum(x => x.Debit),

                        Credit = g.Sum(x => x.Credit),

                        JournalCount =
                            g.Select(x => x.EntryID)
                                .Distinct()
                                .Count()
                    })
                    .ToListAsync();

            var balanceLookup =
                balanceRows.ToDictionary(
                    x => x.AccountID,
                    x => x);

            // -----------------------------------------------------
            // إنشاء عقد الشجرة
            // -----------------------------------------------------
            var nodeLookup =
                accounts.ToDictionary(
                    account => account.AccountID,
                    account =>
                    {
                        balanceLookup.TryGetValue(
                            account.AccountID,
                            out var balance);

                        var debit =
                            balance?.Debit ?? 0m;

                        var credit =
                            balance?.Credit ?? 0m;

                        return new AccountTreeNodeViewModel
                        {
                            AccountID =
                                account.AccountID,

                            Code =
                                account.Code,

                            Name =
                                account.Name,

                            Type =
                                account.Type,

                            TypeName =
                                AccountTypeCatalog.GetArabicName(
                                    account.Type),

                            ParentID =
                                account.ParentID,

                            IsActive =
                                account.IsActive,

                            IsSystem =
                                IsSystemCode(
                                    account.Code),

                            AllowPosting =
                                account.AllowPosting,

                            DirectBalance =
                                CalculateBalance(
                                    account.Type,
                                    debit,
                                    credit),

                            Balance =
                                CalculateBalance(
                                    account.Type,
                                    debit,
                                    credit),

                            DirectJournalCount =
                                balance?.JournalCount ?? 0,

                            Depth = 0
                        };
                    });

            // -----------------------------------------------------
            // بناء العلاقة الأب / الابن
            // -----------------------------------------------------
            foreach (var account in accounts)
            {
                if (!account.ParentID.HasValue)
                    continue;

                if (!nodeLookup.TryGetValue(
                        account.ParentID.Value,
                        out var parent))
                    continue;

                if (!nodeLookup.TryGetValue(
                        account.AccountID,
                        out var child))
                    continue;

                child.Depth =
                    CalculateNodeDepth(
                        account.AccountID,
                        accounts);

                parent.Children.Add(child);
            }

            // -----------------------------------------------------
            // ترتيب الأبناء + حساب رصيد الشجرة
            // -----------------------------------------------------
            foreach (var root in nodeLookup.Values
                         .Where(x => !x.ParentID.HasValue))
            {
                root.Depth = 0;

                root.Children =
                    root.Children
                        .OrderBy(x => x.Code)
                        .ToList();

                CalculateTreeBalance(root);
            }

            foreach (var node in nodeLookup.Values)
            {
                node.Children =
                    node.Children
                        .OrderBy(x => x.Code)
                        .ToList();
            }

            // -----------------------------------------------------
            // تطبيق الفلاتر
            // -----------------------------------------------------
            var filteredTree =
                nodeLookup.Values
                    .Where(x => !x.ParentID.HasValue)
                    .OrderBy(x => x.Code)
                    .Select(x =>
                        FilterTree(
                            x,
                            search,
                            type,
                            status,
                            structure))
                    .Where(x => x != null)
                    .Cast<AccountTreeNodeViewModel>()
                    .ToList();

            // -----------------------------------------------------
            // النموذج
            // -----------------------------------------------------
            var model =
                new ChartOfAccountDashboardViewModel
                {
                    Search =
                        search,

                    Type =
                        type,

                    Status =
                        status,

                    Structure =
                        structure,

                    TotalCount =
                        accounts.Count,

                    MainCount =
                        accounts.Count(
                            x => !x.ParentID.HasValue),

                    SubCount =
                        accounts.Count(
                            x => x.ParentID.HasValue),

                    ActiveCount =
                        accounts.Count(
                            x => x.IsActive),

                    JournalLinkedCount =
                        balanceRows.Count,

                    Tree =
                        filteredTree
                };

            LoadTypeFilter();

            return View(model);
        }

        // =========================================================
        // تفاصيل الحساب
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Details(
            int id,
            DateTime? fromDate,
            DateTime? toDate)
        {
            if (id <= 0)
                return NotFound();

            // -----------------------------------------------------
            // الحساب
            // -----------------------------------------------------
            var account =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Include(x => x.Parent)
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(
                        x => x.AccountID == id);

            if (account == null)
                return NotFound();

            // -----------------------------------------------------
            // ضبط التواريخ
            // -----------------------------------------------------
            fromDate =
                fromDate?.Date;

            toDate =
                toDate?.Date;

            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value > toDate.Value)
            {
                (fromDate, toDate) =
                    (toDate, fromDate);
            }

            // =====================================================
            // إجماليات الحساب كاملة
            // =====================================================
            var totalDebit =
                await _context.journalDetails
                    .AsNoTracking()
                    .Where(x =>
                        x.AccountID == id)
                    .Select(x =>
                        (decimal?)x.Debit)
                    .SumAsync()
                    ?? 0m;

            var totalCredit =
                await _context.journalDetails
                    .AsNoTracking()
                    .Where(x =>
                        x.AccountID == id)
                    .Select(x =>
                        (decimal?)x.Credit)
                    .SumAsync()
                    ?? 0m;

            var journalCount =
                await _context.journalDetails
                    .AsNoTracking()
                    .Where(x =>
                        x.AccountID == id)
                    .Select(x => x.EntryID)
                    .Distinct()
                    .CountAsync();

            // =====================================================
            // قيود الفترة
            // =====================================================
            var journalLinesQuery =
                _context.journalDetails
                    .AsNoTracking()
                    .Include(x => x.JournalEntry)
                    .Where(x =>
                        x.AccountID == id);

            if (fromDate.HasValue)
            {
                journalLinesQuery =
                    journalLinesQuery.Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date >=
                            fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var endExclusive =
                    toDate.Value.AddDays(1);

                journalLinesQuery =
                    journalLinesQuery.Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date <
                            endExclusive);
            }

            var journalLines =
                await journalLinesQuery
                    .OrderBy(
                        x =>
                            x.JournalEntry != null
                                ? x.JournalEntry.Date
                                : DateTime.MinValue)
                    .ThenBy(x => x.DetailID)
                    .ToListAsync();

            // =====================================================
            // الرصيد الافتتاحي
            // =====================================================
            decimal openingBalance = 0m;

            if (fromDate.HasValue)
            {
                var beforeFrom =
                    await _context.journalDetails
                        .AsNoTracking()
                        .Include(x => x.JournalEntry)
                        .Where(
                            x =>
                                x.AccountID == id &&
                                x.JournalEntry != null &&
                                x.JournalEntry.Date <
                                fromDate.Value)
                        .GroupBy(x => x.AccountID)
                        .Select(g => new
                        {
                            Debit =
                                g.Sum(x => x.Debit),

                            Credit =
                                g.Sum(x => x.Credit)
                        })
                        .FirstOrDefaultAsync();

                if (beforeFrom != null)
                {
                    openingBalance =
                        CalculateBalance(
                            account.Type,
                            beforeFrom.Debit,
                            beforeFrom.Credit);
                }
            }

            // =====================================================
            // Entry IDs
            // =====================================================
            var entryIds =
                journalLines
                    .Select(x => x.EntryID)
                    .Distinct()
                    .ToList();

            // =====================================================
            // الحسابات المقابلة
            //
            // مهم:
            // لا نستخدم Include متسلسلاً يسبب Cycle.
            // =====================================================
            var counterpartDetails =
                entryIds.Count == 0
                    ? new List<JournalDetail>()
                    : await _context.journalDetails
                        .AsNoTracking()
                        .Include(x => x.Account)
                        .Where(
                            x =>
                                entryIds.Contains(
                                    x.EntryID) &&
                                x.AccountID != id)
                        .ToListAsync();

            var counterpartLookup =
                counterpartDetails
                    .GroupBy(x => x.EntryID)
                    .ToDictionary(
                        g => g.Key,
                        g =>
                            g.Select(
                                d =>
                                    new AccountCounterpartViewModel
                                    {
                                        AccountID =
                                            d.AccountID,

                                        Code =
                                            d.Account?.Code
                                            ?? "-",

                                        Name =
                                            d.Account?.Name
                                            ?? "حساب غير معروف",

                                        Debit =
                                            d.Debit,

                                        Credit =
                                            d.Credit
                                    })
                            .ToList());

            // =====================================================
            // كشف الحساب + الرصيد الجاري
            // =====================================================
            var ledgerLines =
                new List<AccountLedgerLineViewModel>();

            var runningBalance =
                openingBalance;

            foreach (var line in journalLines)
            {
                runningBalance +=
                    CalculateMovement(
                        account.Type,
                        line.Debit,
                        line.Credit);

                counterpartLookup.TryGetValue(
                    line.EntryID,
                    out var counterparts);

                ledgerLines.Add(
                    new AccountLedgerLineViewModel
                    {
                        DetailID =
                            line.DetailID,

                        EntryID =
                            line.EntryID,

                        RefNo =
                            line.JournalEntry?.RefNo
                            ?? "-",

                        Description =
                            line.JournalEntry?.Description
                            ?? "-",

                        Date =
                            line.JournalEntry?.Date
                            ?? DateTime.MinValue,

                        Debit =
                            line.Debit,

                        Credit =
                            line.Credit,

                        RunningBalance =
                            runningBalance,

                        Counterparts =
                            counterparts
                            ?? new List<AccountCounterpartViewModel>()
                    });
            }

            // =====================================================
            // ملخص الحسابات المقابلة
            // =====================================================
            var counterpartSummary =
                counterpartDetails
                    .GroupBy(
                        x =>
                            new
                            {
                                x.AccountID,

                                Code =
                                    x.Account?.Code ?? "-",

                                Name =
                                    x.Account?.Name
                                    ?? "حساب غير معروف"
                            })
                    .Select(
                        g =>
                        {
                            var debit =
                                g.Sum(x => x.Debit);

                            var credit =
                                g.Sum(x => x.Credit);

                            return new AccountCounterpartSummaryViewModel
                            {
                                AccountID =
                                    g.Key.AccountID,

                                Code =
                                    g.Key.Code,

                                Name =
                                    g.Key.Name,

                                Debit =
                                    debit,

                                Credit =
                                    credit,

                                Net =
                                    CalculateBalance(
                                        account.Type,
                                        debit,
                                        credit),

                                JournalCount =
                                    g.Select(
                                        x => x.EntryID)
                                     .Distinct()
                                     .Count()
                            };
                        })
                    .OrderByDescending(
                        x => Math.Abs(x.Net))
                    .ToList();

            // =====================================================
            // قواعد الترحيل المرتبطة
            // =====================================================
            var postingRules =
                await _context.postingRules
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.DebitAccountID == id ||
                            x.CreditAccountID == id)
                    .OrderBy(x => x.Operation)
                    .ToListAsync();

            var ruleAccountIds =
                postingRules
                    .SelectMany(
                        x =>
                            new[]
                            {
                                x.DebitAccountID,
                                x.CreditAccountID
                            })
                    .Distinct()
                    .ToList();

            var ruleAccounts =
                ruleAccountIds.Count == 0
                    ? new Dictionary<int, ChartOfAccount>()
                    : await _context.chartOfAccounts
                        .AsNoTracking()
                        .Where(
                            x =>
                                ruleAccountIds.Contains(
                                    x.AccountID))
                        .ToDictionaryAsync(
                            x => x.AccountID);

            // =====================================================
            // تجهيز قواعد الترحيل
            //
            // لا نعتمد على PostingOperationCatalog
            // حتى لا يكون هناك Dependency غير موجود.
            // =====================================================
            var postingRuleModels =
                postingRules
                    .Select(
                        rule =>
                        {
                            ruleAccounts.TryGetValue(
                                rule.DebitAccountID,
                                out var debitAccount);

                            ruleAccounts.TryGetValue(
                                rule.CreditAccountID,
                                out var creditAccount);
                            var operation =
    PostingOperationCatalog.Find(
        rule.Operation);
                            return new AccountPostingRuleItemViewModel
                            {
                                Operation =
                                    rule.Operation,

                                OperationName =
    operation?.Name
    ?? rule.Operation,

                                Group =
    operation?.Group
    ?? "أخرى",

                                Description =
                                    rule.Description
                                    ?? "-",

                                DebitAccountCode =
                                    debitAccount?.Code
                                    ?? "-",

                                DebitAccountName =
                                    debitAccount?.Name
                                    ?? "-",

                                CreditAccountCode =
                                    creditAccount?.Code
                                    ?? "-",

                                CreditAccountName =
                                    creditAccount?.Name
                                    ?? "-",

                                IsDebitSide =
                                    rule.DebitAccountID == id,

                                IsCreditSide =
                                    rule.CreditAccountID == id
                            };
                        })
                    .ToList();

            // =====================================================
            // إجماليات الفترة
            // =====================================================
            var periodDebit =
                journalLines.Sum(
                    x => x.Debit);

            var periodCredit =
                journalLines.Sum(
                    x => x.Credit);

            var balance =
                CalculateBalance(
                    account.Type,
                    totalDebit,
                    totalCredit);

            // =====================================================
            // النموذج النهائي
            // =====================================================
            var model =
                new AccountDetailsDashboardViewModel
                {
                    Account =
                        account,

                    TypeName =
                        AccountTypeCatalog
                            .GetArabicName(
                                account.Type),

                    IsSystem =
                        IsSystemCode(
                            account.Code),

                    TotalDebit =
                        totalDebit,

                    TotalCredit =
                        totalCredit,

                    Balance =
                        balance,

                    BalanceNatureName =
                        GetBalanceNature(
                            account.Type,
                            balance),

                    JournalCount =
                        journalCount,

                    PeriodJournalCount =
                        entryIds.Count,

                    OpeningBalance =
                        openingBalance,

                    PeriodDebit =
                        periodDebit,

                    PeriodCredit =
                        periodCredit,

                    FromDate =
                        fromDate,

                    ToDate =
                        toDate,

                    Children =
                        account.Children?
                            .OrderBy(
                                x => x.Code)
                            .ToList()
                        ?? new List<ChartOfAccount>(),

                    LedgerLines =
                        ledgerLines,

                    Counterparts =
                        counterpartSummary,

                    PostingRules =
                        postingRuleModels
                };

            return View(model);
        }

        // =========================================================
        // إنشاء حساب
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Create(
            int? parentId = null)
        {
            var model =
                new ChartOfAccountEditorViewModel
                {
                    ParentID =
                        parentId,

                    Type =
                        "Asset",

                    AllowPosting =
                        true,

                    IsActive =
                        true
                };

            if (parentId.HasValue)
            {
                var parent =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.AccountID ==
                                parentId.Value);

                if (parent != null)
                {
                    model.Type =
                        parent.Type;
                }
            }

            await LoadEditorLookupsAsync(
                model);

            return View(model);
        }

        // =========================================================
        // حفظ الحساب الجديد
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ChartOfAccountEditorViewModel model)
        {
            NormalizeEditor(model);

            await ValidateEditorAsync(
                model,
                null);

            if (!ModelState.IsValid)
            {
                await LoadEditorLookupsAsync(
                    model);

                return View(model);
            }

            var account =
                new ChartOfAccount
                {
                    Code =
                        model.Code,

                    Name =
                        model.Name,

                    Type =
                        model.Type,

                    ParentID =
                        model.ParentID,

                    AllowPosting =
                        model.AllowPosting,

                    IsActive =
                        model.IsActive
                };

            // -----------------------------------------------------
            // إذا كان للحساب أب
            // -----------------------------------------------------
            if (account.ParentID.HasValue)
            {
                var parent =
                    await _context.chartOfAccounts
                        .FirstOrDefaultAsync(
                            x =>
                                x.AccountID ==
                                account.ParentID.Value);

                if (parent == null)
                {
                    ModelState.AddModelError(
                        nameof(model.ParentID),
                        "الحساب الأب غير موجود.");

                    await LoadEditorLookupsAsync(
                        model);

                    return View(model);
                }

                // الحساب الأب أصبح تجميعياً
                parent.AllowPosting =
                    false;
            }

            _context.chartOfAccounts.Add(
                account);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "تم إنشاء الحساب بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // تعديل الحساب
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Edit(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var account =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(
                        x =>
                            x.AccountID == id);

            if (account == null)
                return NotFound();

            var model =
                new ChartOfAccountEditorViewModel
                {
                    AccountID =
                        account.AccountID,

                    Code =
                        account.Code,

                    Name =
                        account.Name,

                    Type =
                        account.Type,

                    ParentID =
                        account.ParentID,

                    AllowPosting =
                        account.AllowPosting,

                    IsActive =
                        account.IsActive,

                    IsSystem =
                        IsSystemCode(
                            account.Code),

                    HasChildren =
                        account.Children?.Any()
                        ?? false
                };

            await LoadEditorLookupsAsync(
                model,
                id);

            return View(model);
        }

        // =========================================================
        // حفظ تعديل الحساب
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            ChartOfAccountEditorViewModel model)
        {
            NormalizeEditor(model);

            var account =
                await _context.chartOfAccounts
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(
                        x =>
                            x.AccountID ==
                            model.AccountID);

            if (account == null)
                return NotFound();

            // -----------------------------------------------------
            // حساب النظام محمي
            // -----------------------------------------------------
            if (IsSystemCode(account.Code))
            {
                TempData["Error"] =
                    "هذا حساب نظام محمي ولا يسمح بتغيير بنيته أو حالته.";

                return RedirectToAction(
                    nameof(Details),
                    new
                    {
                        id =
                            account.AccountID
                    });
            }

            // -----------------------------------------------------
            // هل الحساب مستخدم في قيود؟
            // -----------------------------------------------------
            var journalExists =
                await _context.journalDetails
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.AccountID ==
                            account.AccountID);

            await ValidateEditorAsync(
                model,
                account.AccountID);

            // لا نسمح بتغيير نوع حساب مستخدم محاسبياً
            if (journalExists &&
                !string.Equals(
                    account.Type,
                    model.Type,
                    StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.Type),
                    "لا يمكن تغيير نوع حساب مستخدم في قيود محاسبية.");
            }

            // لا نسمح بتغيير كود حساب مستخدم في القيود
            if (journalExists &&
                !string.Equals(
                    account.Code,
                    model.Code,
                    StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "لا يمكن تغيير رقم حساب مستخدم في قيود محاسبية.");
            }

            if (!ModelState.IsValid)
            {
                model.HasChildren =
                    account.Children?.Any()
                    ?? false;

                await LoadEditorLookupsAsync(
                    model,
                    account.AccountID);

                return View(model);
            }

            // -----------------------------------------------------
            // تحديث البيانات
            // -----------------------------------------------------
            account.Code =
                model.Code;

            account.Name =
                model.Name;

            account.Type =
                model.Type;

            account.ParentID =
                model.ParentID;

            account.IsActive =
                model.IsActive;

            account.AllowPosting =
                account.Children?.Any() == true
                    ? false
                    : model.AllowPosting;

            // -----------------------------------------------------
            // إذا أصبح للحساب أب
            // -----------------------------------------------------
            if (account.ParentID.HasValue)
            {
                var parent =
                    await _context.chartOfAccounts
                        .FirstOrDefaultAsync(
                            x =>
                                x.AccountID ==
                                account.ParentID.Value);

                if (parent != null)
                {
                    parent.AllowPosting =
                        false;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "تم تحديث الحساب بنجاح.";

            return RedirectToAction(
                nameof(Details),
                new
                {
                    id =
                        account.AccountID
                });
        }

        // =========================================================
        // تفعيل / تعطيل الحساب
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var account =
                await _context.chartOfAccounts
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(
                        x =>
                            x.AccountID == id);

            if (account == null)
                return NotFound();

            if (IsSystemCode(account.Code))
            {
                TempData["Error"] =
                    "حسابات النظام محمية ولا يمكن تعطيلها.";

                return RedirectToAction(
                    nameof(Index));
            }

            // لا نعطل حساباً أباً يحتوي على أبناء نشطين
            if (account.IsActive &&
                account.Children?.Any(
                    x => x.IsActive) == true)
            {
                TempData["Error"] =
                    "لا يمكن تعطيل حساب أب يحتوي على حسابات فرعية نشطة.";

                return RedirectToAction(
                    nameof(Index));
            }

            account.IsActive =
                !account.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                account.IsActive
                    ? "تم تفعيل الحساب."
                    : "تم تعطيل الحساب.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // حذف الحساب
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var account =
                await _context.chartOfAccounts
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(
                        x =>
                            x.AccountID == id);

            if (account == null)
                return NotFound();

            // -----------------------------------------------------
            // حماية حسابات النظام
            // -----------------------------------------------------
            if (IsSystemCode(account.Code))
            {
                TempData["Error"] =
                    "لا يمكن حذف حساب نظام.";

                return RedirectToAction(
                    nameof(Index));
            }

            // -----------------------------------------------------
            // منع حذف حساب لديه أبناء
            // -----------------------------------------------------
            if (account.Children?.Any() == true)
            {
                TempData["Error"] =
                    "لا يمكن حذف حساب يحتوي على حسابات فرعية.";

                return RedirectToAction(
                    nameof(Index));
            }

            // -----------------------------------------------------
            // منع حذف حساب مستخدم في قيود
            // -----------------------------------------------------
            var hasJournalDetails =
                await _context.journalDetails
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.AccountID == id);

            if (hasJournalDetails)
            {
                TempData["Error"] =
                    "لا يمكن حذف حساب تم استخدامه في قيود يومية.";

                return RedirectToAction(
                    nameof(Index));
            }

            // -----------------------------------------------------
            // منع حذف حساب مرتبط بقواعد الترحيل
            // -----------------------------------------------------
            var hasPostingRules =
                await _context.postingRules
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.DebitAccountID == id ||
                            x.CreditAccountID == id);

            if (hasPostingRules)
            {
                TempData["Error"] =
                    "لا يمكن حذف حساب مرتبط بقواعد ترحيل.";

                return RedirectToAction(
                    nameof(Index));
            }

            // -----------------------------------------------------
            // ملاحظة:
            // CloseEntry في الموديل الحالي لديك لا يحتوي AccountID،
            // لذلك لا نستخدمه هنا حتى لا يحدث CS1061.
            // -----------------------------------------------------

            _context.chartOfAccounts.Remove(
                account);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "تم حذف الحساب بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // أنواع الحسابات للفلاتر
        // =========================================================
        private void LoadTypeFilter()
        {
            ViewBag.AccountTypes =
                AccountTypeCatalog.All
                    .Select(
                        x =>
                            new SelectListItem
                            {
                                Value =
                                    x.Code,

                                Text =
                                    x.Name
                            })
                    .ToList();
        }

        // =========================================================
        // بيانات Create / Edit
        // =========================================================
        private async Task LoadEditorLookupsAsync(
            ChartOfAccountEditorViewModel model,
            int? editingId = null)
        {
            ViewBag.AccountTypes =
                AccountTypeCatalog.All
                    .Select(
                        x =>
                            new SelectListItem
                            {
                                Value =
                                    x.Code,

                                Text =
                                    x.Name,

                                Selected =
                                    string.Equals(
                                        x.Code,
                                        model.Type,
                                        StringComparison.OrdinalIgnoreCase)
                            })
                    .ToList();

            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .OrderBy(x => x.Code)
                    .ToListAsync();

            var excludedIds =
                new HashSet<int>();

            // -----------------------------------------------------
            // عند التعديل نستبعد الحساب نفسه وجميع أبناءه
            // -----------------------------------------------------
            if (editingId.HasValue)
            {
                var lookup =
                    accounts.ToLookup(
                        x => x.ParentID);

                var stack =
                    new Stack<int>();

                stack.Push(
                    editingId.Value);

                while (stack.Count > 0)
                {
                    var current =
                        stack.Pop();

                    foreach (var child
                             in lookup[current])
                    {
                        if (excludedIds.Add(
                            child.AccountID))
                        {
                            stack.Push(
                                child.AccountID);
                        }
                    }
                }

                excludedIds.Add(
                    editingId.Value);
            }

            // -----------------------------------------------------
            // الحساب الأب
            // -----------------------------------------------------
            var parentItems =
                new List<SelectListItem>
                {
                    new SelectListItem
                    {
                        Value =
                            "",

                        Text =
                            "— بدون حساب أب —",

                        Selected =
                            !model.ParentID.HasValue
                    }
                };

            foreach (var account in accounts)
            {
                if (excludedIds.Contains(
                    account.AccountID))
                    continue;

                // لا نعرض الحساب الأب المعطل
                if (!account.IsActive)
                    continue;

                var depth =
                    GetAccountDepth(
                        account.AccountID,
                        accounts);

                var prefix =
                    depth <= 0
                        ? string.Empty
                        : new string(
                            '—',
                            depth * 2)
                          + " ";

                parentItems.Add(
                    new SelectListItem
                    {
                        Value =
                            account.AccountID.ToString(),

                        Text =
                            $"{prefix}{account.Code} - {account.Name}",

                        Selected =
                            model.ParentID ==
                            account.AccountID
                    });
            }

            ViewBag.ParentAccounts =
                parentItems;
        }

        // =========================================================
        // التحقق من الحساب
        // =========================================================
        private async Task ValidateEditorAsync(
            ChartOfAccountEditorViewModel model,
            int? editingId)
        {
            // -----------------------------------------------------
            // رقم الحساب
            // -----------------------------------------------------
            if (string.IsNullOrWhiteSpace(
                    model.Code))
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "رقم الحساب مطلوب.");
            }

            // -----------------------------------------------------
            // اسم الحساب
            // -----------------------------------------------------
            if (string.IsNullOrWhiteSpace(
                    model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "اسم الحساب مطلوب.");
            }

            // -----------------------------------------------------
            // نوع الحساب
            // -----------------------------------------------------
            if (AccountTypeCatalog.Find(
                    model.Type) == null)
            {
                ModelState.AddModelError(
                    nameof(model.Type),
                    "نوع الحساب غير صالح.");
            }

            // -----------------------------------------------------
            // حماية الأكواد المحجوزة
            // -----------------------------------------------------
            if (IsSystemCode(model.Code) &&
                !editingId.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "رقم الحساب محجوز لحسابات النظام.");
            }

            // -----------------------------------------------------
            // عدم تكرار رقم الحساب
            // -----------------------------------------------------
            var duplicate =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Code == model.Code &&
                            (!editingId.HasValue ||
                             x.AccountID !=
                             editingId.Value));

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "رقم الحساب مستخدم مسبقاً.");
            }

            // =====================================================
            // التحقق من الحساب الأب
            // =====================================================
            if (model.ParentID.HasValue)
            {
                var parent =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.AccountID ==
                                model.ParentID.Value);

                if (parent == null)
                {
                    ModelState.AddModelError(
                        nameof(model.ParentID),
                        "الحساب الأب غير موجود.");
                }
                else
                {
                    // الأب يجب أن يكون نشطاً
                    if (!parent.IsActive)
                    {
                        ModelState.AddModelError(
                            nameof(model.ParentID),
                            "لا يمكن ربط الحساب بحساب أب معطل.");
                    }

                    // نفس نوع الحساب
                    if (!string.Equals(
                            parent.Type,
                            model.Type,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError(
                            nameof(model.ParentID),
                            "يجب أن يكون نوع الحساب الفرعي مطابقاً لنوع الحساب الأب.");
                    }
                }

                // -------------------------------------------------
                // الحساب لا يكون أباً لنفسه
                // -------------------------------------------------
                if (editingId.HasValue &&
                    model.ParentID.Value ==
                    editingId.Value)
                {
                    ModelState.AddModelError(
                        nameof(model.ParentID),
                        "لا يمكن جعل الحساب أباً لنفسه.");
                }

                // -------------------------------------------------
                // منع إنشاء دورة في شجرة الحسابات
                // -------------------------------------------------
                if (editingId.HasValue &&
                    await IsDescendantAsync(
                        model.ParentID.Value,
                        editingId.Value))
                {
                    ModelState.AddModelError(
                        nameof(model.ParentID),
                        "لا يمكن اختيار أحد الحسابات الفرعية الحالية كحساب أب.");
                }
            }

            // -----------------------------------------------------
            // الحساب الذي له أبناء يجب أن يكون تجميعياً
            // -----------------------------------------------------
            if (editingId.HasValue)
            {
                var hasChildren =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.ParentID ==
                                editingId.Value);

                if (hasChildren &&
                    model.AllowPosting)
                {
                    ModelState.AddModelError(
                        nameof(model.AllowPosting),
                        "الحساب الذي يحتوي على حسابات فرعية يجب أن يكون حساباً تجميعياً.");
                }
            }
        }

        // =========================================================
        // فحص دورة الشجرة
        // =========================================================
        private async Task<bool> IsDescendantAsync(
            int possibleParentId,
            int accountId)
        {
            var currentId =
                possibleParentId;

            var visited =
                new HashSet<int>();

            while (
                currentId > 0 &&
                visited.Add(currentId))
            {
                if (currentId ==
                    accountId)
                {
                    return true;
                }

                var parentId =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.AccountID ==
                                currentId)
                        .Select(
                            x => x.ParentID)
                        .FirstOrDefaultAsync();

                if (!parentId.HasValue)
                    break;

                currentId =
                    parentId.Value;
            }

            return false;
        }

        // =========================================================
        // حساب رصيد شجرة الحساب
        // =========================================================
        private static decimal CalculateTreeBalance(
            AccountTreeNodeViewModel node)
        {
            decimal total =
                node.DirectBalance;

            foreach (var child
                     in node.Children)
            {
                total +=
                    CalculateTreeBalance(
                        child);
            }

            node.Balance =
                total;

            return total;
        }

        // =========================================================
        // فلترة الشجرة
        // =========================================================
        private static AccountTreeNodeViewModel? FilterTree(
            AccountTreeNodeViewModel node,
            string search,
            string type,
            string status,
            string structure)
        {
            bool selfMatch =
                true;

            // -----------------------------------------------------
            // البحث
            // -----------------------------------------------------
            if (!string.IsNullOrWhiteSpace(
                    search))
            {
                selfMatch =
                    node.Code.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    node.Name.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase);
            }

            // -----------------------------------------------------
            // نوع الحساب
            // -----------------------------------------------------
            if (!string.IsNullOrWhiteSpace(
                    type))
            {
                selfMatch =
                    selfMatch &&
                    string.Equals(
                        node.Type,
                        type,
                        StringComparison.OrdinalIgnoreCase);
            }

            // -----------------------------------------------------
            // الحالة
            // -----------------------------------------------------
            if (status == "active")
            {
                selfMatch =
                    selfMatch &&
                    node.IsActive;
            }
            else if (status == "inactive")
            {
                selfMatch =
                    selfMatch &&
                    !node.IsActive;
            }

            // -----------------------------------------------------
            // رئيسي / فرعي
            // -----------------------------------------------------
            if (structure == "main")
            {
                selfMatch =
                    selfMatch &&
                    !node.ParentID.HasValue;
            }
            else if (structure == "sub")
            {
                selfMatch =
                    selfMatch &&
                    node.ParentID.HasValue;
            }

            // -----------------------------------------------------
            // تصفية الأبناء
            // -----------------------------------------------------
            var filteredChildren =
                node.Children
                    .Select(
                        child =>
                            FilterTree(
                                child,
                                search,
                                type,
                                status,
                                structure))
                    .Where(
                        child =>
                            child != null)
                    .Cast<AccountTreeNodeViewModel>()
                    .ToList();

            // -----------------------------------------------------
            // لا الأب ولا الأبناء يطابقون
            // -----------------------------------------------------
            if (!selfMatch &&
                filteredChildren.Count == 0)
            {
                return null;
            }

            return new AccountTreeNodeViewModel
            {
                AccountID =
                    node.AccountID,

                Code =
                    node.Code,

                Name =
                    node.Name,

                Type =
                    node.Type,

                TypeName =
                    node.TypeName,

                ParentID =
                    node.ParentID,

                IsActive =
                    node.IsActive,

                IsSystem =
                    node.IsSystem,

                AllowPosting =
                    node.AllowPosting,

                DirectBalance =
                    node.DirectBalance,

                Balance =
                    node.Balance,

                DirectJournalCount =
                    node.DirectJournalCount,

                Depth =
                    node.Depth,

                Children =
                    filteredChildren
            };
        }

        // =========================================================
        // تحديد الحسابات المدينة بطبيعتها
        // =========================================================
        private static bool IsDebitNature(
            string? type)
        {
            return
                string.Equals(
                    type,
                    "Asset",
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    type,
                    "Expense",
                    StringComparison.OrdinalIgnoreCase);
        }

        // =========================================================
        // حساب الرصيد المحاسبي
        // =========================================================
        private static decimal CalculateBalance(
            string? type,
            decimal debit,
            decimal credit)
        {
            return IsDebitNature(type)
                ? debit - credit
                : credit - debit;
        }

        // =========================================================
        // حركة الحساب
        // =========================================================
        private static decimal CalculateMovement(
            string? type,
            decimal debit,
            decimal credit)
        {
            return CalculateBalance(
                type,
                debit,
                credit);
        }

        // =========================================================
        // طبيعة الرصيد
        // =========================================================
        private static string GetBalanceNature(
            string? type,
            decimal balance)
        {
            if (balance == 0)
                return "متوازن";

            return IsDebitNature(type)
                ? "مدين"
                : "دائن";
        }

        // =========================================================
        // حساب نظام؟
        // =========================================================
        private static bool IsSystemCode(
            string? code)
        {
            return
                !string.IsNullOrWhiteSpace(code)
                &&
                SystemAccountCodes.Contains(
                    code.Trim());
        }

        // =========================================================
        // تنظيف البيانات
        // =========================================================
        private static void NormalizeEditor(
            ChartOfAccountEditorViewModel model)
        {
            model.Code =
                model.Code?.Trim()
                ?? string.Empty;

            model.Name =
                model.Name?.Trim()
                ?? string.Empty;

            model.Type =
                model.Type?.Trim()
                ?? string.Empty;
        }

        // =========================================================
        // تحديد مستوى الحساب
        // =========================================================
        private static int GetAccountDepth(
            int accountId,
            List<ChartOfAccount> accounts)
        {
            var map =
                accounts.ToDictionary(
                    x => x.AccountID,
                    x => x.ParentID);

            var depth =
                0;

            var current =
                accountId;

            var visited =
                new HashSet<int>();

            while (
                map.TryGetValue(
                    current,
                    out var parentId) &&
                parentId.HasValue &&
                visited.Add(current))
            {
                depth++;

                current =
                    parentId.Value;
            }

            return depth;
        }

        // =========================================================
        // حساب العمق عند بناء الشجرة
        // =========================================================
        private static int CalculateNodeDepth(
            int accountId,
            List<ChartOfAccount> accounts)
        {
            var map =
                accounts.ToDictionary(
                    x => x.AccountID,
                    x => x.ParentID);

            var depth =
                0;

            var current =
                accountId;

            var visited =
                new HashSet<int>();

            while (
                map.TryGetValue(
                    current,
                    out var parentId) &&
                parentId.HasValue &&
                visited.Add(current))
            {
                depth++;

                current =
                    parentId.Value;
            }

            return depth;
        }

        // =========================================================
        // معلومات عمليات الترحيل
        //
        // بديل مستقل عن PostingOperationCatalog
        // =========================================================
       
        
    }
}