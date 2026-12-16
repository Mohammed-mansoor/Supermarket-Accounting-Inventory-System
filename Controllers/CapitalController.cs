using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Collections.Generic;
using System.Security.Claims;

namespace Suppermaket.Controllers
{
    // ============================================================
    // Controller الخاص برأس المال والسحب الشخصي
    // ============================================================
    //[Authorize]
    public class CapitalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CapitalController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // عرض سجل عمليات رأس المال والسحب الشخصي
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var capitals = await _context.capitals
            .AsNoTracking()
            .Include(x => x.Account)
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CapitalID)
            .ToListAsync();

            return View(capitals);
        }

        // ============================================================
        // فتح شاشة إضافة رأس مال / سحب شخصي
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadAccountsAsync();

            var model = new Capital
            {
                Date = DateTime.Now
            };

            return View(model);
        }

        // ============================================================
        // تحميل حسابات الصندوق والبنك
        // 1110 = الصندوق
        // 1120 = البنك
        // ============================================================
        private async Task LoadAccountsAsync(string? type = null)
        {
            var accounts = new List<SelectListItem>();

            // لا نعرض الحسابات إلا بعد اختيار نوع العملية
            if (type == "إيداع" || type == "سحب")
            {
                accounts = await _context.chartOfAccounts
                .AsNoTracking()
                .Where(a =>
                a.AccountID == 1110 ||
                a.AccountID == 1120)
                .OrderBy(a => a.Code)
                .Select(a => new SelectListItem
                {
                    Value = a.AccountID.ToString(),
                    Text = $"{a.Code} - {a.Name}"
                })
                .ToListAsync();
            }

            ViewBag.Accounts = accounts;
        }

        // ============================================================
        // حساب الرصيد المحاسبي للحساب
        // الأصول والمصروفات = المدين - الدائن
        // الخصوم وحقوق الملكية والإيرادات = الدائن - المدين
        // ============================================================
        private async Task<decimal> GetAccountBalanceAsync(int accountId)
        {
            var account = await _context.chartOfAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AccountID == accountId);

            if (account == null)
                return 0m;

            var details = _context.journalDetails
            .AsNoTracking()
            .Where(x => x.AccountID == accountId);

            var totalDebit =
            await details.SumAsync(x => (decimal?)x.Debit) ?? 0m;

            var totalCredit =
            await details.SumAsync(x => (decimal?)x.Credit) ?? 0m;

            var type = account.Type?.ToLowerInvariant();

            if (type == "asset" || type == "expense")
                return totalDebit - totalCredit;

            return totalCredit - totalDebit;
        }

        // ============================================================
        // إرجاع الرصيد للحساب باستخدام AJAX
        // ============================================================
        [HttpGet]
        public async Task<JsonResult> GetAccountBalanceJson(int accountId)
        {
            if (accountId != 1110 && accountId != 1120)
                return Json(new { balance = 0m });

            var balance = await GetAccountBalanceAsync(accountId);

            return Json(new
            {
                balance = balance
            });
        }

        // ============================================================
        // إرجاع حسابات الصندوق والبنك حسب نوع العملية
        // ============================================================
        [HttpGet]
        public async Task<JsonResult> GetAccountsByType(string type)
        {
            if (type != "إيداع" && type != "سحب")
                return Json(new List<SelectListItem>());

            var accounts = await _context.chartOfAccounts
            .AsNoTracking()
            .Where(a =>
            a.AccountID == 1110 ||
            a.AccountID == 1120)
            .OrderBy(a => a.Code)
            .Select(a => new SelectListItem
            {
                Value = a.AccountID.ToString(),
                Text = $"{a.Code} - {a.Name}"
            })
            .ToListAsync();

            return Json(accounts);
        }

        // ============================================================
        // تنفيذ عملية رأس المال / السحب الشخصي
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Capital capital)
        {
            // --------------------------------------------------------
            // جلب المستخدم الحالي
            // --------------------------------------------------------
            var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["ErrorMessage"] =
                "❌ لا يوجد مستخدم مسجل دخول.";

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // --------------------------------------------------------
            // التحقق من نوع العملية
            // --------------------------------------------------------
            if (capital.Type != "إيداع" &&
            capital.Type != "سحب")
            {
                ModelState.AddModelError(
                "Type",
                "❌ نوع العملية غير صالح.");

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // --------------------------------------------------------
            // التحقق من المبلغ
            // --------------------------------------------------------
            if (capital.Amount <= 0)
            {
                ModelState.AddModelError(
                "Amount",
                "❌ يجب أن يكون المبلغ أكبر من صفر.");

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // --------------------------------------------------------
            // التحقق من الحساب
            // --------------------------------------------------------
            if (capital.AccountID != 1110 &&
            capital.AccountID != 1120)
            {
                ModelState.AddModelError(
                "AccountID",
                "❌ يجب اختيار الصندوق أو البنك فقط.");

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // --------------------------------------------------------
            // التحقق من باقي Model Validation
            // --------------------------------------------------------
            if (!ModelState.IsValid)
            {
                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // --------------------------------------------------------
            // جلب الحساب المحدد
            // --------------------------------------------------------
            var selectedAccount =
            await _context.chartOfAccounts
            .FirstOrDefaultAsync(x =>
            x.AccountID == capital.AccountID);

            if (selectedAccount == null)
            {
                ModelState.AddModelError(
                "AccountID",
                "❌ الحساب المحدد غير موجود.");

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }

            // ========================================================
            // بدء Transaction
            // ========================================================
            await using var transaction =
            await _context.Database.BeginTransactionAsync();

            try
            {
                // ----------------------------------------------------
                // التاريخ
                // ----------------------------------------------------
                if (capital.Date == default)
                    capital.Date = DateTime.Now;

                // ----------------------------------------------------
                // الرصيد المحاسبي الحالي
                // ----------------------------------------------------
                var accountBalance =
                await GetAccountBalanceAsync(
                capital.AccountID);

                // ----------------------------------------------------
                // البحث عن جلسة الكاش المفتوحة للمستخدم
                // لا نحتاجها إذا كان التعامل مع البنك
                // ----------------------------------------------------
                CashSession? cashSession = null;

                if (capital.AccountID == 1110)
                {
                    cashSession =
                    await _context.cashSessions
                    .FirstOrDefaultAsync(x =>
                    x.UserID == userId &&
                    x.CloseTime == null);

                    // الصندوق 1110 يتطلب جلسة مفتوحة
                    if (cashSession == null)
                    {
                        ModelState.AddModelError(
                        "AccountID",
                        "❌ لا توجد جلسة صندوق مفتوحة لهذا المستخدم.");

                        await transaction.RollbackAsync();

                        await LoadAccountsAsync(capital.Type);

                        return View(capital);
                    }
                }

                // ====================================================
                // السحب الشخصي
                // يجب التأكد من وجود رصيد كافٍ
                // ====================================================
                if (capital.Type == "سحب")
                {
                    // أولاً: التحقق محاسبياً
                    if (accountBalance < capital.Amount)
                    {
                        ModelState.AddModelError(
                        "",
                        $"❌ الرصيد المحاسبي غير كافٍ. الرصيد الحالي: {accountBalance:N2}.");

                        await transaction.RollbackAsync();

                        await LoadAccountsAsync(capital.Type);

                        return View(capital);
                    }

                    // ثانياً: إذا كان الحساب صندوقاً
                    // نتأكد من النقد الفعلي في جلسة الصندوق
                    if (capital.AccountID == 1110 &&
                    cashSession != null &&
                    cashSession.ClosingBalance < capital.Amount)
                    {
                        ModelState.AddModelError(
                        "",
                        $"❌ رصيد الصندوق الفعلي غير كافٍ. الرصيد الحالي: {cashSession.ClosingBalance:N2}.");

                        await transaction.RollbackAsync();

                        await LoadAccountsAsync(capital.Type);

                        return View(capital);
                    }
                }

                // ====================================================
                // إنشاء رقم مرجع فريد
                // ====================================================
                var refPrefix =
                capital.Type == "إيداع"
                ? "CAP"
                : "DRW";

                var refNo =
                $"{refPrefix}-{DateTime.Now:yyyyMMddHHmmssfff}";

                // ----------------------------------------------------
                // منع أي احتمال تكرار للمرجع
                // ----------------------------------------------------
                while (await _context.capitals.AnyAsync(
                x => x.RefNo == refNo))
                {
                    refNo =
                    $"{refPrefix}-{DateTime.Now:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}".Substring(0, 30);
                }

                // ====================================================
                // تعبئة بيانات رأس المال
                // ====================================================
                capital.RefNo = refNo;

                capital.CreatedBy = userId;

                capital.IsDeleted = false;

                // ====================================================
                // إنشاء القيد المحاسبي
                //
                // إيداع رأس مال:
                // من حـ/ الصندوق أو البنك
                // إلى حـ/ رأس المال 5100
                //
                // سحب شخصي:
                // من حـ/ المسحوبات الشخصية 5300
                // إلى حـ/ الصندوق أو البنك
                // ====================================================

                int debitAccountId;
                int creditAccountId;

                string journalDescription;

                if (capital.Type == "إيداع")
                {
                    // الأصل يزيد
                    debitAccountId = capital.AccountID;

                    // رأس المال يزيد
                    creditAccountId = 5100;

                    journalDescription =
                    $"إضافة رأس مال بواسطة {capital.OwnerName}";
                }
                else
                {
                    // المسحوبات الشخصية مدينة
                    debitAccountId = 5300;

                    // الصندوق أو البنك دائن
                    creditAccountId = capital.AccountID;

                    journalDescription =
                    $"سحب شخصي بواسطة {capital.OwnerName}";
                }

                // ====================================================
                // إنشاء رأس القيد
                // ====================================================
                var journalEntry = new JournalEntry
                {
                    Date = capital.Date,

                    RefNo = refNo,

                    Description = journalDescription,

                    CreatedBy = userId
                };

                _context.journalEntries.Add(journalEntry);

                await _context.SaveChangesAsync();

                // ====================================================
                // إنشاء طرفي القيد
                // ====================================================
                var debitDetail = new JournalDetail
                {
                    EntryID = journalEntry.EntryID,

                    AccountID = debitAccountId,

                    Debit = capital.Amount,

                    Credit = 0m
                };

                var creditDetail = new JournalDetail
                {
                    EntryID = journalEntry.EntryID,

                    AccountID = creditAccountId,

                    Debit = 0m,

                    Credit = capital.Amount
                };

                _context.journalDetails.AddRange(
                debitDetail,
                creditDetail);

                // ====================================================
                // إذا كان الحساب هو الصندوق
                // يتم تحديث جلسة الكاش
                // ====================================================
                if (capital.AccountID == 1110 &&
                cashSession != null)
                {
                    if (capital.Type == "إيداع")
                    {
                        // دخول مبلغ جديد للصندوق
                        cashSession.ClosingBalance +=
                        capital.Amount;
                    }
                    else
                    {
                        // خروج مبلغ من الصندوق
                        cashSession.ClosingBalance -=
                        capital.Amount;
                    }

                    // تحديث فرق الجلسة
                    cashSession.Difference =
                    cashSession.ClosingBalance -
                    cashSession.OpeningBalance;

                    // ------------------------------------------------
                    // تسجيل حركة الصندوق
                    // ------------------------------------------------
                    var cashTransaction =
                    new CashSessionTransaction
                    {
                        SessionID =
                    cashSession.SessionID,

                        UserID = userId,

                        Date = capital.Date,

                        OperationType =
                    capital.Type == "إيداع"
                    ? "CapitalContribution"
                    : "PersonalWithdrawal",

                        Reference = refNo,

                        Amount = capital.Amount,

                        IsIncoming =
                    capital.Type == "إيداع",

                        Notes =
                    capital.Notes ??
                    journalDescription
                    };

                    _context.CashSessionTransactions.Add(
                    cashTransaction);
                }

                // ====================================================
                // حفظ رأس المال مع القيد والجلسة
                // ====================================================
                _context.capitals.Add(capital);

                await _context.SaveChangesAsync();

                // ====================================================
                // تأكيد العملية بالكامل
                // ====================================================
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                capital.Type == "إيداع"
                ? "✅ تم تسجيل إضافة رأس المال والقيد المحاسبي والصندوق بنجاح."
                : "✅ تم تسجيل السحب الشخصي والقيد المحاسبي والصندوق بنجاح.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // ----------------------------------------------------
                // إلغاء كل التغييرات في حال حدوث خطأ
                // ----------------------------------------------------
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                "",
                $"❌ حدث خطأ أثناء حفظ العملية: {ex.Message}");

                await LoadAccountsAsync(capital.Type);

                return View(capital);
            }
        }
    }
}