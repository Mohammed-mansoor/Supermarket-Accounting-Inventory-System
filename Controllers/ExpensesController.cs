using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Security.Claims;

namespace Suppermaket.Controllers
{
    // ============================================================
    // إدارة المصروفات
    // ============================================================
   // [Authorize]
    public class ExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExpensesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // عرض المصروفات
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var expenses = await _context.Expense
            .AsNoTracking()
            .Include(x => x.User)
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.ExpenseID)
            .ToListAsync();

            return View(expenses);
        }

        // ============================================================
        // فتح شاشة إضافة مصروف
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCashSessionInfoAsync();

            return View(new ExpenseVM());
        }

        // ============================================================
        // حفظ المصروف
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExpenseVM model)
        {
            // --------------------------------------------------------
            // جلب المستخدم الحالي
            // --------------------------------------------------------
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                ModelState.AddModelError(
                "",
                "لا يوجد مستخدم مسجل دخول.");

                await LoadCashSessionInfoAsync();

                return View(model);
            }

            // --------------------------------------------------------
            // التحقق من البيانات الأساسية
            // --------------------------------------------------------
            if (string.IsNullOrWhiteSpace(model.ExpenseType))
            {
                ModelState.AddModelError(
                "ExpenseType",
                "الرجاء اختيار نوع المصروف.");
            }

            if (model.Amount <= 0)
            {
                ModelState.AddModelError(
                "Amount",
                "يجب أن يكون المبلغ أكبر من صفر.");
            }

            // --------------------------------------------------------
            // تحديد الحساب المحاسبي حسب نوع المصروف
            // --------------------------------------------------------
            int expenseAccountId;
            string expenseAccountName;

            switch (model.ExpenseType)
            {
                case "Rent":
                    expenseAccountId = 7110;
                    expenseAccountName = "إيجار";
                    break;

                case "Salary":
                    expenseAccountId = 7120;
                    expenseAccountName = "رواتب وأجور";
                    break;

                case "Electricity":
                    expenseAccountId = 7130;
                    expenseAccountName = "كهرباء ومياه";
                    break;

                case "Marketing":
                    expenseAccountId = 7140;
                    expenseAccountName = "إعلانات وتسويق";
                    break;

                case "Maintenance":
                    expenseAccountId = 7150;
                    expenseAccountName = "مصروف صيانة";
                    break;

                case "Other":
                    expenseAccountId = 7200;
                    expenseAccountName = "مصروفات أخرى";
                    break;

                default:
                    expenseAccountId = 0;
                    expenseAccountName = "";
                    ModelState.AddModelError(
                    "ExpenseType",
                    "نوع المصروف غير صالح.");
                    break;
            }

            // --------------------------------------------------------
            // إذا كانت بيانات النموذج غير صحيحة
            // --------------------------------------------------------
            if (!ModelState.IsValid)
            {
                await LoadCashSessionInfoAsync();

                return View(model);
            }

            // ========================================================
            // بدء Transaction
            // ========================================================
            await using var transaction =
            await _context.Database.BeginTransactionAsync();

            try
            {
                // ----------------------------------------------------
                // وقت العملية
                // التاريخ يأتي من السيرفر وليس من المستخدم
                // ----------------------------------------------------
                var operationDate = DateTime.Now;

                // ----------------------------------------------------
                // البحث عن جلسة الصندوق الخاصة بالمستخدم الحالي فقط
                // ----------------------------------------------------
                var session = await _context.cashSessions
                .FirstOrDefaultAsync(x =>
                x.UserID == userId &&
                x.CloseTime == null);

                if (session == null)
                {
                    ModelState.AddModelError(
                    "",
                    "لا توجد جلسة صندوق مفتوحة لهذا المستخدم. افتح جلسة الصندوق أولاً.");

                    await transaction.RollbackAsync();

                    await LoadCashSessionInfoAsync();

                    return View(model);
                }

                // ----------------------------------------------------
                // التحقق من الرصيد الفعلي للصندوق
                // ----------------------------------------------------
                if (session.ClosingBalance < model.Amount)
                {
                    ModelState.AddModelError(
                    "",
                    $"رصيد الصندوق غير كافٍ. الرصيد الحالي: {session.ClosingBalance:N2}.");

                    await transaction.RollbackAsync();

                    await LoadCashSessionInfoAsync();

                    return View(model);
                }

                // ----------------------------------------------------
                // التأكد من وجود الحساب المحاسبي
                // ----------------------------------------------------
                var expenseAccountExists =
                await _context.chartOfAccounts.AnyAsync(
                x => x.AccountID == expenseAccountId);

                if (!expenseAccountExists)
                {
                    ModelState.AddModelError(
                    "",
                    $"حساب المصروف {expenseAccountId} غير موجود في شجرة الحسابات.");

                    await transaction.RollbackAsync();

                    await LoadCashSessionInfoAsync();

                    return View(model);
                }

                // ----------------------------------------------------
                // إنشاء رقم مرجع فريد للمصروف
                // ----------------------------------------------------
                var uniquePart =
                Guid.NewGuid().ToString("N")[..8];

                var expenseNo =
                $"EXP-{operationDate:yyyyMMddHHmmssfff}-{uniquePart}";

                // ----------------------------------------------------
                // الوصف
                // إذا لم يكتب المستخدم وصفاً، نضع وصفاً تلقائياً
                // ----------------------------------------------------
                var description =
                string.IsNullOrWhiteSpace(model.Description)
                ? $"مصروف {expenseAccountName}"
                : model.Description.Trim();

                // ====================================================
                // إنشاء سجل المصروف
                // ====================================================
                var expense = new Expense
                {
                    ExpenseNo = expenseNo,

                    Date = operationDate,

                    ExpenseType = model.ExpenseType!,

                    Amount = model.Amount,

                    Description = description,

                    UserID = userId
                };

                _context.Expense.Add(expense);

                // ====================================================
                // خصم المبلغ من جلسة الصندوق
                // ====================================================
                session.ClosingBalance -= model.Amount;

                session.Difference =
                session.ClosingBalance -
                session.OpeningBalance;

                // ====================================================
                // إنشاء حركة صندوق
                // ====================================================
                var cashTransaction =
                new CashSessionTransaction
                {
                    SessionID = session.SessionID,

                    UserID = userId,

                    Date = operationDate,

                    OperationType = "Expense",

                    // مهم جداً:
                    // هذا هو سبب الخطأ السابق
                    Reference = expenseNo,

                    Amount = model.Amount,

                    IsIncoming = false,

                    Notes = description
                };

                _context.CashSessionTransactions.Add(
                cashTransaction);

                // ====================================================
                // إنشاء رأس القيد المحاسبي
                //
                // مثال إيجار 5000:
                //
                // من حـ/ 7110 الإيجار 5000
                // إلى حـ/ 1110 الصندوق 5000
                // ====================================================
                var journalEntry =
                new JournalEntry
                {
                    Date = operationDate,

                    RefNo = expenseNo,

                    Description =
                $"مصروف {expenseAccountName}",

                    CreatedBy = userId
                };

                _context.journalEntries.Add(journalEntry);

                // ====================================================
                // حفظ السجل ورأس القيد
                // للحصول على EntryID
                // ====================================================
                await _context.SaveChangesAsync();

                // ====================================================
                // الطرف المدين
                // حساب المصروف
                // ====================================================
                var debitDetail =
                new JournalDetail
                {
                    EntryID = journalEntry.EntryID,

                    AccountID = expenseAccountId,

                    Debit = model.Amount,

                    Credit = 0m
                };

                // ====================================================
                // الطرف الدائن
                // الصندوق
                // ====================================================
                var creditDetail =
                new JournalDetail
                {
                    EntryID = journalEntry.EntryID,

                    AccountID = 1110,

                    Debit = 0m,

                    Credit = model.Amount
                };

                _context.journalDetails.AddRange(
                debitDetail,
                creditDetail);

                // ====================================================
                // حفظ القيد بالكامل
                // ====================================================
                await _context.SaveChangesAsync();

                // ====================================================
                // تأكيد العملية بالكامل
                // ====================================================
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                $"تم تسجيل مصروف {expenseAccountName} بمبلغ {model.Amount:N2} بنجاح.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // ----------------------------------------------------
                // إلغاء العملية بالكامل عند حدوث أي خطأ
                // ----------------------------------------------------
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                "",
                $"حدث خطأ أثناء حفظ المصروف: {ex.Message}");

                await LoadCashSessionInfoAsync();

                return View(model);
            }
        }

        // ============================================================
        // تحميل معلومات جلسة الصندوق للعرض
        // بدون AJAX
        // ============================================================
        private async Task LoadCashSessionInfoAsync()
        {
            var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                ViewBag.CashSessionOpen = false;
                ViewBag.CashBalance = 0m;
                return;
            }

            var session = await _context.cashSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
            x.UserID == userId &&
            x.CloseTime == null);

            ViewBag.CashSessionOpen =
            session != null;

            ViewBag.CashBalance =
            session?.ClosingBalance ?? 0m;
        }
    }
}