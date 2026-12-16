using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;

using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إدارة فواتير المشتريات.
    /// تشمل:
    /// الفاتورة + التفاصيل + المخزون + الصندوق + القيود + السند المالي.
    /// </summary>
    //[Authorize(Roles = "Admin,SystemManager,Accountant,WarehouseManager,Cashier")]
    public class PurchaseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PurchaseController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة المشتريات
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? paymentType,
            string? status)
        {
            search = search?.Trim();

            var query = _context.purchases
                .AsNoTracking()
                .Include(x => x.Supplier)
                .AsQueryable();

            // -----------------------------------------------------
            // البحث
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Purchasecode.Contains(search) ||
                    (x.Supplier != null &&
                     x.Supplier.Name.Contains(search)));
            }

            // -----------------------------------------------------
            // طريقة الدفع
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(paymentType))
            {
                query = query.Where(x =>
                    x.Status != null &&
                    x.PaymentTypeSafe() == paymentType);
            }

            // -----------------------------------------------------
            // الحالة
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x =>
                    x.Status == status);
            }

            var purchases = await query
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            // -----------------------------------------------------
            // المبالغ المدفوعة لهذه الفواتير
            // InvoiceID عندك int وليس int?
            // -----------------------------------------------------

            var purchaseIds = purchases
                .Select(x => x.PurchaseID)
                .ToList();

            var paidByPurchase =
                purchaseIds.Count == 0
                    ? new Dictionary<int, decimal>()
                    : await _context.paymentAllocations
                        .AsNoTracking()
                        .Where(x =>
                            x.InvoiceType == "Purchase" &&
                            purchaseIds.Contains(x.InvoiceID))
                        .GroupBy(x => x.InvoiceID)
                        .Select(g => new
                        {
                            InvoiceID = g.Key,
                            Amount = g.Sum(x =>
                                x.AllocatedAmount)
                        })
                        .ToDictionaryAsync(
                            x => x.InvoiceID,
                            x => x.Amount);

            // -----------------------------------------------------
            // إحصائيات
            // -----------------------------------------------------

            decimal outstandingAmount = 0m;

            foreach (var purchase in purchases)
            {
                paidByPurchase.TryGetValue(
                    purchase.PurchaseID,
                    out var paid);

                outstandingAmount +=
                    Math.Max(
                        0m,
                        purchase.TotalAmount - paid);
            }

            var model = new PurchaseIndexViewModel
            {
                Search = search,

                PaymentType = paymentType,

                Status = status,

                Purchases = purchases,

                TotalInvoices = purchases.Count,

                TotalAmount =
                    purchases.Sum(x =>
                        x.TotalAmount),

                CashPurchasesAmount =
                    purchases
                        .Where(x => x.PaymentTypeSafe() == "Cash")
                        .Sum(x => x.TotalAmount),

                CreditPurchasesAmount =
                    purchases
                        .Where(x => x.PaymentTypeSafe() == "Credit")
                        .Sum(x => x.TotalAmount),

                OutstandingAmount =
                    outstandingAmount
            };

            return View(model);
        }

        // =========================================================
        // تفاصيل فاتورة الشراء
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            var purchase = await _context.purchases
                .AsNoTracking()
                .Include(x => x.Supplier)
                .Include(x => x.PurchaseDetails)
                    .ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x =>
                    x.PurchaseID == id);

            if (purchase == null)
                return NotFound();

            // -----------------------------------------------------
            // إجمالي ما تم دفعه
            // -----------------------------------------------------

            var paidAmount =
                await _context.paymentAllocations
                    .AsNoTracking()
                    .Where(x =>
                        x.InvoiceType == "Purchase" &&
                        x.InvoiceID == purchase.PurchaseID)
                    .SumAsync(x =>
                        (decimal?)x.AllocatedAmount)
                    ?? 0m;

            var paymentCount =
                await _context.paymentAllocations
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.InvoiceType == "Purchase" &&
                        x.InvoiceID == purchase.PurchaseID);

            var model = new PurchaseDetailsViewModel
            {
                Purchase = purchase,

                PaidAmount = paidAmount,

                RemainingAmount = Math.Max(
                    0m,
                    purchase.TotalAmount - paidAmount),

                PaymentCount = paymentCount
            };

            return View(model);
        }

        // =========================================================
        // إنشاء فاتورة شراء - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadPurchaseListsAsync();

            var model = new PurchaseRequestViewModel
            {
                Payment = new PaymentRequest
                {
                    Type = "Cash",
                    Method = "Cash"
                }
            };

            ViewBag.PurchaseCode =
                await GeneratePurchaseCodeAsync();

            return View(model);
        }

        // =========================================================
        // إنشاء فاتورة شراء - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromBody] PurchaseRequestViewModel model)
        {
            // -----------------------------------------------------
            // المستخدم الحالي
            // -----------------------------------------------------

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new
                {
                    message =
                        "لا يوجد مستخدم مسجل دخول."
                });
            }

            // -----------------------------------------------------
            // التحقق الأولي
            // -----------------------------------------------------

            if (model == null)
            {
                return BadRequest(new
                {
                    message =
                        "بيانات الفاتورة غير صالحة."
                });
            }

            if (model.Details == null ||
                model.Details.Count == 0)
            {
                return BadRequest(new
                {
                    message =
                        "يجب إضافة صنف واحد على الأقل."
                });
            }

            if (model.Payment == null)
            {
                return BadRequest(new
                {
                    message =
                        "يجب تحديد طريقة الدفع."
                });
            }

            var paymentType =
                model.Payment.Type?.Trim();

            // -----------------------------------------------------
            // طريقة الدفع الصحيحة
            // -----------------------------------------------------

            if (paymentType != "Cash" &&
                paymentType != "Credit")
            {
                return BadRequest(new
                {
                    message =
                        "طريقة الدفع غير صحيحة."
                });
            }

            // -----------------------------------------------------
            // المورد
            // -----------------------------------------------------

            if (model.SupplierID <= 0)
            {
                return BadRequest(new
                {
                    message =
                        "يجب اختيار المورد."
                });
            }

            // -----------------------------------------------------
            // منع تكرار نفس المنتج
            // -----------------------------------------------------

            if (model.Details
                .GroupBy(x => x.ProductID)
                .Any(x => x.Count() > 1))
            {
                return BadRequest(new
                {
                    message =
                        "لا يمكن تكرار نفس الصنف داخل الفاتورة."
                });
            }

            // -----------------------------------------------------
            // التحقق من رقم الفاتورة
            // -----------------------------------------------------

            var purchaseCode =
                model.Purchasecode?.Trim();

            if (string.IsNullOrWhiteSpace(purchaseCode))
            {
                purchaseCode =
                    await GeneratePurchaseCodeAsync();
            }
            else
            {
                var codeExists =
                    await _context.purchases
                        .AnyAsync(x =>
                            x.Purchasecode ==
                            purchaseCode);

                if (codeExists)
                {
                    return BadRequest(new
                    {
                        message =
                            "رقم فاتورة الشراء مستخدم مسبقاً."
                    });
                }
            }

            // =====================================================
            // بدء Transaction
            // Serializable لحماية المخزون والصندوق
            // =====================================================

            await using var trx =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                var now = DateTime.Now;

                // =================================================
                // جلب المورد
                // =================================================

                var supplier =
                    await _context.suppliers
                        .FirstOrDefaultAsync(x =>
                            x.SupplierID ==
                            model.SupplierID);

                if (supplier == null)
                {
                    return BadRequest(new
                    {
                        message =
                            "المورد غير موجود."
                    });
                }

                // =================================================
                // الصندوق عند الشراء النقدي
                // =================================================

                CashSession? cashSession = null;

                if (paymentType == "Cash")
                {
                    cashSession =
                        await _context.cashSessions
                            .FirstOrDefaultAsync(x =>
                                x.UserID == userId &&
                                x.CloseTime == null);

                    if (cashSession == null)
                    {
                        return BadRequest(new
                        {
                            message =
                                "لا توجد جلسة صندوق مفتوحة لهذا المستخدم."
                        });
                    }
                }

                // =================================================
                // جلب جميع المنتجات دفعة واحدة
                // =================================================

                var productIds =
                    model.Details
                        .Select(x => x.ProductID)
                        .Distinct()
                        .ToList();

                var products =
                    await _context.products
                        .Where(x =>
                            productIds.Contains(
                                x.ProductID))
                        .ToDictionaryAsync(
                            x => x.ProductID);

                if (products.Count !=
                    productIds.Count)
                {
                    return BadRequest(new
                    {
                        message =
                            "يوجد صنف واحد أو أكثر غير موجود."
                    });
                }

                // =================================================
                // جلب المخزون
                // =================================================

                var inventories =
                    await _context.inventories
                        .Where(x =>
                            productIds.Contains(
                                x.ProductID))
                        .ToDictionaryAsync(
                            x => x.ProductID);

                decimal invoiceTotal = 0m;

                // =================================================
                // التحقق + حساب الإجمالي الحقيقي
                // =================================================

                foreach (var item in model.Details)
                {
                    if (item.ProductID <= 0)
                    {
                        return BadRequest(new
                        {
                            message =
                                "يوجد صنف غير صحيح."
                        });
                    }

                    if (item.Quantity <= 0)
                    {
                        return BadRequest(new
                        {
                            message =
                                "الكمية يجب أن تكون أكبر من صفر."
                        });
                    }

                    if (item.UnitPrice <= 0)
                    {
                        return BadRequest(new
                        {
                            message =
                                "سعر الشراء يجب أن يكون أكبر من صفر."
                        });
                    }

                    if (item.TaxRate < 0 ||
                        item.TaxRate > 100)
                    {
                        return BadRequest(new
                        {
                            message =
                                "نسبة الضريبة يجب أن تكون بين 0 و100."
                        });
                    }

                    var product =
                        products[item.ProductID];

                    if (!product.IsActive)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"الصنف «{product.Name}» غير نشط."
                        });
                    }

                    if (!inventories.TryGetValue(
                            item.ProductID,
                            out var inventory))
                    {
                        // إذا لم يكن له سجل مخزون سيتم إنشاؤه لاحقاً
                    }

                    var subtotal =
                        item.Quantity *
                        item.UnitPrice;

                    var tax =
                        subtotal *
                        (item.TaxRate / 100m);

                    var lineTotal =
                        decimal.Round(
                            subtotal + tax,
                            2,
                            MidpointRounding.AwayFromZero);

                    if (lineTotal <= 0)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"إجمالي الصنف «{product.Name}» غير صحيح."
                        });
                    }

                    invoiceTotal += lineTotal;
                }

                invoiceTotal =
                    decimal.Round(
                        invoiceTotal,
                        2,
                        MidpointRounding.AwayFromZero);

                if (invoiceTotal <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "إجمالي الفاتورة يجب أن يكون أكبر من صفر."
                    });
                }

                // =================================================
                // التحقق من رصيد الصندوق
                // =================================================

                if (paymentType == "Cash")
                {
                    if (cashSession == null)
                    {
                        return BadRequest(new
                        {
                            message =
                                "لا توجد جلسة صندوق مفتوحة."
                        });
                    }

                    if (cashSession.ClosingBalance <
                        invoiceTotal)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"رصيد الصندوق غير كافٍ. الرصيد الحالي: {cashSession.ClosingBalance:N2}، وقيمة الفاتورة: {invoiceTotal:N2}."
                        });
                    }
                }

                // =================================================
                // إنشاء رأس فاتورة الشراء
                // =================================================

                var purchase =
                    new Purchase
                    {
                        SupplierID =
                            supplier.SupplierID,

                        Date = now,

                        Purchasecode =
                            purchaseCode,

                        TotalAmount =
                            invoiceTotal,

                        Status =
                            paymentType == "Cash"
                                ? "Paid"
                                : "Pending",

                        is_return = false
                    };

                _context.purchases.Add(purchase);

                await _context.SaveChangesAsync();

                // =================================================
                // تفاصيل الشراء + المخزون
                // =================================================

                foreach (var item in model.Details)
                {
                    var product =
                        products[item.ProductID];

                    var subtotal =
                        item.Quantity *
                        item.UnitPrice;

                    var tax =
                        subtotal *
                        (item.TaxRate / 100m);

                    var lineTotal =
                        decimal.Round(
                            subtotal + tax,
                            2,
                            MidpointRounding.AwayFromZero);

                    // ---------------------------------------------
                    // تفاصيل الفاتورة
                    // ---------------------------------------------

                    var detail =
                        new PurchaseDetail
                        {
                            PurchaseID =
                                purchase.PurchaseID,

                            ProductID =
                                product.ProductID,

                            Quantity =
                                item.Quantity,

                            UnitPrice =
                                item.UnitPrice,

                            TaxRate =
                                item.TaxRate,

                            LineTotal =
                                lineTotal
                        };

                    _context.purchaseDetails.Add(detail);

                    // ---------------------------------------------
                    // المخزون
                    // ---------------------------------------------

                    if (!inventories.TryGetValue(
                            item.ProductID,
                            out var inventory))
                    {
                        inventory =
                            new Inventory
                            {
                                ProductID =
                                    item.ProductID,

                                Quantity =
                                    item.Quantity,

                                LastUpdated =
                                    now
                            };

                        inventories[item.ProductID] =
                            inventory;

                        _context.inventories.Add(
                            inventory);
                    }
                    else
                    {
                        // كمية جديدة
                        var oldQuantity =
                            inventory.Quantity;

                        // القيمة القديمة للمخزون
                        var oldCost =
                            product.Cost;

                        // إضافة الكمية
                        inventory.Quantity +=
                            item.Quantity;

                        inventory.LastUpdated =
                            now;

                        // -----------------------------------------
                        // متوسط تكلفة مرجح
                        // يتوافق مع استخدام Product.Cost
                        // لاحقاً في حساب COGS
                        // -----------------------------------------

                        var totalOldCost =
                            oldQuantity * oldCost;

                        var totalNewCost =
                            item.Quantity *
                            item.UnitPrice;

                        var totalQuantity =
                            oldQuantity +
                            item.Quantity;

                        if (totalQuantity > 0)
                        {
                            product.Cost =
                                decimal.Round(
                                    (
                                        totalOldCost +
                                        totalNewCost
                                    ) /
                                    totalQuantity,
                                    4,
                                    MidpointRounding.AwayFromZero);
                        }
                    }

                    // ---------------------------------------------
                    // حركة المخزون
                    // ---------------------------------------------

                    _context.stockMovements.Add(
                        new StockMovement
                        {
                            ProductID =
                                product.ProductID,

                            Quantity =
                                item.Quantity,

                            Type =
                                "Purchase",

                            RefTable =
                                "Purchase",

                            RefID =
                                purchase.PurchaseID,

                            Date =
                                now,

                            UserID =
                                userId
                        });
                }

                await _context.SaveChangesAsync();

                // =================================================
                // القيد المحاسبي
                // =================================================

                var operation =
                    paymentType == "Cash"
                        ? "CashPurchase"
                        : "CreditPurchase";

                var rule =
                    await _context.postingRules
                        .FirstOrDefaultAsync(x =>
                            x.Operation == operation);

                if (rule == null)
                {
                    throw new InvalidOperationException(
                        $"قاعدة الترحيل «{operation}» غير موجودة.");
                }

                var journalEntry =
                    new JournalEntry
                    {
                        Date = now,

                        Description =
                            paymentType == "Cash"
                                ? $"شراء نقدي من المورد {supplier.Name} - {purchase.Purchasecode}"
                                : $"شراء آجل من المورد {supplier.Name} - {purchase.Purchasecode}",

                        RefNo =
                            $"PUR-{purchase.PurchaseID}",

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    journalEntry);

                await _context.SaveChangesAsync();

                _context.journalDetails.AddRange(

                    new JournalDetail
                    {
                        EntryID =
                            journalEntry.EntryID,

                        AccountID =
                            rule.DebitAccountID,

                        Debit =
                            purchase.TotalAmount,

                        Credit =
                            0m
                    },

                    new JournalDetail
                    {
                        EntryID =
                            journalEntry.EntryID,

                        AccountID =
                            rule.CreditAccountID,

                        Debit =
                            0m,

                        Credit =
                            purchase.TotalAmount
                    }
                );

                await _context.SaveChangesAsync();

                // =================================================
                // الشراء النقدي
                // =================================================

                if (paymentType == "Cash")
                {
                    // ---------------------------------------------
                    // السند المالي
                    // ---------------------------------------------

                    var payment =
                        new Payment
                        {
                            Type =
                                "Outgoing",

                            Method =
                                string.IsNullOrWhiteSpace(
                                    model.Payment.Method)
                                    ? "Cash"
                                    : model.Payment.Method,

                            Date =
                                now,

                            Amount =
                                purchase.TotalAmount,

                            PayerPayee =
                                supplier.Name,

                            UserID =
                                userId
                        };

                    _context.payments.Add(
                        payment);

                    await _context.SaveChangesAsync();

                    // ---------------------------------------------
                    // ربط السند بالفاتورة
                    // InvoiceID عندك int
                    // ---------------------------------------------

                    _context.paymentAllocations.Add(
                        new PaymentAllocation
                        {
                            PaymentID =
                                payment.PaymentID,

                            InvoiceType =
                                "Purchase",

                            InvoiceID =
                                purchase.PurchaseID,

                            AllocatedAmount =
                                purchase.TotalAmount
                        });

                    // ---------------------------------------------
                    // حماية أخيرة للصندوق
                    // ---------------------------------------------

                    if (cashSession!.ClosingBalance <
                        purchase.TotalAmount)
                    {
                        throw new InvalidOperationException(
                            "رصيد الصندوق غير كافٍ لإتمام عملية الشراء.");
                    }

                    // ---------------------------------------------
                    // تحديث الصندوق
                    // ---------------------------------------------

                    cashSession.ClosingBalance -=
                        purchase.TotalAmount;

                    cashSession.Difference =
                        cashSession.ClosingBalance -
                        cashSession.OpeningBalance;

                    // ---------------------------------------------
                    // حركة الصندوق
                    // ---------------------------------------------

                    _context.CashSessionTransactions.Add(
                        new CashSessionTransaction
                        {
                            SessionID =
                                cashSession.SessionID,

                            UserID =
                                userId,

                            Date =
                                now,

                            OperationType =
                                "Purchase",

                            Reference =
                                $"PUR-{purchase.PurchaseID}",

                            Amount =
                                purchase.TotalAmount,

                            IsIncoming =
                                false,

                            Notes =
                                $"دفع فاتورة شراء نقدية رقم {purchase.Purchasecode}"
                        });

                    await _context.SaveChangesAsync();
                }

                // =================================================
                // إنهاء المعاملة
                // =================================================

                await trx.CommitAsync();

                return Ok(new
                {
                    message =
                        "تم تسجيل فاتورة الشراء وترحيلها بنجاح.",

                    purchaseId =
                        purchase.PurchaseID,

                    purchaseCode =
                        purchase.Purchasecode
                });
            }
            catch (Exception ex)
            {
                await trx.RollbackAsync();

                return BadRequest(new
                {
                    message =
                        $"تعذر تنفيذ عملية الشراء: {ex.Message}"
                });
            }
        }

        // =========================================================
        // جلب تكلفة المنتج
        // =========================================================

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetPrice(
            int product_id)
        {
            if (product_id <= 0)
            {
                return BadRequest(new
                {
                    message =
                        "معرف المنتج غير صحيح."
                });
            }

            var product =
                await _context.products
                    .AsNoTracking()
                    .Where(x =>
                        x.ProductID == product_id)
                    .Select(x => new
                    {
                        x.ProductID,
                        x.Cost,
                        x.IsActive
                    })
                    .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    message =
                        "المنتج غير موجود."
                });
            }

            if (!product.IsActive)
            {
                return BadRequest(new
                {
                    message =
                        "هذا المنتج غير نشط."
                });
            }

            return Json(new
            {
                price = product.Cost
            });
        }

        // =========================================================
        // تحميل قوائم الموردين والمنتجات
        // =========================================================

        private async Task LoadPurchaseListsAsync()
        {
            var suppliers =
                await _context.suppliers
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Suppliers =
                new SelectList(
                    suppliers,
                    "SupplierID",
                    "Name");

            var products =
                await _context.products
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Products =
                products.Select(x =>
                    new SelectListItem
                    {
                        Value =
                            x.ProductID.ToString(),

                        Text =
                            string.IsNullOrWhiteSpace(
                                x.Barcode)
                                ? x.Name
                                : $"{x.Name} - {x.Barcode}"
                    }).ToList();
        }

        // =========================================================
        // إنشاء رقم فاتورة شراء فريد
        // =========================================================

        private async Task<string> GeneratePurchaseCodeAsync()
        {
            for (int i = 0; i < 20; i++)
            {
                var random =
                    RandomNumberGenerator.GetInt32(
                        1000,
                        9999);

                var code =
                    $"PUR-{DateTime.Now:yyyyMMddHHmmssfff}-{random}";

                var exists =
                    await _context.purchases
                        .AnyAsync(x =>
                            x.Purchasecode == code);

                if (!exists)
                    return code;
            }

            throw new InvalidOperationException(
                "تعذر إنشاء رقم فاتورة شراء فريد.");
        }
    }

    // =============================================================
    // Helper بسيط لقراءة طريقة الدفع من الفاتورة القديمة
    // إذا لم يكن عندك PaymentType في Purchase
    // =============================================================

    internal static class PurchaseExtensions
    {
        public static string PaymentTypeSafe(
            this Purchase purchase)
        {
            // حسب موديلك الحالي:
            // Status = Paid يعني غالباً نقدي.
            // Pending يعني آجل.

            return purchase.Status == "Paid"
                ? "Cash"
                : "Credit";
        }
    }
}

