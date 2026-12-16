using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModels;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إنشاء القيود اليدوية.
    /// القيد يحفظ كرأس قيد + تفاصيل ضمن Transaction واحدة.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class ManualJournalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ManualJournalController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // إنشاء قيد - GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model =
                new ManualJournalEntryViewModel
                {
                    Date = DateTime.Now,
                    Lines =
                        new List<ManualJournalLineViewModel>
                        {
                            new(),
                            new()
                        }
                };

            await LoadAccountsAsync();

            return View(model);
        }

        // =========================================================
        // إنشاء قيد - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ManualJournalEntryViewModel model)
        {
            // =====================================================
            // 1) المستخدم الحالي
            // =====================================================

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            // =====================================================
            // 2) تنظيف البيان
            // =====================================================

            model.Description =
                model.Description?.Trim()
                ?? string.Empty;

            // =====================================================
            // 3) التاريخ
            // =====================================================

            model.Date =
                model.Date == default
                    ? DateTime.Now
                    : model.Date;

            // =====================================================
            // 4) التأكد من وجود السطور
            // =====================================================

            model.Lines ??=
                new List<ManualJournalLineViewModel>();

            // إزالة السطور الفارغة
            model.Lines =
                model.Lines
                    .Where(
                        x =>
                            x.AccountID > 0 ||
                            x.Debit > 0 ||
                            x.Credit > 0)
                    .ToList();

            if (model.Lines.Count < 2)
            {
                ModelState.AddModelError(
                    "",
                    "يجب أن يحتوي القيد على سطرين محاسبيين على الأقل.");
            }

            // =====================================================
            // 5) التحقق من السطور
            // =====================================================

            foreach (var line in model.Lines)
            {
                if (line.AccountID <= 0)
                {
                    ModelState.AddModelError(
                        "",
                        "يوجد سطر لم يتم اختيار حساب له.");
                }

                if (line.Debit < 0 ||
                    line.Credit < 0)
                {
                    ModelState.AddModelError(
                        "",
                        "لا يسمح بالمبالغ السالبة.");
                }

                if (line.Debit > 0 &&
                    line.Credit > 0)
                {
                    ModelState.AddModelError(
                        "",
                        "لا يمكن أن يكون السطر نفسه مديناً ودائناً في نفس الوقت.");
                }

                if (line.Debit == 0 &&
                    line.Credit == 0)
                {
                    ModelState.AddModelError(
                        "",
                        "كل سطر يجب أن يحتوي مبلغاً مديناً أو دائناً.");
                }
            }

            // =====================================================
            // 6) الإجماليات
            // =====================================================

            var totalDebit =
                model.Lines.Sum(
                    x => x.Debit);

            var totalCredit =
                model.Lines.Sum(
                    x => x.Credit);

            var difference =
                Math.Round(
                    totalDebit - totalCredit,
                    2);

            if (totalDebit <= 0 ||
                totalCredit <= 0)
            {
                ModelState.AddModelError(
                    "",
                    "يجب أن يحتوي القيد على مبالغ في الطرفين.");
            }

            if (Math.Abs(difference) > 0.005m)
            {
                ModelState.AddModelError(
                    "",
                    $"القيد غير متزن. الفرق الحالي {Math.Abs(difference):N2}.");
            }

            // =====================================================
            // 7) التحقق من الفترة المحاسبية
            //
            // إذا كانت هناك فترات معرفة، يجب أن يقع التاريخ
            // داخل فترة مفتوحة.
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
                        "تاريخ القيد لا يقع داخل فترة محاسبية معرفة.");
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
                        "لا يمكن إضافة قيد داخل فترة محاسبية مغلقة.");
                }
            }

            // =====================================================
            // 8) حسابات القيد
            // =====================================================

            var accountIds =
                model.Lines
                    .Select(
                        x => x.AccountID)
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

            if (accounts.Count != accountIds.Count)
            {
                ModelState.AddModelError(
                    "",
                    "يوجد حساب واحد أو أكثر غير موجود.");
            }

            foreach (var line in model.Lines)
            {
                var account =
                    accounts.FirstOrDefault(
                        x =>
                            x.AccountID ==
                            line.AccountID);

                if (account == null)
                    continue;

                if (!account.IsActive)
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Name}» معطل ولا يمكن استخدامه.");
                }

                if (!account.AllowPosting)
                {
                    ModelState.AddModelError(
                        "",
                        $"الحساب «{account.Name}» حساب تجميعي ولا يسمح بالترحيل المباشر.");
                }
            }

            // =====================================================
            // إذا كان هناك خطأ
            // =====================================================

            if (!ModelState.IsValid)
            {
                await LoadAccountsAsync();

                return View(model);
            }

            // =====================================================
            // 9) إنشاء القيد ضمن Transaction
            // =====================================================

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var now =
                    DateTime.Now;

                // مرجع فريد للقيد اليدوي
                var refNo =
                    $"JV-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"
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
                            refNo,

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    entry);

                await _context.SaveChangesAsync();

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
                                line.Debit,

                            Credit =
                                line.Credit
                        };

                    _context.journalDetails.Add(
                        detail);
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"تم حفظ القيد اليدوي {refNo} بنجاح.";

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
                    "حدث خطأ أثناء حفظ القيد. لم يتم حفظ أي جزء من العملية.";

                await LoadAccountsAsync();

                return View(model);
            }
        }

        // =========================================================
        // تحميل الحسابات القابلة للترحيل
        // =========================================================
        private async Task LoadAccountsAsync()
        {
            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.IsActive &&
                            x.AllowPosting)
                    .OrderBy(
                        x => x.Code)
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