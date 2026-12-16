using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
    //[Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class AccountingPeriodController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountingPeriodController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة الفترات
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            var periods =
                await _context.accountingPeriods
                    .AsNoTracking()
                    .OrderByDescending(x => x.StartDate)
                    .ToListAsync();

            var current =
                periods.FirstOrDefault(
                    x =>
                        string.Equals(
                            x.Status,
                            "Open",
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        x.StartDate.Date <= today
                        &&
                        x.EndDate.Date >= today);

            var model =
                new AccountingPeriodDashboardViewModel
                {
                    TotalPeriods =
                        periods.Count,

                    OpenPeriods =
                        periods.Count(
                            x =>
                                string.Equals(
                                    x.Status,
                                    "Open",
                                    StringComparison.OrdinalIgnoreCase)),

                    ClosedPeriods =
                        periods.Count(
                            x =>
                                string.Equals(
                                    x.Status,
                                    "Closed",
                                    StringComparison.OrdinalIgnoreCase)),

                    CurrentOpenPeriodId =
                        current?.PeriodID,

                    CurrentOpenStartDate =
                        current?.StartDate,

                    CurrentOpenEndDate =
                        current?.EndDate,

                    Periods =
                        periods
                            .Select(
                                x =>
                                    new AccountingPeriodListItemViewModel
                                    {
                                        PeriodID =
                                            x.PeriodID,

                                        StartDate =
                                            x.StartDate,

                                        EndDate =
                                            x.EndDate,

                                        Status =
                                            x.Status,

                                        NetProfit =
                                            x.Status == "Closed"
                                                ? GetClosedPeriodProfit(
                                                    x.PeriodID)
                                                : 0m,

                                        IsCurrent =
                                            current != null &&
                                            current.PeriodID ==
                                            x.PeriodID
                                    })
                            .ToList()
                };

            return View(model);
        }

        // =========================================================
        // إنشاء فترة - GET
        // =========================================================
        [HttpGet]
        public IActionResult Create()
        {
            var start =
                new DateTime(
                    DateTime.Today.Year,
                    DateTime.Today.Month,
                    1);

            var end =
                start
                    .AddMonths(1)
                    .AddDays(-1);

            var model =
                new AccountingPeriod
                {
                    StartDate = start,
                    EndDate = end,
                    Status = "Open"
                };

            return View(model);
        }

        // =========================================================
        // إنشاء فترة - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AccountingPeriod model)
        {
            model.StartDate =
                model.StartDate.Date;

            model.EndDate =
                model.EndDate.Date;

            if (model.EndDate < model.StartDate)
            {
                ModelState.AddModelError(
                    nameof(model.EndDate),
                    "تاريخ نهاية الفترة يجب أن يكون بعد أو مساوياً لتاريخ البداية.");
            }

            var overlap =
                await _context.accountingPeriods
                    .AsNoTracking()
                    .AnyAsync(
                        p =>
                            model.StartDate <= p.EndDate.Date &&
                            model.EndDate >= p.StartDate.Date);

            if (overlap)
            {
                ModelState.AddModelError(
                    "",
                    "يوجد تعارض مع فترة محاسبية أخرى.");
            }

            if (!ModelState.IsValid)
                return View(model);

            model.Status = "Open";

            _context.accountingPeriods.Add(model);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم إنشاء الفترة المحاسبية بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // شاشة مراجعة الإقفال
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> ClosePeriod(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var period =
                await _context.accountingPeriods
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.PeriodID == id);

            if (period == null)
                return NotFound();

            var startDate =
                period.StartDate.Date;

            var endExclusive =
                period.EndDate.Date.AddDays(1);

            var details =
                await _context.journalDetails
                    .AsNoTracking()
                    .Include(x => x.Account)
                    .Include(x => x.JournalEntry)
                    .Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date >= startDate &&
                            x.JournalEntry.Date < endExclusive)
                    .ToListAsync();

            var totalRevenue =
                details
                    .Where(
                        x =>
                            x.Account != null &&
                            string.Equals(
                                x.Account.Type,
                                "Revenue",
                                StringComparison.OrdinalIgnoreCase))
                    .Sum(
                        x => x.Credit - x.Debit);

            var totalExpenses =
                details
                    .Where(
                        x =>
                            x.Account != null &&
                            string.Equals(
                                x.Account.Type,
                                "Expense",
                                StringComparison.OrdinalIgnoreCase))
                    .Sum(
                        x => x.Debit - x.Credit);

            var entryStatus =
                details
                    .GroupBy(x => x.EntryID)
                    .Select(
                        g =>
                        {
                            var debit =
                                g.Sum(x => x.Debit);

                            var credit =
                                g.Sum(x => x.Credit);

                            return
                                Math.Abs(
                                    debit - credit) < 0.005m;
                        })
                    .ToList();

            var unbalanced =
                entryStatus.Count(x => !x);

            var journalEntriesCount =
                entryStatus.Count;

            var isClosed =
                string.Equals(
                    period.Status,
                    "Closed",
                    StringComparison.OrdinalIgnoreCase);

            var canClose =
                !isClosed &&
                unbalanced == 0;

            var model =
                new AccountingPeriodCloseViewModel
                {
                    PeriodID =
                        period.PeriodID,

                    StartDate =
                        period.StartDate,

                    EndDate =
                        period.EndDate,

                    TotalRevenue =
                        totalRevenue,

                    TotalExpenses =
                        totalExpenses,

                    NetProfit =
                        totalRevenue -
                        totalExpenses,

                    JournalEntriesCount =
                        journalEntriesCount,

                    UnbalancedEntriesCount =
                        unbalanced,

                    IsClosed =
                        isClosed,

                    CanClose =
                        canClose,

                    Status =
                        period.Status
                };

            return View(model);
        }

        // =========================================================
        // تنفيذ الإقفال
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClosePeriodConfirmed(
            int PeriodId)
        {
            if (PeriodId <= 0)
                return NotFound();

            var userId =
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                ?.Value;

            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["ErrorMessage"] =
                    "لا يوجد مستخدم مسجل دخول.";

                return RedirectToAction(
                    nameof(Index));
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

            try
            {
                var period =
                    await _context.accountingPeriods
                        .FirstOrDefaultAsync(
                            x =>
                                x.PeriodID ==
                                PeriodId);

                if (period == null)
                    return NotFound();

                if (string.Equals(
                        period.Status,
                        "Closed",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "هذه الفترة مغلقة مسبقاً.");
                }

                // =================================================
                // منع إنشاء قيد إقفال مكرر
                // =================================================
                var closeAlreadyExists =
                    await _context.journalEntries
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.RefNo ==
                                $"CLOSE-{period.PeriodID}");

                if (closeAlreadyExists)
                {
                    throw new InvalidOperationException(
                        "يوجد قيد إقفال مسجل لهذه الفترة مسبقاً.");
                }

                // =================================================
                // التواريخ
                // =================================================
                var startDate =
                    period.StartDate.Date;

                var endExclusive =
                    period.EndDate.Date.AddDays(1);

                // =================================================
                // جلب قيود الفترة
                // =================================================
                var details =
                    await _context.journalDetails
                        .Include(x => x.Account)
                        .Include(x => x.JournalEntry)
                        .Where(
                            x =>
                                x.JournalEntry != null &&
                                x.JournalEntry.Date >= startDate &&
                                x.JournalEntry.Date < endExclusive)
                        .ToListAsync();

                // =================================================
                // التأكد من توازن جميع القيود
                // =================================================
                var unbalancedEntry =
                    details
                        .GroupBy(x => x.EntryID)
                        .Any(
                            g =>
                                Math.Abs(
                                    g.Sum(x => x.Debit) -
                                    g.Sum(x => x.Credit))
                                > 0.005m);

                if (unbalancedEntry)
                {
                    throw new InvalidOperationException(
                        "لا يمكن إقفال الفترة لأن هناك قيداً يومياً غير متزن.");
                }

                // =================================================
                // حساب أرباح الفترة قبل الإقفال
                // =================================================
                var revenueTotal =
                    details
                        .Where(
                            x =>
                                x.Account != null &&
                                string.Equals(
                                    x.Account.Type,
                                    "Revenue",
                                    StringComparison.OrdinalIgnoreCase))
                        .Sum(
                            x => x.Credit - x.Debit);

                var expenseTotal =
                    details
                        .Where(
                            x =>
                                x.Account != null &&
                                string.Equals(
                                    x.Account.Type,
                                    "Expense",
                                    StringComparison.OrdinalIgnoreCase))
                        .Sum(
                            x => x.Debit - x.Credit);

                var netProfit =
                    revenueTotal -
                    expenseTotal;

                // =================================================
                // حساب الأرباح المحتجزة
                //
                // نبحث بالكود وليس AccountID.
                // =================================================
                var retainedEarnings =
                    await _context.chartOfAccounts
                        .FirstOrDefaultAsync(
                            x => x.Code == "5200");

                if (retainedEarnings == null)
                {
                    throw new InvalidOperationException(
                        "لم يتم العثور على حساب الأرباح المحتجزة 5200.");
                }

                if (!retainedEarnings.IsActive ||
                    !retainedEarnings.AllowPosting)
                {
                    throw new InvalidOperationException(
                        "حساب الأرباح المحتجزة 5200 غير صالح للترحيل.");
                }

                // =================================================
                // الرصيد المجمع لكل حساب
                // =================================================
                var accountTotals =
                    details
                        .GroupBy(
                            x => x.AccountID)
                        .ToDictionary(
                            g => g.Key,
                            g => new
                            {
                                Debit =
                                    g.Sum(x => x.Debit),

                                Credit =
                                    g.Sum(x => x.Credit)
                            });

                // =================================================
                // قيد الإقفال
                //
                // لا ننشئ IncomeSummary جديد.
                // نقفل الإيرادات والمصروفات مباشرة
                // إلى الأرباح المحتجزة.
                // =================================================
                var closingDate =
                    period.EndDate
                        .Date
                        .AddDays(1)
                        .AddTicks(-1);

                var entry =
                    new JournalEntry
                    {
                        Date =
                            closingDate,

                        Description =
                            $"قيد إقفال الفترة {period.StartDate:yyyy/MM/dd} - {period.EndDate:yyyy/MM/dd}",

                        RefNo =
                            $"CLOSE-{period.PeriodID}",

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(entry);

                await _context.SaveChangesAsync();

                var closingDetails =
                    new List<JournalDetail>();

                // =================================================
                // إقفال الإيرادات
                // =================================================
                var revenueAccounts =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.Type == "Revenue")
                        .ToListAsync();

                foreach (var account in revenueAccounts)
                {
                    if (!accountTotals.TryGetValue(
                            account.AccountID,
                            out var totals))
                    {
                        continue;
                    }

                    var balance =
                        totals.Credit -
                        totals.Debit;

                    if (Math.Abs(balance) < 0.005m)
                        continue;

                    if (balance > 0)
                    {
                        // تصفير الإيراد
                        // Dr Revenue
                        // Cr Retained Earnings
                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    account.AccountID,

                                Debit =
                                    balance,

                                Credit =
                                    0m
                            });

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    retainedEarnings.AccountID,

                                Debit =
                                    0m,

                                Credit =
                                    balance
                            });
                    }
                    else
                    {
                        // في حالة وجود رصيد مدين على حساب الإيراد
                        var amount =
                            Math.Abs(balance);

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    retainedEarnings.AccountID,

                                Debit =
                                    amount,

                                Credit =
                                    0m
                            });

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    account.AccountID,

                                Debit =
                                    0m,

                                Credit =
                                    amount
                            });
                    }
                }

                // =================================================
                // إقفال المصروفات
                // =================================================
                var expenseAccounts =
                    await _context.chartOfAccounts
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.Type == "Expense")
                        .ToListAsync();

                foreach (var account in expenseAccounts)
                {
                    if (!accountTotals.TryGetValue(
                            account.AccountID,
                            out var totals))
                    {
                        continue;
                    }

                    var balance =
                        totals.Debit -
                        totals.Credit;

                    if (Math.Abs(balance) < 0.005m)
                        continue;

                    if (balance > 0)
                    {
                        // تصفير المصروف
                        // Dr Retained Earnings
                        // Cr Expense
                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    retainedEarnings.AccountID,

                                Debit =
                                    balance,

                                Credit =
                                    0m
                            });

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    account.AccountID,

                                Debit =
                                    0m,

                                Credit =
                                    balance
                            });
                    }
                    else
                    {
                        var amount =
                            Math.Abs(balance);

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    account.AccountID,

                                Debit =
                                    amount,

                                Credit =
                                    0m
                            });

                        closingDetails.Add(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    retainedEarnings.AccountID,

                                Debit =
                                    0m,

                                Credit =
                                    amount
                            });
                    }
                }

                if (closingDetails.Count == 0)
                {
                    // الفترة بلا حركة محاسبية.
                    // لا ننشئ قيداً فارغاً.
                    _context.journalEntries.Remove(entry);

                    period.Status = "Closed";

                    _context.accountingPeriods.Update(
                        period);

                    _context.closeEntries.Add(
                        new CloseEntry
                        {
                            PeriodID =
                                period.PeriodID,

                            Date =
                                closingDate,

                            NetProfit =
                                0m,

                            TransferToAccountID =
                                retainedEarnings.AccountID
                        });

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] =
                        "تم إقفال الفترة بدون حركة محاسبية.";

                    return RedirectToAction(
                        nameof(Index));
                }

                // =================================================
                // حفظ تفاصيل قيد الإقفال
                // =================================================
                _context.journalDetails.AddRange(
                    closingDetails);

                await _context.SaveChangesAsync();

                // =================================================
                // التحقق النهائي من توازن قيد الإقفال
                // =================================================
                var closingDebit =
                    closingDetails.Sum(
                        x => x.Debit);

                var closingCredit =
                    closingDetails.Sum(
                        x => x.Credit);

                if (Math.Abs(
                        closingDebit -
                        closingCredit) > 0.005m)
                {
                    throw new InvalidOperationException(
                        "فشل التحقق من توازن قيد الإقفال.");
                }

                // =================================================
                // سجل الإقفال
                // =================================================
                var closeEntry =
                    new CloseEntry
                    {
                        PeriodID =
                            period.PeriodID,

                        Date =
                            closingDate,

                        NetProfit =
                            netProfit,

                        TransferToAccountID =
                            retainedEarnings.AccountID
                    };

                _context.closeEntries.Add(
                    closeEntry);

                // =================================================
                // إغلاق الفترة
                // =================================================
                period.Status =
                    "Closed";

                _context.accountingPeriods.Update(
                    period);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"تم إقفال الفترة بنجاح. نتيجة الفترة: {netProfit:N2}";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    $"فشل إقفال الفترة: {ex.Message}";

                return RedirectToAction(
                    nameof(ClosePeriod),
                    new
                    {
                        id = PeriodId
                    });
            }
        }

        // =========================================================
        // ربح الفترة المغلقة لسطر القائمة
        // =========================================================
        private decimal GetClosedPeriodProfit(
            int periodId)
        {
            var closeEntry =
                _context.closeEntries
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.PeriodID ==
                            periodId)
                    .OrderByDescending(
                        x => x.Date)
                    .FirstOrDefault();

            return closeEntry?.NetProfit ?? 0m;
        }
    }
}
