
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Security.Claims;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModels;

namespace Suppermaket.Controllers
{
    // ============================================================
    // إدارة سندات القبض والصرف وكشوف حساب العملاء والموردين
    // ============================================================
   // [Authorize(Roles = "Admin,SystemManager,Accountant,Cashier")]
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PaymentsController> _logger;
        private readonly IAuditService _audit;

        public PaymentsController(
            ApplicationDbContext context,
            ILogger<PaymentsController> logger,
            IAuditService audit)
        {
            _context = context;
            _logger = logger;
            _audit = audit;
        }

        // ============================================================
        // المستخدم الحالي
        // ============================================================
        private string? CurrentUserId
        {
            get
            {
                return User.FindFirstValue(
                    ClaimTypes.NameIdentifier);
            }
        }

        // ============================================================
        // حساب المتبقي على فاتورة البيع
        // ============================================================
        private async Task<decimal> GetSaleRemainingAmountAsync(
            int saleId)
        {
            var sale =
                await _context.sales
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.SaleID == saleId);

            if (sale == null)
                return 0m;

            var allocated =
                await _context.paymentAllocations
                    .AsNoTracking()
                    .Where(x =>
                        x.InvoiceType == "Sale" &&
                        x.InvoiceID == saleId)
                    .SumAsync(
                        x => (decimal?)x.AllocatedAmount)
                    ?? 0m;

            return Math.Max(
                0m,
                sale.TotalAmount - allocated);
        }

        // ============================================================
        // حساب المتبقي على فاتورة الشراء
        // ============================================================
        private async Task<decimal> GetPurchaseRemainingAmountAsync(
            int purchaseId)
        {
            var purchase =
                await _context.purchases
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.PurchaseID == purchaseId);

            if (purchase == null)
                return 0m;

            var allocated =
                await _context.paymentAllocations
                    .AsNoTracking()
                    .Where(x =>
                        x.InvoiceType == "Purchase" &&
                        x.InvoiceID == purchaseId)
                    .SumAsync(
                        x => (decimal?)x.AllocatedAmount)
                    ?? 0m;

            return Math.Max(
                0m,
                purchase.TotalAmount - allocated);
        }

        // ============================================================
        // تحديث حالة فاتورة البيع
        // ============================================================
        private async Task UpdateSaleStatusAsync(
            Sale sale)
        {
            var allocated =
                await _context.paymentAllocations
                    .Where(x =>
                        x.InvoiceType == "Sale" &&
                        x.InvoiceID == sale.SaleID)
                    .SumAsync(
                        x => (decimal?)x.AllocatedAmount)
                    ?? 0m;

            if (allocated <= 0)
                sale.Status = "Pending";
            else if (allocated >= sale.TotalAmount)
                sale.Status = "Paid";
            else
                sale.Status = "Partial";
        }

        // ============================================================
        // تحديث حالة فاتورة الشراء
        // ============================================================
        private async Task UpdatePurchaseStatusAsync(
            Purchase purchase)
        {
            var allocated =
                await _context.paymentAllocations
                    .Where(x =>
                        x.InvoiceType == "Purchase" &&
                        x.InvoiceID == purchase.PurchaseID)
                    .SumAsync(
                        x => (decimal?)x.AllocatedAmount)
                    ?? 0m;

            if (allocated <= 0)
                purchase.Status = "Pending";
            else if (allocated >= purchase.TotalAmount)
                purchase.Status = "Paid";
            else
                purchase.Status = "Partial";
        }

        // ============================================================
        // رقم مرجع فريد
        // ============================================================
        private async Task<string> CreateReferenceAsync(
            string prefix)
        {
            string reference;

            do
            {
                reference =
                    $"{prefix}-{DateTime.Now:yyyyMMddHHmmssfff}-{Guid.NewGuid():N[..8]}";

            }
            while (await _context.payments
                .AnyAsync(x => x.PaymentID > 0 &&
                               false));

            // لا نعتمد على PaymentID قبل SaveChanges
            // المرجع يحتوي Guid لذلك احتمالية التكرار شبه معدومة.
            return reference;
        }

        // ============================================================
        // الصفحة الرئيسية للمدفوعات
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var payments =
                await _context.payments
                    .AsNoTracking()
                    .Include(x => x.User)
                    .Include(x => x.PaymentAllocations)
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.PaymentID)
                    .ToListAsync();

            // --------------------------------------------------------
            // جمع معرفات فواتير البيع
            // --------------------------------------------------------
            var saleIds =
                payments
                    .SelectMany(x => x.PaymentAllocations)
                    .Where(x => x.InvoiceType == "Sale")
                    .Select(x => x.InvoiceID)
                    .Distinct()
                    .ToList();

            // --------------------------------------------------------
            // جمع معرفات فواتير الشراء
            // --------------------------------------------------------
            var purchaseIds =
                payments
                    .SelectMany(x => x.PaymentAllocations)
                    .Where(x => x.InvoiceType == "Purchase")
                    .Select(x => x.InvoiceID)
                    .Distinct()
                    .ToList();

            var sales =
                await _context.sales
                    .AsNoTracking()
                    .Include(x => x.Customer)
                    .Where(x => saleIds.Contains(x.SaleID))
                    .ToDictionaryAsync(
                        x => x.SaleID);

            var purchases =
                await _context.purchases
                    .AsNoTracking()
                    .Include(x => x.Supplier)
                    .Where(x => purchaseIds.Contains(x.PurchaseID))
                    .ToDictionaryAsync(
                        x => x.PurchaseID);

            var rows =
                new List<PaymentListItemViewModel>();

            foreach (var payment in payments)
            {
                var allocation =
                    payment.PaymentAllocations
                        .FirstOrDefault();

                decimal invoiceTotal = 0m;
                decimal allocatedAmount =
                    payment.PaymentAllocations
                        .Sum(x => x.AllocatedAmount);

                int? invoiceId = null;
                string invoiceRefNo = string.Empty;
                string payerPayee =
                    payment.PayerPayee ?? string.Empty;

                if (allocation != null)
                {
                    invoiceId =
                        allocation.InvoiceID;

                    if (allocation.InvoiceType ==
                        "Sale" &&
                        sales.TryGetValue(
                            allocation.InvoiceID,
                            out var sale))
                    {
                        invoiceTotal =
                            sale.TotalAmount;

                        invoiceRefNo =
                            sale.Salecode;

                        payerPayee =
                            sale.Customer?.Name
                            ?? payerPayee;
                    }
                    else if (
                        allocation.InvoiceType ==
                        "Purchase" &&
                        purchases.TryGetValue(
                            allocation.InvoiceID,
                            out var purchase))
                    {
                        invoiceTotal =
                            purchase.TotalAmount;

                        invoiceRefNo =
                            purchase.Purchasecode;

                        payerPayee =
                            purchase.Supplier?.Name
                            ?? payerPayee;
                    }
                }

                var remaining =
                    invoiceTotal > 0
                        ? Math.Max(
                            0m,
                            invoiceTotal -
                            allocatedAmount)
                        : 0m;

                string status;

                if (invoiceTotal <= 0)
                {
                    status = "غير مرتبط";
                }
                else if (remaining <= 0)
                {
                    status = "مسدد";
                }
                else if (allocatedAmount > 0)
                {
                    status = "مسدد جزئياً";
                }
                else
                {
                    status = "غير مسدد";
                }

                var row =
                    new PaymentListItemViewModel
                    {
                        PaymentID =
                            payment.PaymentID,

                        RefNo =
                            allocation?.InvoiceType ==
                                "Sale"
                                ? $"RCP-{payment.PaymentID}"
                                : allocation?.InvoiceType ==
                                    "Purchase"
                                    ? $"PAY-{payment.PaymentID}"
                                    : $"PAY-{payment.PaymentID}",

                        Date =
                            payment.Date,

                        Type =
                            payment.Type,

                        TypeName =
                            payment.Type ==
                                "Incoming"
                                ? "سند قبض"
                                : "سند صرف",

                        Method =
                            payment.Method ?? "-",

                        PayerPayee =
                            payerPayee,

                        Amount =
                            payment.Amount,

                        InvoiceType =
                            allocation?.InvoiceType
                            ?? "-",

                        InvoiceID =
                            invoiceId,

                        InvoiceRefNo =
                            invoiceRefNo,

                        InvoiceTotal =
                            invoiceTotal,

                        AllocatedAmount =
                            allocatedAmount,

                        RemainingAmount =
                            remaining,

                        Status =
                            status,

                        UserName =
                            payment.User?.UserName
                            ?? "-"
                    };

                rows.Add(row);
            }

            // --------------------------------------------------------
            // البحث
            // --------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(search))
            {
                search =
                    search.Trim();

                rows =
                    rows.Where(x =>
                        x.RefNo.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||

                        x.TypeName.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||

                        x.PayerPayee.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||

                        x.InvoiceRefNo.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||

                        x.Status.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||

                        x.Method.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // --------------------------------------------------------
            // الفواتير الآجلة غير المسددة
            // --------------------------------------------------------

            var creditSales =
                await _context.sales
                    .AsNoTracking()
                    .Where(x =>
                        x.PaymentType == "Credit" &&
                        x.Status != "Paid")
                    .ToListAsync();

            var creditPurchases =
                await _context.purchases
                    .AsNoTracking()
                    .Where(x =>
                        x.Status != "Paid")
                    .ToListAsync();

            decimal openSales =
                0m;

            foreach (var sale in creditSales)
            {
                openSales +=
                    await GetSaleRemainingAmountAsync(
                        sale.SaleID);
            }

            decimal openPurchases =
                0m;

            foreach (var purchase in creditPurchases)
            {
                openPurchases +=
                    await GetPurchaseRemainingAmountAsync(
                        purchase.PurchaseID);
            }

            // --------------------------------------------------------
            // تقسيم القوائم
            // --------------------------------------------------------

            var model =
                new PaymentIndexViewModel
                {
                    Search = search,

                    AllVouchers =
                        rows,

                    SettledVouchers =
                        rows.Where(x =>
                            x.Status == "مسدد")
                        .ToList(),

                    UnsettledVouchers =
                        rows.Where(x =>
                            x.Status == "مسدد جزئياً" ||
                            x.Status == "غير مسدد")
                        .ToList(),

                    Receipts =
                        rows.Where(x =>
                            x.Type == "Incoming")
                        .ToList(),

                    Payments =
                        rows.Where(x =>
                            x.Type == "Outgoing")
                        .ToList(),

                    TotalReceipts =
                        rows.Where(x =>
                            x.Type == "Incoming")
                        .Sum(x => x.Amount),

                    TotalPayments =
                        rows.Where(x =>
                            x.Type == "Outgoing")
                        .Sum(x => x.Amount),

                    OpenInvoicesCount =
                        creditSales.Count +
                        creditPurchases.Count,

                    OpenInvoicesAmount =
                        openSales +
                        openPurchases
                };

            return View(model);
        }

        // ============================================================
        // سند قبض - GET
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Receipt(string? saleCode)
        {
            var model = new ReceiptVoucherViewModel
            {
                SaleCode = saleCode,
                Method = "Cash"
            };

            if (string.IsNullOrWhiteSpace(saleCode))
                return View(model);

            saleCode = saleCode.Trim();

            var sale = await _context.sales
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Salecode == saleCode);

            if (sale == null)
            {
                ModelState.AddModelError("", "لم يتم العثور على فاتورة البيع بهذا الرقم.");
                return View(model);
            }

            var paidAmount = await _context.paymentAllocations
                .Where(x =>
                    x.InvoiceType == "Sale" &&
                    x.InvoiceID == sale.SaleID)
                .Select(x => (decimal?)x.AllocatedAmount)
                .SumAsync() ?? 0m;

            var remainingAmount = sale.TotalAmount - paidAmount;

            if (remainingAmount <= 0)
            {
                ModelState.AddModelError("", "هذه الفاتورة مسددة بالكامل.");
                return View(model);
            }

            var customerName = sale.CustomerID.HasValue
                ? await _context.customers
                    .Where(x => x.CustomerID == sale.CustomerID.Value)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync()
                : "عميل";

            model.SaleID = sale.SaleID;
            model.SaleCode = sale.Salecode;
            model.CustomerName = customerName ?? "عميل";
            model.InvoiceTotal = sale.TotalAmount;
            model.PaidAmount = paidAmount;
            model.RemainingAmount = remainingAmount;

            return View(model);
        }

        // ============================================================
        // سند قبض - POST
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receipt(
            ReceiptVoucherViewModel model)
        {
            var userId =
                CurrentUserId;

            if (string.IsNullOrWhiteSpace(userId))
            {
                ModelState.AddModelError(
                    "",
                    "❌ يجب تسجيل الدخول أولاً.");

                return View(model);
            }

            if (model.Amount <= 0)
            {
                ModelState.AddModelError(
                    "Amount",
                    "❌ يجب أن يكون مبلغ السند أكبر من صفر.");

                await ReloadReceiptInfoAsync(model);

                return View(model);
            }

            var sale =
                await _context.sales
                    .Include(x => x.Customer)
                    .FirstOrDefaultAsync(
                        x =>
                            x.SaleID ==
                            model.SaleID);

            if (sale == null)
                return NotFound();

            var remaining =
                await GetSaleRemainingAmountAsync(
                    model.SaleID);

            if (remaining <= 0)
            {
                ModelState.AddModelError(
                    "",
                    "❌ الفاتورة مسددة بالكامل.");

                await ReloadReceiptInfoAsync(model);

                return View(model);
            }

            if (model.Amount > remaining)
            {
                ModelState.AddModelError(
                    "Amount",
                    $"❌ المتبقي على الفاتورة فقط {remaining:N2}.");

                await ReloadReceiptInfoAsync(model);

                return View(model);
            }

            // ========================================================
            // جلسة الصندوق للمستخدم الحالي
            // ========================================================
            var session =
                await _context.cashSessions
                    .FirstOrDefaultAsync(
                        x =>
                            x.UserID == userId &&
                            x.CloseTime == null);

            if (session == null)
            {
                ModelState.AddModelError(
                    "",
                    "❌ لا توجد جلسة صندوق مفتوحة للمستخدم الحالي.");

                await ReloadReceiptInfoAsync(model);

                return View(model);
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                var now =
                    DateTime.Now;

                // ----------------------------------------------------
                // Payment
                // ----------------------------------------------------
                var payment =
                    new Payment
                    {
                        Type =
                            "Incoming",

                        Method =
                            string.IsNullOrWhiteSpace(
                                model.Method)
                                ? "Cash"
                                : model.Method,

                        Date =
                            now,

                        Amount =
                            model.Amount,

                        PayerPayee =
                            sale.Customer?.Name
                            ?? "عميل",

                        UserID =
                            userId
                    };

                _context.payments.Add(
                    payment);

                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // التوزيع
                // ----------------------------------------------------
                var allocation =
                    new PaymentAllocation
                    {
                        PaymentID =
                            payment.PaymentID,

                        InvoiceType =
                            "Sale",

                        InvoiceID =
                            sale.SaleID,

                        AllocatedAmount =
                            model.Amount
                    };

                _context.paymentAllocations.Add(
                    allocation);

                // ----------------------------------------------------
                // الصندوق
                // ----------------------------------------------------
                session.ClosingBalance +=
                    model.Amount;

                session.Difference =
                    session.ClosingBalance -
                    session.OpeningBalance;

                // ----------------------------------------------------
                // حركة الصندوق
                // Reference مطلوب في قاعدة البيانات
                // ----------------------------------------------------
                var reference =
                    $"RCP-{payment.PaymentID}";

                var cashTransaction =
                    new CashSessionTransaction
                    {
                        SessionID =
                            session.SessionID,

                        UserID =
                            userId,

                        Date =
                            now,

                        OperationType =
                            "CashReceipt",

                        Reference =
                            reference,

                        Amount =
                            model.Amount,

                        IsIncoming =
                            true,

                        Notes =
                            $"سند قبض من العميل {sale.Customer?.Name ?? "عميل"} للفاتورة {sale.Salecode}"
                    };

                _context.CashSessionTransactions.Add(
                    cashTransaction);

                // ----------------------------------------------------
                // قاعدة الترحيل
                // ----------------------------------------------------
                var rule =
                    await _context.postingRules
                        .FirstOrDefaultAsync(
                            x =>
                                x.Operation ==
                                "CashReceipt");

                if (rule == null)
                {
                    throw new InvalidOperationException(
                        "قاعدة الترحيل CashReceipt غير موجودة.");
                }

                // ----------------------------------------------------
                // القيد
                // ----------------------------------------------------
                var entry =
                    new JournalEntry
                    {
                        Date =
                            now,

                        RefNo =
                            reference,

                        Description =
                            $"سند قبض من العميل {sale.Customer?.Name ?? "عميل"}",

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    entry);

                await _context.SaveChangesAsync();

                _context.journalDetails.AddRange(

                    new JournalDetail
                    {
                        EntryID =
                            entry.EntryID,

                        AccountID =
                            rule.DebitAccountID,

                        Debit =
                            model.Amount,

                        Credit =
                            0m
                    },

                    new JournalDetail
                    {
                        EntryID =
                            entry.EntryID,

                        AccountID =
                            rule.CreditAccountID,

                        Debit =
                            0m,

                        Credit =
                            model.Amount
                    }
                );

                // ----------------------------------------------------
                // تحديث حالة الفاتورة
                // ----------------------------------------------------
                await UpdateSaleStatusAsync(
                    sale);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                await SafeAuditAsync(
                    "إضافة سند قبض",
                    $"تم تسجيل سند قبض {reference} بقيمة {model.Amount:N2} للفاتورة {sale.Salecode}",
                    "Payment",
                    payment.PaymentID.ToString());

                TempData["SuccessMessage"] =
                    $"✅ تم تسجيل سند القبض {reference} بقيمة {model.Amount:N2} بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(
                    ex,
                    "خطأ أثناء إنشاء سند قبض");

                ModelState.AddModelError(
                    "",
                    $"❌ فشل حفظ سند القبض: {ex.Message}");

                await ReloadReceiptInfoAsync(model);

                return View(model);
            }
        }

        // ============================================================
        // سند صرف - GET
        // ============================================================
        //https://localhost:7187/payments/Payment?purchaseId=9 

        [HttpGet]
        public async Task<IActionResult> Payment(string? purchaseCode)
        {
            var model = new PaymentVoucherViewModel
            {
                PurchaseCode = purchaseCode,
                Method = "Cash"
            };

            if (string.IsNullOrWhiteSpace(purchaseCode))
                return View(model);

            purchaseCode = purchaseCode.Trim();

            var purchase = await _context.purchases
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Purchasecode == purchaseCode);

            if (purchase == null)
            {
                ModelState.AddModelError("", "لم يتم العثور على فاتورة الشراء بهذا الرقم.");
                return View(model);
            }

            var paidAmount = await _context.paymentAllocations
                .Where(x =>
                    x.InvoiceType == "Purchase" &&
                    x.InvoiceID == purchase.PurchaseID)
                .Select(x => (decimal?)x.AllocatedAmount)
                .SumAsync() ?? 0m;

            var remainingAmount = purchase.TotalAmount - paidAmount;

            if (remainingAmount <= 0)
            {
                ModelState.AddModelError("", "هذه الفاتورة مسددة بالكامل.");
                return View(model);
            }

            var supplierName = await _context.suppliers
                .Where(x => x.SupplierID == purchase.SupplierID)
                .Select(x => x.Name)
                .FirstOrDefaultAsync();

            model.PurchaseID = purchase.PurchaseID;
            model.PurchaseCode = purchase.Purchasecode;
            model.SupplierName = supplierName ?? "مورد";
            model.InvoiceTotal = purchase.TotalAmount;
            model.PaidAmount = paidAmount;
            model.RemainingAmount = remainingAmount;

            return View(model);
        }


        // ============================================================
        // سند صرف - POST
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payment(
            PaymentVoucherViewModel model)
        {
            var userId =
                CurrentUserId;

            if (string.IsNullOrWhiteSpace(userId))
            {
                ModelState.AddModelError(
                    "",
                    "❌ يجب تسجيل الدخول أولاً.");

                return View(model);
            }

            if (model.Amount <= 0)
            {
                ModelState.AddModelError(
                    "Amount",
                    "❌ يجب أن يكون مبلغ السند أكبر من صفر.");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }

            var purchase =
                await _context.purchases
                    .Include(x => x.Supplier)
                    .FirstOrDefaultAsync(
                        x =>
                            x.PurchaseID ==
                            model.PurchaseID);

            if (purchase == null)
                return NotFound();

            var remaining =
                await GetPurchaseRemainingAmountAsync(
                    model.PurchaseID);

            if (remaining <= 0)
            {
                ModelState.AddModelError(
                    "",
                    "❌ الفاتورة مسددة بالكامل.");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }

            if (model.Amount > remaining)
            {
                ModelState.AddModelError(
                    "Amount",
                    $"❌ المتبقي على الفاتورة فقط {remaining:N2}.");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }

            // ========================================================
            // جلسة الصندوق للمستخدم الحالي
            // ========================================================
            var session =
                await _context.cashSessions
                    .FirstOrDefaultAsync(
                        x =>
                            x.UserID == userId &&
                            x.CloseTime == null);

            if (session == null)
            {
                ModelState.AddModelError(
                    "",
                    "❌ لا توجد جلسة صندوق مفتوحة للمستخدم الحالي.");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }

            // ========================================================
            // التأكد من وجود نقد فعلي كافٍ
            // ========================================================
            if (session.ClosingBalance <
                model.Amount)
            {
                ModelState.AddModelError(
                    "",
                    $"❌ رصيد الصندوق غير كافٍ. الرصيد الحالي {session.ClosingBalance:N2}.");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                var now =
                    DateTime.Now;

                // ----------------------------------------------------
                // Payment
                // ----------------------------------------------------
                var payment =
                    new Payment
                    {
                        Type =
                            "Outgoing",

                        Method =
                            string.IsNullOrWhiteSpace(
                                model.Method)
                                ? "Cash"
                                : model.Method,

                        Date =
                            now,

                        Amount =
                            model.Amount,

                        PayerPayee =
                            purchase.Supplier?.Name
                            ?? "مورد",

                        UserID =
                            userId
                    };

                _context.payments.Add(
                    payment);

                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // التوزيع
                // ----------------------------------------------------
                var allocation =
                    new PaymentAllocation
                    {
                        PaymentID =
                            payment.PaymentID,

                        InvoiceType =
                            "Purchase",

                        InvoiceID =
                            purchase.PurchaseID,

                        AllocatedAmount =
                            model.Amount
                    };

                _context.paymentAllocations.Add(
                    allocation);

                // ----------------------------------------------------
                // خصم من الصندوق
                // ----------------------------------------------------
                session.ClosingBalance -=
                    model.Amount;

                session.Difference =
                    session.ClosingBalance -
                    session.OpeningBalance;

                // ----------------------------------------------------
                // حركة الصندوق
                // ----------------------------------------------------
                var reference =
                    $"PAY-{payment.PaymentID}";

                var cashTransaction =
                    new CashSessionTransaction
                    {
                        SessionID =
                            session.SessionID,

                        UserID =
                            userId,

                        Date =
                            now,

                        OperationType =
                            "CashPayment",

                        Reference =
                            reference,

                        Amount =
                            model.Amount,

                        IsIncoming =
                            false,

                        Notes =
                            $"سند صرف للمورد {purchase.Supplier?.Name ?? "مورد"} للفاتورة {purchase.Purchasecode}"
                    };

                _context.CashSessionTransactions.Add(
                    cashTransaction);

                // ----------------------------------------------------
                // قاعدة الترحيل
                // ----------------------------------------------------
                var rule =
                    await _context.postingRules
                        .FirstOrDefaultAsync(
                            x =>
                                x.Operation ==
                                "CashPayment");

                if (rule == null)
                {
                    throw new InvalidOperationException(
                        "قاعدة الترحيل CashPayment غير موجودة.");
                }

                // ----------------------------------------------------
                // القيد
                // ----------------------------------------------------
                var entry =
                    new JournalEntry
                    {
                        Date =
                            now,

                        RefNo =
                            reference,

                        Description =
                            $"سند صرف للمورد {purchase.Supplier?.Name ?? "مورد"}",

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    entry);

                await _context.SaveChangesAsync();

                _context.journalDetails.AddRange(

                    new JournalDetail
                    {
                        EntryID =
                            entry.EntryID,

                        AccountID =
                            rule.DebitAccountID,

                        Debit =
                            model.Amount,

                        Credit =
                            0m
                    },

                    new JournalDetail
                    {
                        EntryID =
                            entry.EntryID,

                        AccountID =
                            rule.CreditAccountID,

                        Debit =
                            0m,

                        Credit =
                            model.Amount
                    }
                );

                // ----------------------------------------------------
                // تحديث حالة الفاتورة
                // ----------------------------------------------------
                await UpdatePurchaseStatusAsync(
                    purchase);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                await SafeAuditAsync(
                    "إضافة سند صرف",
                    $"تم تسجيل سند صرف {reference} بقيمة {model.Amount:N2} للفاتورة {purchase.Purchasecode}",
                    "Payment",
                    payment.PaymentID.ToString());

                TempData["SuccessMessage"] =
                    $"✅ تم تسجيل سند الصرف {reference} بقيمة {model.Amount:N2} بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(
                    ex,
                    "خطأ أثناء إنشاء سند صرف");

                ModelState.AddModelError(
                    "",
                    $"❌ فشل حفظ سند الصرف: {ex.Message}");

                await ReloadPaymentInfoAsync(model);

                return View(model);
            }
        }

        // ============================================================
        // كشف حسابات العملاء
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> CustomersStatements()
        {
            var customers =
                await _context.customers
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            return View(customers);
        }

        // ============================================================
        // كشف حساب العميل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> CustomerStatement(
            int customerId)
        {
            var customer =
                await _context.customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.CustomerID ==
                            customerId);

            if (customer == null)
                return NotFound();

            var rows =
                new List<StatementRowViewModel>();

            var sales =
                await _context.sales
                    .AsNoTracking()
                    .Where(x =>
                        x.CustomerID ==
                        customerId)
                    .OrderBy(x => x.Date)
                    .ToListAsync();

            foreach (var sale in sales)
            {
                rows.Add(
                    new StatementRowViewModel
                    {
                        Date =
                            sale.Date,

                        RefNo =
                            sale.Salecode,

                        Description =
                            "فاتورة مبيعات",

                        Debit =
                            sale.TotalAmount,

                        Credit =
                            0m
                    });
            }

            var receipts =
                await (
                    from pa in _context.paymentAllocations
                    join p in _context.payments
                        on pa.PaymentID equals p.PaymentID
                    join s in _context.sales
                        on pa.InvoiceID equals s.SaleID

                    where pa.InvoiceType == "Sale" &&
                          s.CustomerID == customerId

                    select new
                    {
                        p.Date,
                        p.PaymentID,
                        pa.AllocatedAmount
                    }
                ).ToListAsync();

            foreach (var item in receipts)
            {
                rows.Add(
                    new StatementRowViewModel
                    {
                        Date =
                            item.Date,

                        RefNo =
                            $"RCP-{item.PaymentID}",

                        Description =
                            "سند قبض",

                        Debit =
                            0m,

                        Credit =
                            item.AllocatedAmount
                    });
            }

            rows =
                rows
                    .OrderBy(x => x.Date)
                    .ToList();

            decimal balance =
                0m;

            foreach (var row in rows)
            {
                balance +=
                    row.Debit -
                    row.Credit;

                row.Balance =
                    balance;
            }

            ViewBag.CustomerName =
                customer.Name;

            ViewBag.FinalBalance =
                balance;

            return View(rows);
        }

        // ============================================================
        // كشف حسابات الموردين
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> SuppliersStatements()
        {
            var suppliers =
                await _context.suppliers
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            return View(suppliers);
        }

        // ============================================================
        // كشف حساب المورد
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> SupplierStatement(
            int supplierId)
        {
            var supplier =
                await _context.suppliers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.SupplierID ==
                            supplierId);

            if (supplier == null)
                return NotFound();

            var rows =
                new List<StatementRowViewModel>();

            var purchases =
                await _context.purchases
                    .AsNoTracking()
                    .Where(x =>
                        x.SupplierID ==
                        supplierId)
                    .OrderBy(x => x.Date)
                    .ToListAsync();

            foreach (var purchase in purchases)
            {
                rows.Add(
                    new StatementRowViewModel
                    {
                        Date =
                            purchase.Date,

                        RefNo =
                            purchase.Purchasecode,

                        Description =
                            "فاتورة شراء",

                        Debit =
                            purchase.TotalAmount,

                        Credit =
                            0m
                    });
            }

            var payments =
                await (
                    from pa in _context.paymentAllocations
                    join p in _context.payments
                        on pa.PaymentID equals p.PaymentID
                    join pur in _context.purchases
                        on pa.InvoiceID equals pur.PurchaseID

                    where pa.InvoiceType == "Purchase" &&
                          pur.SupplierID == supplierId

                    select new
                    {
                        p.Date,
                        p.PaymentID,
                        pa.AllocatedAmount
                    }
                ).ToListAsync();

            foreach (var item in payments)
            {
                rows.Add(
                    new StatementRowViewModel
                    {
                        Date =
                            item.Date,

                        RefNo =
                            $"PAY-{item.PaymentID}",

                        Description =
                            "سند صرف",

                        Debit =
                            0m,

                        Credit =
                            item.AllocatedAmount
                    });
            }

            rows =
                rows
                    .OrderBy(x => x.Date)
                    .ToList();

            decimal balance =
                0m;

            foreach (var row in rows)
            {
                balance +=
                    row.Debit -
                    row.Credit;

                row.Balance =
                    balance;
            }

            ViewBag.SupplierName =
                supplier.Name;

            ViewBag.FinalBalance =
                balance;

            return View(rows);
        }

        // ============================================================
        // إعادة تحميل بيانات صفحة سند القبض عند وجود خطأ
        // ============================================================
        private async Task ReloadReceiptInfoAsync(
            ReceiptVoucherViewModel model)
        {
            var sale =
                await _context.sales
                    .AsNoTracking()
                    .Include(x => x.Customer)
                    .FirstOrDefaultAsync(
                        x =>
                            x.SaleID ==
                            model.SaleID);

            if (sale == null)
                return;

            ViewBag.CustomerName =
                sale.Customer?.Name
                ?? "عميل غير محدد";

            ViewBag.InvoiceNo =
                sale.Salecode;

            ViewBag.TotalAmount =
                sale.TotalAmount;

            ViewBag.Remaining =
                await GetSaleRemainingAmountAsync(
                    model.SaleID);
        }

        // ============================================================
        // إعادة تحميل بيانات صفحة سند الصرف عند الخطأ
        // ============================================================
        private async Task ReloadPaymentInfoAsync(
            PaymentVoucherViewModel model)
        {
            var purchase =
                await _context.purchases
                    .AsNoTracking()
                    .Include(x => x.Supplier)
                    .FirstOrDefaultAsync(
                        x =>
                            x.PurchaseID ==
                            model.PurchaseID);

            if (purchase == null)
                return;

            ViewBag.SupplierName =
                purchase.Supplier?.Name
                ?? "مورد غير محدد";

            ViewBag.InvoiceNo =
                purchase.Purchasecode;

            ViewBag.TotalAmount =
                purchase.TotalAmount;

            ViewBag.Remaining =
                await GetPurchaseRemainingAmountAsync(
                    model.PurchaseID);
        }

        // ============================================================
        // Audit
        // ============================================================
        private async Task SafeAuditAsync(
            string actionType,
            string description,
            string entityName,
            string? entityId)
        {
            try
            {
                await _audit.LogAsync(
                    actionType,
                    description,
                    entityName,
                    entityId,
                    null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "فشل تسجيل Audit للمدفوعات.");
            }
        }
        // السندات غير المسدده 

        [HttpGet]
        public async Task<IActionResult> PendingVouchers(string? search)
        {
            search = search?.Trim();

            // ============================
            // فواتير المبيعات غير المسددة
            // ============================

            var salesQuery =
                from sale in _context.sales.AsNoTracking()

                let paidAmount =
                    _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Sale" &&
                            x.InvoiceID == sale.SaleID)
                        .Select(x => (decimal?)x.AllocatedAmount)
                        .Sum() ?? 0m

                where sale.TotalAmount > paidAmount

                select new SettlementInvoiceItemViewModel
                {
                    InvoiceType = "Sale",
                    InvoiceTypeName = "بيع",

                    InvoiceID = sale.SaleID,

                    InvoiceCode = sale.Salecode,

                    Date = sale.Date,

                    PartyName =
                        _context.customers
                            .Where(c => c.CustomerID == sale.CustomerID)
                            .Select(c => c.Name)
                            .FirstOrDefault()
                        ?? "عميل",

                    TotalAmount = sale.TotalAmount,

                    PaidAmount = paidAmount,

                    RemainingAmount = sale.TotalAmount - paidAmount,

                    IsPaid = false
                };

            if (!string.IsNullOrWhiteSpace(search))
            {
                salesQuery = salesQuery.Where(x =>
                    x.InvoiceCode.Contains(search) ||
                    x.PartyName.Contains(search));
            }

            var sales = await salesQuery
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            // ============================
            // فواتير المشتريات غير المسددة
            // ============================

            var purchasesQuery =
                from purchase in _context.purchases.AsNoTracking()

                let paidAmount =
                    _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Purchase" &&
                            x.InvoiceID == purchase.PurchaseID)
                        .Select(x => (decimal?)x.AllocatedAmount)
                        .Sum() ?? 0m

                where purchase.TotalAmount > paidAmount

                select new SettlementInvoiceItemViewModel
                {
                    InvoiceType = "Purchase",
                    InvoiceTypeName = "شراء",

                    InvoiceID = purchase.PurchaseID,

                    InvoiceCode = purchase.Purchasecode,

                    Date = purchase.Date,

                    PartyName =
                        _context.suppliers
                            .Where(s => s.SupplierID == purchase.SupplierID)
                            .Select(s => s.Name)
                            .FirstOrDefault()
                        ?? "مورد",

                    TotalAmount = purchase.TotalAmount,

                    PaidAmount = paidAmount,

                    RemainingAmount = purchase.TotalAmount - paidAmount,

                    IsPaid = false
                };

            if (!string.IsNullOrWhiteSpace(search))
            {
                purchasesQuery = purchasesQuery.Where(x =>
                    x.InvoiceCode.Contains(search) ||
                    x.PartyName.Contains(search));
            }

            var purchases = await purchasesQuery
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            var model = new PendingVouchersViewModel
            {
                Search = search,

                Sales = sales,

                Purchases = purchases
            };

            return View(model);
        }
        //
        //
        //
        // السندات  المسدده 
        [HttpGet]
        public async Task<IActionResult> PaidVouchers(string? search)
        {
            search = search?.Trim();

            // ============================
            // فواتير المبيعات المسددة
            // ============================

            var salesQuery =
                from sale in _context.sales.AsNoTracking()

                let paidAmount =
                    _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Sale" &&
                            x.InvoiceID == sale.SaleID)
                        .Select(x => (decimal?)x.AllocatedAmount)
                        .Sum() ?? 0m

                where sale.TotalAmount <= paidAmount

                select new SettlementInvoiceItemViewModel
                {
                    InvoiceType = "Sale",
                    InvoiceTypeName = "بيع",

                    InvoiceID = sale.SaleID,

                    InvoiceCode = sale.Salecode,

                    Date = sale.Date,

                    PartyName =
                        _context.customers
                            .Where(c => c.CustomerID == sale.CustomerID)
                            .Select(c => c.Name)
                            .FirstOrDefault()
                        ?? "عميل",

                    TotalAmount = sale.TotalAmount,

                    PaidAmount = paidAmount,

                    RemainingAmount = 0m,

                    IsPaid = true
                };

            if (!string.IsNullOrWhiteSpace(search))
            {
                salesQuery = salesQuery.Where(x =>
                    x.InvoiceCode.Contains(search) ||
                    x.PartyName.Contains(search));
            }

            var sales = await salesQuery
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            // ============================
            // فواتير المشتريات المسددة
            // ============================

            var purchasesQuery =
                from purchase in _context.purchases.AsNoTracking()

                let paidAmount =
                    _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Purchase" &&
                            x.InvoiceID == purchase.PurchaseID)
                        .Select(x => (decimal?)x.AllocatedAmount)
                        .Sum() ?? 0m

                where purchase.TotalAmount <= paidAmount

                select new SettlementInvoiceItemViewModel
                {
                    InvoiceType = "Purchase",
                    InvoiceTypeName = "شراء",

                    InvoiceID = purchase.PurchaseID,

                    InvoiceCode = purchase.Purchasecode,

                    Date = purchase.Date,

                    PartyName =
                        _context.suppliers
                            .Where(s => s.SupplierID == purchase.SupplierID)
                            .Select(s => s.Name)
                            .FirstOrDefault()
                        ?? "مورد",

                    TotalAmount = purchase.TotalAmount,

                    PaidAmount = paidAmount,

                    RemainingAmount = 0m,

                    IsPaid = true
                };

            if (!string.IsNullOrWhiteSpace(search))
            {
                purchasesQuery = purchasesQuery.Where(x =>
                    x.InvoiceCode.Contains(search) ||
                    x.PartyName.Contains(search));
            }

            var purchases = await purchasesQuery
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            var model = new PaidVouchersViewModel
            {
                Search = search,

                Sales = sales,

                Purchases = purchases
            };

            return View(model);
        }

       

    }
}

