using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;

namespace Suppermaket.Controllers
{
   // [Authorize(
    //    Roles = "Admin,SystemManager,Accountant,Cashier,WarehouseManager")]
    public class ReturnController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReturnController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // إنشاء مرتجع
        // =========================================================
        [HttpGet]
        public IActionResult Create()
        {
            var model =
                new Return
                {
                    Date = DateTime.Now
                };

            return View(model);
        }

        // =========================================================
        // جلب بيانات الفاتورة
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> GetInvoiceInfo(
            string type,
            string code)
        {
            type =
                type?.Trim()
                ?? string.Empty;

            code =
                code?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(type) ||
                string.IsNullOrWhiteSpace(code))
            {
                return BadRequest(
                    new
                    {
                        message = "بيانات الفاتورة ناقصة."
                    });
            }

            // =====================================================
            // مرتجع بيع
            // =====================================================
            if (type == "Sale")
            {
                var sale =
                    await _context.sales
                        .AsNoTracking()
                        .Include(x => x.Customer)
                        .FirstOrDefaultAsync(
                            x =>
                                x.Salecode == code);

                if (sale == null)
                {
                    return NotFound(
                        new
                        {
                            message =
                                "فاتورة البيع غير موجودة."
                        });
                }

                if (sale.is_return)
                {
                    return Conflict(
                        new
                        {
                            message =
                                "تم إرجاع فاتورة البيع مسبقاً."
                        });
                }

                return Json(
                    new
                    {
                        id =
                            sale.SaleID,

                        code =
                            sale.Salecode,

                        total =
                            sale.TotalAmount,

                        paymentType =
                            sale.PaymentType,

                        customer =
                            sale.Customer?.Name
                            ?? "نقدي",

                        date =
                            sale.Date.ToString(
                                "yyyy/MM/dd HH:mm")
                    });
            }

            // =====================================================
            // مرتجع شراء
            // =====================================================
            if (type == "Purchase")
            {
                var purchase =
                    await _context.purchases
                        .AsNoTracking()
                        .Include(x => x.Supplier)
                        .FirstOrDefaultAsync(
                            x =>
                                x.Purchasecode == code);

                if (purchase == null)
                {
                    return NotFound(
                        new
                        {
                            message =
                                "فاتورة الشراء غير موجودة."
                        });
                }

                if (purchase.is_return)
                {
                    return Conflict(
                        new
                        {
                            message =
                                "تم إرجاع فاتورة الشراء مسبقاً."
                        });
                }

                return Json(
                    new
                    {
                        id =
                            purchase.PurchaseID,

                        code =
                            purchase.Purchasecode,

                        total =
                            purchase.TotalAmount,

                        paymentType =
                            purchase.Status == "Paid"
                                ? "Cash"
                                : "Credit",

                        supplier =
                            purchase.Supplier?.Name
                            ?? "غير محدد",

                        date =
                            purchase.Date.ToString(
                                "yyyy/MM/dd HH:mm")
                    });
            }

            return BadRequest(
                new
                {
                    message =
                        "نوع العملية غير معروف."
                });
        }

        // =========================================================
        // حفظ المرتجع
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Return model)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            model.Type =
                model.Type?.Trim()
                ?? string.Empty;

            model.Reason =
                model.Reason?.Trim()
                ?? string.Empty;

            model.Date =
                model.Date == default
                    ? DateTime.Now
                    : model.Date;

            if (model.Type != "Sale" &&
                model.Type != "Purchase")
            {
                ModelState.AddModelError(
                    nameof(model.Type),
                    "نوع المرتجع غير صالح.");
            }

            if (!model.RefID.HasValue ||
                model.RefID.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.RefID),
                    "رقم الفاتورة مطلوب.");
            }

            if (string.IsNullOrWhiteSpace(model.Reason))
            {
                ModelState.AddModelError(
                    nameof(model.Reason),
                    "سبب المرتجع مطلوب.");
            }

            if (model.Amount <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.Amount),
                    "قيمة المرتجع يجب أن تكون أكبر من صفر.");
            }

            if (!ModelState.IsValid)
                return View(model);

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                // =================================================
                // مرتجع بيع
                // =================================================
                if (model.Type == "Sale")
                {
                    var sale =
                        await _context.sales
                            .Include(x => x.SaleDetails)
                            .FirstOrDefaultAsync(
                                x =>
                                    x.SaleID ==
                                    model.RefID.Value);

                    if (sale == null)
                        throw new InvalidOperationException(
                            "فاتورة البيع غير موجودة.");

                    if (sale.is_return)
                        throw new InvalidOperationException(
                            "تم إرجاع فاتورة البيع مسبقاً.");

                    // ------------------------------------------------
                    // المرتجع الحالي = مرتجع كامل
                    // ------------------------------------------------
                    if (Math.Abs(
                            model.Amount -
                            sale.TotalAmount) > 0.01m)
                    {
                        throw new InvalidOperationException(
                            $"قيمة المرتجع يجب أن تساوي قيمة الفاتورة الكاملة {sale.TotalAmount:N2}.");
                    }

                    // ------------------------------------------------
                    // إذا كانت فاتورة آجل وتم سدادها جزئياً أو كلياً
                    // فلا ننشئ حركة ائتمانية غير ممثلة في النموذج الحالي.
                    // ------------------------------------------------
                    var allocatedAmount =
                        await _context.paymentAllocations
                            .AsNoTracking()
                            .Where(
                                x =>
                                    x.InvoiceType == "Sale" &&
                                    x.InvoiceID ==
                                    sale.SaleID)
                            .SumAsync(
                                x => (decimal?)x.AllocatedAmount)
                        ?? 0m;

                    if (sale.PaymentType != "Cash" &&
                        allocatedAmount > 0.005m)
                    {
                        throw new InvalidOperationException(
                            "لا يمكن تنفيذ مرتجع فاتورة آجلة لها دفعات سابقة من خلال المرتجع الكامل الحالي. يلزم مستند تسوية/رصيد دائن للعميل.");
                    }

                    // ------------------------------------------------
                    // الحسابات
                    // ------------------------------------------------
                    var postingOperation =
                        sale.PaymentType == "Cash"
                            ? "CashSaleReturn"
                            : "CreditSaleReturn";

                    var rule =
                        await _context.postingRules
                            .FirstOrDefaultAsync(
                                x =>
                                    x.Operation ==
                                    postingOperation);

                    if (rule == null)
                    {
                        throw new InvalidOperationException(
                            $"قاعدة الترحيل {postingOperation} غير موجودة.");
                    }

                    // ------------------------------------------------
                    // جلسة الصندوق للمرتجع النقدي
                    // ------------------------------------------------
                    CashSession? session = null;

                    if (sale.PaymentType == "Cash")
                    {
                        session =
                            await GetOpenCashSessionAsync(
                                userId);

                        if (session == null)
                        {
                            throw new InvalidOperationException(
                                "لا توجد جلسة صندوق مفتوحة للمستخدم الحالي.");
                        }

                        if (session.ClosingBalance <
                            model.Amount)
                        {
                            throw new InvalidOperationException(
                                "الرصيد المتاح في جلسة الصندوق لا يكفي لتنفيذ مرتجع البيع النقدي.");
                        }

                        var cashBalance =
                            await GetAccountBalanceByCodeAsync(
                                "1110");

                        if (cashBalance <
                            model.Amount)
                        {
                            throw new InvalidOperationException(
                                "الرصيد المحاسبي للصندوق 1110 لا يكفي لتنفيذ المرتجع.");
                        }
                    }

                    // ------------------------------------------------
                    // الرصيد الافتتاحي للسجل
                    // ------------------------------------------------
                    var returnEntity =
                        new Return
                        {
                            Type =
                                "Sale",

                            RefID =
                                sale.SaleID,

                            Date =
                                model.Date,

                            Reason =
                                model.Reason,

                            Amount =
                                model.Amount
                        };

                    _context.returns.Add(
                        returnEntity);

                    await _context.SaveChangesAsync();

                    // ------------------------------------------------
                    // جلب المنتجات دفعة واحدة
                    // ------------------------------------------------
                    var productIds =
                        sale.SaleDetails
                            .Select(x => x.ProductID)
                            .Distinct()
                            .ToList();

                    var products =
                        await _context.products
                            .Where(
                                x =>
                                    productIds.Contains(
                                        x.ProductID))
                            .ToDictionaryAsync(
                                x => x.ProductID);

                    decimal totalCost = 0m;

                    // ------------------------------------------------
                    // إعادة الكميات للمخزون
                    // ------------------------------------------------
                    foreach (var detail in sale.SaleDetails)
                    {
                        var inventory =
                            await _context.inventories
                                .FirstOrDefaultAsync(
                                    x =>
                                        x.ProductID ==
                                        detail.ProductID);

                        if (inventory == null)
                        {
                            throw new InvalidOperationException(
                                $"لا يوجد سجل مخزون للمنتج رقم {detail.ProductID}.");
                        }

                        inventory.Quantity +=
                            detail.Quantity;

                        inventory.LastUpdated =
                            DateTime.Now;

                        totalCost +=
                            products.TryGetValue(
                                detail.ProductID,
                                out var product)
                                ? product.Cost *
                                  detail.Quantity
                                : 0m;

                        _context.stockMovements.Add(
                            new StockMovement
                            {
                                ProductID =
                                    detail.ProductID,

                                Quantity =
                                    detail.Quantity,

                                Type =
                                    "SaleReturn",

                                RefTable =
                                    "Return",

                                RefID =
                                    returnEntity.ReturnID,

                                Date =
                                    model.Date,

                                UserID =
                                    userId
                            });
                    }

                    // ------------------------------------------------
                    // قيد المرتجع
                    // ------------------------------------------------
                    var entry =
                        new JournalEntry
                        {
                            Date =
                                model.Date,

                            Description =
                                $"مرتجع مبيعات - {sale.Salecode}",

                            RefNo =
                                $"RET-{returnEntity.ReturnID}",

                            CreatedBy =
                                userId
                        };

                    _context.journalEntries.Add(entry);

                    await _context.SaveChangesAsync();

                    // قيد قيمة المرتجع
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
                        });

                    // ------------------------------------------------
                    // عكس تكلفة البضاعة
                    // ------------------------------------------------
                    if (totalCost > 0.005m)
                    {
                        var inventoryAccount =
                            await _context.chartOfAccounts
                                .FirstOrDefaultAsync(
                                    x =>
                                        x.Code == "1300");

                        var cogsAccount =
                            await _context.chartOfAccounts
                                .FirstOrDefaultAsync(
                                    x =>
                                        x.Code == "7000");

                        if (inventoryAccount == null ||
                            cogsAccount == null)
                        {
                            throw new InvalidOperationException(
                                "تعذر العثور على حساب المخزون 1300 أو تكلفة البضاعة المباعة 7000.");
                        }

                        _context.journalDetails.AddRange(
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    inventoryAccount.AccountID,

                                Debit =
                                    totalCost,

                                Credit =
                                    0m
                            },
                            new JournalDetail
                            {
                                EntryID =
                                    entry.EntryID,

                                AccountID =
                                    cogsAccount.AccountID,

                                Debit =
                                    0m,

                                Credit =
                                    totalCost
                            });
                    }

                    // ------------------------------------------------
                    // تحديث الفاتورة
                    // ------------------------------------------------
                    sale.is_return = true;

                    // ------------------------------------------------
                    // حركة الصندوق
                    // ------------------------------------------------
                    if (session != null)
                    {
                        session.ClosingBalance -=
                            model.Amount;

                        _context.CashSessionTransactions.Add(
                            new CashSessionTransaction
                            {
                                SessionID =
                                    session.SessionID,

                                UserID =
                                    userId,

                                Date =
                                    model.Date,

                                OperationType =
                                    "CashSaleReturn",

                                Reference =
                                    $"RET-{returnEntity.ReturnID}",

                                Amount =
                                    model.Amount,

                                IsIncoming =
                                    false,

                                Notes =
                                    $"مرتجع بيع نقدي للفاتورة {sale.Salecode}"
                            });
                    }

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    TempData["Success"] =
                        "تم تنفيذ مرتجع المبيعات بنجاح.";

                    return RedirectToAction(
                        nameof(Index));
                }

                // =================================================
                // مرتجع شراء
                // =================================================
                if (model.Type == "Purchase")
                {
                    var purchase =
                        await _context.purchases
                            .Include(x => x.PurchaseDetails)
                            .FirstOrDefaultAsync(
                                x =>
                                    x.PurchaseID ==
                                    model.RefID.Value);

                    if (purchase == null)
                        throw new InvalidOperationException(
                            "فاتورة الشراء غير موجودة.");

                    if (purchase.is_return)
                        throw new InvalidOperationException(
                            "تم إرجاع فاتورة الشراء مسبقاً.");

                    if (Math.Abs(
                            model.Amount -
                            purchase.TotalAmount) > 0.01m)
                    {
                        throw new InvalidOperationException(
                            $"قيمة المرتجع يجب أن تساوي قيمة الفاتورة الكاملة {purchase.TotalAmount:N2}.");
                    }

                    // ------------------------------------------------
                    // منع إرجاع شراء آجل بعد وجود سداد
                    // ------------------------------------------------
                    var allocatedAmount =
                        await _context.paymentAllocations
                            .AsNoTracking()
                            .Where(
                                x =>
                                    x.InvoiceType ==
                                    "Purchase" &&
                                    x.InvoiceID ==
                                    purchase.PurchaseID)
                            .SumAsync(
                                x => (decimal?)x.AllocatedAmount)
                        ?? 0m;

                    if (purchase.Status != "Paid" &&
                        allocatedAmount > 0.005m)
                    {
                        throw new InvalidOperationException(
                            "لا يمكن تنفيذ مرتجع شراء آجل له دفعات سابقة من خلال المرتجع الكامل الحالي.");
                    }

                    // ------------------------------------------------
                    // قاعدة الترحيل
                    // ------------------------------------------------
                    var postingOperation =
                        purchase.Status == "Paid"
                            ? "CashPurchaseReturn"
                            : "CreditPurchaseReturn";

                    var rule =
                        await _context.postingRules
                            .FirstOrDefaultAsync(
                                x =>
                                    x.Operation ==
                                    postingOperation);

                    if (rule == null)
                    {
                        throw new InvalidOperationException(
                            $"قاعدة الترحيل {postingOperation} غير موجودة.");
                    }

                    // ------------------------------------------------
                    // جلسة الصندوق للمرتجع النقدي
                    // ------------------------------------------------
                    CashSession? session = null;

                    if (purchase.Status == "Paid")
                    {
                        session =
                            await GetOpenCashSessionAsync(
                                userId);

                        if (session == null)
                        {
                            throw new InvalidOperationException(
                                "لا توجد جلسة صندوق مفتوحة للمستخدم الحالي.");
                        }
                    }

                    // ------------------------------------------------
                    // إنشاء سجل المرتجع
                    // ------------------------------------------------
                    var returnEntity =
                        new Return
                        {
                            Type =
                                "Purchase",

                            RefID =
                                purchase.PurchaseID,

                            Date =
                                model.Date,

                            Reason =
                                model.Reason,

                            Amount =
                                model.Amount
                        };

                    _context.returns.Add(
                        returnEntity);

                    await _context.SaveChangesAsync();

                    // ------------------------------------------------
                    // خصم المخزون
                    // ------------------------------------------------
                    foreach (var detail in purchase.PurchaseDetails)
                    {
                        var inventory =
                            await _context.inventories
                                .FirstOrDefaultAsync(
                                    x =>
                                        x.ProductID ==
                                        detail.ProductID);

                        if (inventory == null)
                        {
                            throw new InvalidOperationException(
                                $"لا يوجد سجل مخزون للمنتج رقم {detail.ProductID}.");
                        }

                        if (inventory.Quantity <
                            detail.Quantity)
                        {
                            throw new InvalidOperationException(
                                $"الرصيد الحالي من المنتج رقم {detail.ProductID} لا يكفي لتنفيذ مرتجع الشراء.");
                        }

                        inventory.Quantity -=
                            detail.Quantity;

                        inventory.LastUpdated =
                            DateTime.Now;

                        _context.stockMovements.Add(
                            new StockMovement
                            {
                                ProductID =
                                    detail.ProductID,

                                Quantity =
                                    detail.Quantity,

                                Type =
                                    "PurchaseReturn",

                                RefTable =
                                    "Return",

                                RefID =
                                    returnEntity.ReturnID,

                                Date =
                                    model.Date,

                                UserID =
                                    userId
                            });
                    }

                    // ------------------------------------------------
                    // قيد المرتجع
                    // ------------------------------------------------
                    var entry =
                        new JournalEntry
                        {
                            Date =
                                model.Date,

                            Description =
                                $"مرتجع مشتريات - {purchase.Purchasecode}",

                            RefNo =
                                $"RET-{returnEntity.ReturnID}",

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
                        });

                    purchase.is_return =
                        true;

                    // ------------------------------------------------
                    // حركة الصندوق
                    // ------------------------------------------------
                    if (session != null)
                    {
                        session.ClosingBalance +=
                            model.Amount;

                        _context.CashSessionTransactions.Add(
                            new CashSessionTransaction
                            {
                                SessionID =
                                    session.SessionID,

                                UserID =
                                    userId,

                                Date =
                                    model.Date,

                                OperationType =
                                    "CashPurchaseReturn",

                                Reference =
                                    $"RET-{returnEntity.ReturnID}",

                                Amount =
                                    model.Amount,

                                IsIncoming =
                                    true,

                                Notes =
                                    $"مرتجع شراء نقدي للفاتورة {purchase.Purchasecode}"
                            });
                    }

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    TempData["Success"] =
                        "تم تنفيذ مرتجع المشتريات بنجاح.";

                    return RedirectToAction(
                        nameof(Index));
                }

                throw new InvalidOperationException(
                    "تعذر تحديد نوع المرتجع.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    ex.Message;

                return View(model);
            }
        }

        // =========================================================
        // قائمة المرتجعات
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var data =
                await _context.returns
                    .AsNoTracking()
                    .OrderByDescending(
                        x => x.Date)
                    .ThenByDescending(
                        x => x.ReturnID)
                    .ToListAsync();

            ViewBag.TotalCount =
                data.Count;

            ViewBag.SalesReturns =
                data.Count(
                    x => x.Type == "Sale");

            ViewBag.PurchaseReturns =
                data.Count(
                    x => x.Type == "Purchase");

            ViewBag.TotalAmount =
                data.Sum(
                    x => x.Amount);

            return View(data);
        }

        // =========================================================
        // الجلسة المفتوحة
        // =========================================================
        private async Task<CashSession?>
            GetOpenCashSessionAsync(
                string userId)
        {
            return
                await _context.cashSessions
                    .FirstOrDefaultAsync(
                        x =>
                            x.UserID == userId &&
                            x.CloseTime == null);
        }

        // =========================================================
        // الرصيد المحاسبي لحساب بالكود
        // =========================================================
        private async Task<decimal>
            GetAccountBalanceByCodeAsync(
                string code)
        {
            var account =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Code == code);

            if (account == null)
                return 0m;

            var totals =
                await _context.journalDetails
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AccountID ==
                            account.AccountID)
                    .GroupBy(
                        x => x.AccountID)
                    .Select(
                        g => new
                        {
                            Debit =
                                g.Sum(x => x.Debit),

                            Credit =
                                g.Sum(x => x.Credit)
                        })
                    .FirstOrDefaultAsync();

            return
                (totals?.Debit ?? 0m) -
                (totals?.Credit ?? 0m);
        }
    }
}
