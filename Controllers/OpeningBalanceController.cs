using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إدخال الأرصدة الافتتاحية.
    ///
    /// الرصيد الافتتاحي يتم حفظه كقيد يومية متزن
    /// برقم مرجعي يبدأ بـ OPEN-.
    ///
    /// يسمح فقط بحسابات:
    /// الأصول + الخصوم + حقوق الملكية.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class OpeningBalanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OpeningBalanceController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // إنشاء رصيد افتتاحي - GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model =
                new OpeningBalanceViewModel
                {
                    Date = DateTime.Now,
                    Description =
                        "إثبات الأرصدة الافتتاحية",

                    Lines =
                        new List<OpeningBalanceLineViewModel>
                        {
                            new(),
                            new()
                        }
                };

            await LoadAccountsAsync();

            return View(model);
        }

        // =========================================================
        // حفظ الرصيد الافتتاحي - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            OpeningBalanceViewModel model)
        {
            // =====================================================
            // المستخدم الحالي
            // =====================================================
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            // =====================================================
            // تنظيف البيانات
            // =====================================================
            model.Description =
                model.Description?.Trim()
                ?? string.Empty;

            model.Date =
                model.Date == default
                    ? DateTime.Now
                    : model.Date;

            model.Lines ??=
                new List<OpeningBalanceLineViewModel>();

            // =====================================================
            // حذف الصفوف الفارغة
            // =====================================================
            model.Lines =
                model.Lines
                    .Where(
                        x =>
                            x.AccountID > 0 ||
                            x.Amount > 0)
                    .ToList();

            // =====================================================
            // الحد الأدنى
            // =====================================================
            if (model.Lines.Count < 2)
            {
                ModelState.AddModelError(
                    "",
                    "يجب أن يحتوي الرصيد الافتتاحي على حسابين على الأقل.");
            }

            // =====================================================
            // التحقق من طبيعة الرصيد والمبلغ
            // =====================================================
            foreach (var line in model.Lines)
            {
                line.Nature =
                    line.Nature?.Trim()
                    ?? string.Empty;

                if (line.Nature != "Debit" &&
                    line.Nature != "Credit")
                {
                    ModelState.AddModelError(
                        "",
                        "طبيعة الرصيد يجب أن تكون مدين أو دائن.");
                }

                if (line.Amount <= 0)
                {
                    ModelState.AddModelError(
                        "",
                        "جميع مبالغ الرصيد الافتتاحي يجب أن تكون أكبر من صفر.");
                }
            }

            // =====================================================
            // حساب الإجماليات
            // =====================================================
            var totalDebit =
                model.Lines
                    .Where(x => x.Nature == "Debit")
                    .Sum(x => x.Amount);

            var totalCredit =
                model.Lines
                    .Where(x => x.Nature == "Credit")
                    .Sum(x => x.Amount);

            var difference =
                Math.Round(
                    totalDebit - totalCredit,
                    2);

            if (totalDebit <= 0 ||
                totalCredit <= 0)
            {
                ModelState.AddModelError(
                    "",
                    "يجب أن يحتوي الرصيد الافتتاحي على طرف مدين وطرف دائن.");
            }

            if (Math.Abs(difference) > 0.005m)
            {
                ModelState.AddModelError(
                    "",
                    $"الرصيد الافتتاحي غير متزن. الفرق الحالي {Math.Abs(difference):N2}.");
            }

            // =====================================================
            // التحقق من الفترة المحاسبية
            // =====================================================
            var periodsExist =
                await _context.accountingPeriods
                    .AsNoTracking()
                    .AnyAsync();

            if (periodsExist)
            {
                var period =
                    await _context.accountingPeriods
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.StartDate.Date <=
                                model.Date.Date
                                &&
                                x.EndDate.Date >=
                                model.Date.Date);

                if (period == null)
                {
                    ModelState.AddModelError(
                        nameof(model.Date),
                        "تاريخ الرصيد الافتتاحي لا يقع داخل فترة محاسبية معرفة.");
                }
                else if (
                    string.Equals(
                        period.Status,
                        "Closed",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    string.Equals(
                        period.Status,
                        "مغلق",
                        StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(
                        nameof(model.Date),
                        "لا يمكن إضافة رصيد افتتاحي داخل فترة محاسبية مغلقة.");
                }
            }

            // =====================================================
            // الحسابات المحددة
            //
            // نسمح فقط:
            // Asset
            // Liability
            // Equity
            //
            // ولا نسمح:
            // Revenue
            // Expense
            // =====================================================
            var accountIds =
                model.Lines
                    .Select(x => x.AccountID)
                    .Distinct()
                    .ToList();

            var accounts =
                accountIds.Count == 0
                    ? new List<ChartOfAccount>()
                    : await _context.chartOfAccounts
                        .AsNoTracking()
                        .Where(
                            x =>
                                accountIds.Contains(
                                    x.AccountID))
                        .ToListAsync();

            if (accounts.Count !=
                accountIds.Count)
            {
                ModelState.AddModelError(
                    "",
                    "يوجد حساب واحد أو أكثر غير موجود.");
            }

            var validTypes =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase)
                {
                    "Asset",
                    "Liability",
                    "Equity"
                };

            foreach (var line in model.Lines)
            {
                var account =
                    accounts.FirstOrDefault(
                        x =>
                            x.AccountID ==
                            line.AccountID);

                if (account == null)
                    continue;

                // -------------------------------------------------
                // الحساب يجب أن يكون نشطاً
                // -------------------------------------------------
                if (!account.IsActive)
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Name}» معطل.");
                }

                // -------------------------------------------------
                // الحساب يجب أن يكون قابلاً للترحيل
                // -------------------------------------------------
                if (!account.AllowPosting)
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Name}» حساب تجميعي ولا يسمح بالترحيل المباشر.");
                }

                // -------------------------------------------------
                // الرصيد الافتتاحي لا يدخل على الإيرادات والمصروفات
                // -------------------------------------------------
                if (!validTypes.Contains(
                        account.Type))
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Name}» من نوع {account.Type} ولا يصلح لرصيد افتتاحي.");
                }
            }

            // =====================================================
            // منع تكرار نفس الحساب داخل القيد
            // =====================================================
            var duplicatedAccount =
                model.Lines
                    .GroupBy(
                        x => x.AccountID)
                    .Any(
                        g =>
                            g.Key > 0 &&
                            g.Count() > 1);

            if (duplicatedAccount)
            {
                ModelState.AddModelError(
                    "",
                    "لا يمكن تكرار نفس الحساب أكثر من مرة في الرصيد الافتتاحي.");
            }

            // =====================================================
            // إذا كان الحساب لديه رصيد افتتاحي سابق
            // =====================================================
            foreach (var account in accounts)
            {
                var alreadyHasOpening =
                    await _context.journalDetails
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.AccountID ==
                                account.AccountID
                                &&
                                x.JournalEntry != null
                                &&
                                x.JournalEntry.RefNo != null
                                &&
                                x.JournalEntry.RefNo.StartsWith(
                                    "OPEN-"));

                if (alreadyHasOpening)
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Code} - {account.Name}» لديه رصيد افتتاحي مسجل مسبقاً.");
                }
            }

            // =====================================================
            // أخطاء
            // =====================================================
            if (!ModelState.IsValid)
            {
                await LoadAccountsAsync();

                return View(model);
            }

            // =====================================================
            // إنشاء القيد
            // =====================================================
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                var now =
                    DateTime.Now;

                // -------------------------------------------------
                // مرجع الرصيد الافتتاحي
                // -------------------------------------------------
                var reference =
                    $"OPEN-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"
                        .Substring(
                            0,
                            20)
                        .ToUpperInvariant();

                var entry =
                    new JournalEntry
                    {
                        Date =
                            model.Date,

                        Description =
                            model.Description,

                        RefNo =
                            reference,

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    entry);

                await _context.SaveChangesAsync();

                // -------------------------------------------------
                // إضافة التفاصيل
                // -------------------------------------------------
                foreach (var line in model.Lines)
                {
                    var detail =
                        new JournalDetail
                        {
                            EntryID =
                                entry.EntryID,

                            AccountID =
                                line.AccountID,

                            Debit =
                                line.Nature == "Debit"
                                    ? line.Amount
                                    : 0m,

                            Credit =
                                line.Nature == "Credit"
                                    ? line.Amount
                                    : 0m
                        };

                    _context.journalDetails.Add(
                        detail);
                }

                await _context.SaveChangesAsync();

                // -------------------------------------------------
                // التأكد النهائي من توازن القيد من قاعدة البيانات
                // -------------------------------------------------
                var savedTotals =
                    await _context.journalDetails
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.EntryID ==
                                entry.EntryID)
                        .GroupBy(
                            x => x.EntryID)
                        .Select(
                            g => new
                            {
                                Debit =
                                    g.Sum(x => x.Debit),

                                Credit =
                                    g.Sum(x => x.Credit)
                            })
                        .FirstOrDefaultAsync();

                if (savedTotals == null ||
                    Math.Abs(
                        savedTotals.Debit -
                        savedTotals.Credit) > 0.005m)
                {
                    throw new InvalidOperationException(
                        "فشل التحقق من توازن الرصيد الافتتاحي.");
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"تم حفظ الرصيد الافتتاحي بنجاح. المرجع: {reference}";

                return RedirectToAction(
                    "Details",
                    "JournalEntries",
                    new
                    {
                        id =
                            entry.EntryID
                    });
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "حدث خطأ أثناء حفظ الرصيد الافتتاحي. لم يتم حفظ القيد.";

                await LoadAccountsAsync();

                return View(model);
            }
        }

        // =========================================================
        // تحميل الحسابات المناسبة
        // =========================================================
        private async Task LoadAccountsAsync()
        {
            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.IsActive &&
                            x.AllowPosting &&
                            (
                                x.Type == "Asset" ||
                                x.Type == "Liability" ||
                                x.Type == "Equity"
                            ))
                    .OrderBy(x => x.Code)
                    .ToListAsync();

            ViewBag.Accounts =
                accounts
                    .Select(
                        x =>
                            new SelectListItem
                            {
                                Value =
                                    x.AccountID.ToString(),

                                Text =
                                    $"{x.Code} - {x.Name}"
                            })
                    .ToList();
        }
    }
}
