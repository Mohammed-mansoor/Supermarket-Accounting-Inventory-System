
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
    /// إدارة فواتير المبيعات.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant,Cashier")]
    public class SaleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SaleController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة المبيعات
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? paymentType,
            string? status)
        {
            search = search?.Trim();

            var query = _context.sales
                .AsNoTracking()
                .Include(x => x.Customer)
                .AsQueryable();

            // البحث برقم الفاتورة أو اسم العميل
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Salecode.Contains(search) ||
                    (x.Customer != null &&
                     x.Customer.Name.Contains(search)));
            }

            // فلترة طريقة الدفع
            if (!string.IsNullOrWhiteSpace(paymentType))
            {
                query = query.Where(x =>
                    x.PaymentType == paymentType);
            }

            // فلترة الحالة
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x =>
                    x.Status == status);
            }

            var sales = await query
                .OrderByDescending(x => x.Date)
                .ToListAsync();

            var model = new SalesIndexViewModel
            {
                Search = search,
                PaymentType = paymentType,
                Status = status,
                Sales = sales,
                TotalInvoices = sales.Count,
                TotalAmount = sales.Sum(x => x.TotalAmount)
            };

            return View(model);
        }

        // =========================================================
        // تفاصيل الفاتورة
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            var sale = await _context.sales
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.SaleDetails)
                    .ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x => x.SaleID == id);

            if (sale == null)
                return NotFound();

            return View(sale);
        }

        // =========================================================
        // إنشاء فاتورة - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Customers = new SelectList(
                await _context.customers
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToListAsync(),
                "CustomerID",
                "Name");

            ViewBag.Products = new SelectList(
                await _context.products
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToListAsync(),
                "ProductID",
                "Name");

            ViewBag.SaleCode = await GenerateSaleCodeAsync();

            return View(new SaleRequestViewModel());
        }

        // =========================================================
        // إنشاء فاتورة - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromBody] SaleRequestViewModel model)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(new
                {
                    message = "لا يوجد مستخدم مسجل دخول."
                });
            }

            if (model == null)
            {
                return BadRequest(new
                {
                    message = "بيانات الفاتورة غير صالحة."
                });
            }

            if (model.Payment == null)
            {
                return BadRequest(new
                {
                    message = "لم يتم تحديد طريقة الدفع."
                });
            }

            if (model.Details == null ||
                model.Details.Count == 0)
            {
                return BadRequest(new
                {
                    message = "يجب إضافة منتج واحد على الأقل."
                });
            }

            // -----------------------------------------------------
            // التحقق من نوع الدفع
            // -----------------------------------------------------

            var paymentType = model.Payment.Type?.Trim();

            if (paymentType != "Cash" &&
                paymentType != "Credit")
            {
                return BadRequest(new
                {
                    message = "طريقة الدفع غير صحيحة."
                });
            }

            // -----------------------------------------------------
            // البيع الآجل يحتاج عميل
            // -----------------------------------------------------

            if (paymentType == "Credit" &&
                (!model.CustomerID.HasValue ||
                 model.CustomerID.Value <= 0))
            {
                return BadRequest(new
                {
                    message = "يجب اختيار العميل في حالة البيع الآجل."
                });
            }

            // -----------------------------------------------------
            // منع تكرار المنتج في نفس الفاتورة
            // -----------------------------------------------------

            var duplicateProducts = model.Details
                .GroupBy(x => x.ProductID)
                .Any(x => x.Count() > 1);

            if (duplicateProducts)
            {
                return BadRequest(new
                {
                    message = "لا يمكن تكرار نفس المنتج داخل الفاتورة. اجمع الكمية في سطر واحد."
                });
            }

            // -----------------------------------------------------
            // تحقق من قيم التفاصيل
            // -----------------------------------------------------

            foreach (var item in model.Details)
            {
                if (item.ProductID <= 0)
                {
                    return BadRequest(new
                    {
                        message = "يوجد منتج غير صحيح داخل الفاتورة."
                    });
                }

                if (item.Quantity <= 0)
                {
                    return BadRequest(new
                    {
                        message = "يجب أن تكون الكمية أكبر من صفر."
                    });
                }

                if (item.UnitPrice < 0)
                {
                    return BadRequest(new
                    {
                        message = "سعر البيع لا يمكن أن يكون سالباً."
                    });
                }

                if (item.Discount < 0)
                {
                    return BadRequest(new
                    {
                        message = "الخصم لا يمكن أن يكون سالباً."
                    });
                }

                if (item.TaxRate < 0 || item.TaxRate > 100)
                {
                    return BadRequest(new
                    {
                        message = "نسبة الضريبة يجب أن تكون بين 0 و100."
                    });
                }

                var gross =
                    item.Quantity * item.UnitPrice;

                if (item.Discount > gross)
                {
                    return BadRequest(new
                    {
                        message = "الخصم لا يمكن أن يكون أكبر من إجمالي السطر."
                    });
                }
            }

            // -----------------------------------------------------
            // بدء Transaction بمستوى Serializable
            // لحماية المخزون من التزامنين المتزامنين
            // -----------------------------------------------------

            await using var trx =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var now = DateTime.Now;

                // -------------------------------------------------
                // التحقق من جلسة الصندوق قبل إنشاء البيع النقدي
                // -------------------------------------------------

                CashSession? cashSession = null;

                if (paymentType == "Cash")
                {
                    cashSession = await _context.cashSessions
                        .FirstOrDefaultAsync(x =>
                            x.UserID == userId &&
                            x.CloseTime == null);

                    if (cashSession == null)
                    {
                        return BadRequest(new
                        {
                            message = "لا توجد جلسة صندوق مفتوحة لهذا المستخدم."
                        });
                    }
                }

                // -------------------------------------------------
                // جلب العميل عند الحاجة
                // -------------------------------------------------

                Customer? customer = null;

                if (model.CustomerID.HasValue &&
                    model.CustomerID.Value > 0)
                {
                    customer = await _context.customers
                        .FirstOrDefaultAsync(x =>
                            x.CustomerID == model.CustomerID.Value);

                    if (customer == null)
                    {
                        return BadRequest(new
                        {
                            message = "العميل المحدد غير موجود."
                        });
                    }

                    if (!customer.IsActive)
                    {
                        return BadRequest(new
                        {
                            message = "العميل المحدد غير نشط."
                        });
                    }
                }

                // -------------------------------------------------
                // البيع الآجل يحتاج العميل فعلياً
                // -------------------------------------------------

                if (paymentType == "Credit" &&
                    customer == null)
                {
                    return BadRequest(new
                    {
                        message = "البيع الآجل لا يمكن أن يتم بدون عميل."
                    });
                }

                // -------------------------------------------------
                // جلب المنتجات
                // -------------------------------------------------

                var productIds = model.Details
                    .Select(x => x.ProductID)
                    .Distinct()
                    .ToList();

                var products = await _context.products
                    .Where(x =>
                        productIds.Contains(x.ProductID))
                    .ToDictionaryAsync(
                        x => x.ProductID);

                if (products.Count != productIds.Count)
                {
                    return BadRequest(new
                    {
                        message = "واحد أو أكثر من المنتجات غير موجود."
                    });
                }

                // -------------------------------------------------
                // جلب المخزون
                // -------------------------------------------------

                var inventories = await _context.inventories
                    .Where(x =>
                        productIds.Contains(x.ProductID))
                    .ToDictionaryAsync(
                        x => x.ProductID);

                decimal totalAmount = 0m;

                // -------------------------------------------------
                // التحقق من المنتجات والمخزون وحساب الإجمالي
                // -------------------------------------------------

                foreach (var item in model.Details)
                {
                    var product = products[item.ProductID];

                    if (!product.IsActive)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"المنتج «{product.Name}» غير نشط."
                        });
                    }

                    if (!inventories.TryGetValue(
                            item.ProductID,
                            out var inventory))
                    {
                        return BadRequest(new
                        {
                            message =
                                $"لا يوجد سجل مخزون للمنتج «{product.Name}»."
                        });
                    }

                    if (inventory.Quantity < item.Quantity)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"المخزون غير كافٍ للمنتج «{product.Name}». المتوفر: {inventory.Quantity:N2}"
                        });
                    }

                    // إجمالي السطر قبل الضريبة
                    var subtotal =
                        item.Quantity * item.UnitPrice;

                    var afterDiscount =
                        subtotal - item.Discount;

                    var tax =
                        afterDiscount *
                        (item.TaxRate / 100m);

                    var lineTotal =
                        afterDiscount + tax;

                    if (lineTotal < 0)
                    {
                        return BadRequest(new
                        {
                            message =
                                $"إجمالي سطر المنتج «{product.Name}» غير صحيح."
                        });
                    }

                    totalAmount += lineTotal;
                }

                totalAmount =
                    decimal.Round(
                        totalAmount,
                        2,
                        MidpointRounding.AwayFromZero);

                if (totalAmount <= 0)
                {
                    return BadRequest(new
                    {
                        message = "إجمالي الفاتورة يجب أن يكون أكبر من صفر."
                    });
                }

                // -------------------------------------------------
                // التحقق من كود الفاتورة
                // -------------------------------------------------

                var saleCode = model.Salecode?.Trim();

                if (string.IsNullOrWhiteSpace(saleCode))
                {
                    saleCode = await GenerateSaleCodeAsync();
                }
                else
                {
                    var duplicateCode =
                        await _context.sales
                            .AnyAsync(x =>
                                x.Salecode == saleCode);

                    if (duplicateCode)
                    {
                        return BadRequest(new
                        {
                            message =
                                "رقم الفاتورة مستخدم مسبقاً. أعد تحميل الصفحة للحصول على رقم جديد."
                        });
                    }
                }

                // =================================================
                // إنشاء رأس الفاتورة
                // =================================================

                var sale = new Sale
                {
                    CustomerID =
                        paymentType == "Credit"
                            ? customer!.CustomerID
                            : (model.CustomerID > 0
                                ? model.CustomerID
                                : null),

                    Date = now,

                    Salecode = saleCode,

                    TotalAmount = totalAmount,

                    PaymentType = paymentType,

                    Status =
                        paymentType == "Cash"
                            ? "Paid"
                            : "Pending",

                    is_return = false
                };

                _context.sales.Add(sale);

                await _context.SaveChangesAsync();

                // =================================================
                // إنشاء تفاصيل البيع + تحديث المخزون
                // =================================================

                decimal totalCost = 0m;

                foreach (var item in model.Details)
                {
                    var product =
                        products[item.ProductID];

                    var inventory =
                        inventories[item.ProductID];

                    var subtotal =
                        item.Quantity * item.UnitPrice;

                    var afterDiscount =
                        subtotal - item.Discount;

                    var tax =
                        afterDiscount *
                        (item.TaxRate / 100m);

                    var lineTotal =
                        decimal.Round(
                            afterDiscount + tax,
                            2,
                            MidpointRounding.AwayFromZero);

                    var detail = new SaleDetail
                    {
                        SaleID = sale.SaleID,
                        ProductID = product.ProductID,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Discount = item.Discount,
                        TaxRate = item.TaxRate,
                        LineTotal = lineTotal
                    };

                    _context.saleDetails.Add(detail);

                    // خصم الكمية من المخزون
                    inventory.Quantity -= item.Quantity;
                    inventory.LastUpdated = now;

                    // حركة المخزون
                    _context.stockMovements.Add(
                        new StockMovement
                        {
                            ProductID =
                                product.ProductID,

                            Quantity =
                                item.Quantity,

                            Type = "CreateSale",

                            RefTable = "Sale",

                            RefID = sale.SaleID,

                            Date = now,

                            UserID = userId
                        });

                    // حساب تكلفة البضاعة
                    if (product.Cost > 0)
                    {
                        totalCost +=
                            product.Cost *
                            item.Quantity;
                    }
                }

                totalCost =
                    decimal.Round(
                        totalCost,
                        2,
                        MidpointRounding.AwayFromZero);

                await _context.SaveChangesAsync();

                // =================================================
                // قيد المبيعات
                // =================================================

                var operationType =
                    paymentType == "Cash"
                        ? "CashSale"
                        : "CreditSale";

                var postingRule =
                    await _context.postingRules
                        .FirstOrDefaultAsync(x =>
                            x.Operation == operationType);

                if (postingRule == null)
                {
                    throw new InvalidOperationException(
                        $"قاعدة الترحيل للعملية «{operationType}» غير موجودة."
                    );
                }

                var saleEntry = new JournalEntry
                {
                    Date = now,

                    Description =
                        paymentType == "Cash"
                            ? $"بيع نقدي - {sale.Salecode}"
                            : $"بيع آجل للعميل {customer!.Name} - {sale.Salecode}",

                    RefNo = $"SAL-{sale.SaleID}",

                    CreatedBy = userId
                };

                _context.journalEntries.Add(saleEntry);

                await _context.SaveChangesAsync();

                _context.journalDetails.AddRange(
                    new JournalDetail
                    {
                        EntryID = saleEntry.EntryID,
                        AccountID =
                            postingRule.DebitAccountID,
                        Debit = sale.TotalAmount,
                        Credit = 0m
                    },

                    new JournalDetail
                    {
                        EntryID = saleEntry.EntryID,
                        AccountID =
                            postingRule.CreditAccountID,
                        Debit = 0m,
                        Credit = sale.TotalAmount
                    });

                await _context.SaveChangesAsync();

                // =================================================
                // قيد تكلفة البضاعة المباعة
                // =================================================

                if (totalCost > 0)
                {
                    var cogsAccount =
                        await _context.chartOfAccounts
                            .FirstOrDefaultAsync(x =>
                                x.Code == "7000");

                    var inventoryAccount =
                        await _context.chartOfAccounts
                            .FirstOrDefaultAsync(x =>
                                x.Code == "1300");

                    if (cogsAccount == null)
                    {
                        throw new InvalidOperationException(
                            "حساب تكلفة البضاعة المباعة 7000 غير موجود."
                        );
                    }

                    if (inventoryAccount == null)
                    {
                        throw new InvalidOperationException(
                            "حساب المخزون 1300 غير موجود."
                        );
                    }

                    var cogsEntry = new JournalEntry
                    {
                        Date = now,

                        Description =
                            $"إثبات تكلفة البضاعة المباعة للفاتورة {sale.Salecode}",

                        RefNo = $"COGS-{sale.SaleID}",

                        CreatedBy = userId
                    };

                    _context.journalEntries.Add(cogsEntry);

                    await _context.SaveChangesAsync();

                    _context.journalDetails.AddRange(
                        new JournalDetail
                        {
                            EntryID = cogsEntry.EntryID,
                            AccountID = cogsAccount.AccountID,
                            Debit = totalCost,
                            Credit = 0m
                        },

                        new JournalDetail
                        {
                            EntryID = cogsEntry.EntryID,
                            AccountID = inventoryAccount.AccountID,
                            Debit = 0m,
                            Credit = totalCost
                        });

                    await _context.SaveChangesAsync();
                }

                // =================================================
                // البيع النقدي
                // =================================================

                if (paymentType == "Cash")
                {
                    // إنشاء سند مالي
                    var payment = new Payment
                    {
                        Type = "Incoming",

                        Method =
                            string.IsNullOrWhiteSpace(
                                model.Payment.Method)
                                ? "Cash"
                                : model.Payment.Method,

                        Date = now,

                        Amount = sale.TotalAmount,

                        PayerPayee =
                            customer?.Name
                            ?? "عميل نقدي",

                        UserID = userId
                    };

                    _context.payments.Add(payment);

                    await _context.SaveChangesAsync();

                    // ربط السند بالفاتورة
                    _context.paymentAllocations.Add(
                        new PaymentAllocation
                        {
                            PaymentID =
                                payment.PaymentID,

                            InvoiceType = "Sale",

                            InvoiceID =
                                sale.SaleID,

                            AllocatedAmount =
                                sale.TotalAmount
                        });

                    // زيادة رصيد الصندوق
                    cashSession!.ClosingBalance +=
                        sale.TotalAmount;

                    cashSession.Difference =
                        cashSession.ClosingBalance -
                        cashSession.OpeningBalance;

                    // حركة الصندوق
                    _context.CashSessionTransactions.Add(
                        new CashSessionTransaction
                        {
                            SessionID =
                                cashSession.SessionID,

                            UserID = userId,

                            Date = now,

                            OperationType = "Sale",

                            Reference =
                                $"SAL-{sale.SaleID}",

                            Amount =
                                sale.TotalAmount,

                            IsIncoming = true,

                            Notes =
                                $"بيع نقدي للفاتورة {sale.Salecode}"
                        });

                    await _context.SaveChangesAsync();
                }

                // =================================================
                // إتمام العملية بالكامل
                // =================================================

                await trx.CommitAsync();

                return Ok(new
                {
                    message =
                        "تم تسجيل فاتورة البيع وترحيلها بنجاح.",

                    saleId = sale.SaleID,

                    saleCode = sale.Salecode
                });
            }
            catch (Exception ex)
            {
                await trx.RollbackAsync();

                return BadRequest(new
                {
                    message =
                        $"تعذر تنفيذ عملية البيع: {ex.Message}"
                });
            }
        }

        // =========================================================
        // جلب سعر المنتج
        // =========================================================

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetPrice(int product_id)
        {
            if (product_id <= 0)
                return BadRequest(new
                {
                    message = "معرف المنتج غير صحيح."
                });

            var product = await _context.products
                .AsNoTracking()
                .Where(x => x.ProductID == product_id)
                .Select(x => new
                {
                    x.ProductID,
                    x.Price,
                    x.Cost,
                    x.IsActive
                })
                .FirstOrDefaultAsync();

            if (product == null)
                return NotFound(new
                {
                    message = "المنتج غير موجود."
                });

            if (!product.IsActive)
                return BadRequest(new
                {
                    message = "هذا المنتج غير نشط."
                });

            return Json(new
            {
                price = product.Price
            });
        }

        // =========================================================
        // توليد رقم فاتورة احترافي
        // =========================================================

        private async Task<string> GenerateSaleCodeAsync()
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var random =
                    RandomNumberGenerator.GetInt32(
                        1000,
                        9999);

                var code =
                    $"SAL-{DateTime.Now:yyyyMMddHHmmssfff}-{random}";

                var exists =
                    await _context.sales
                        .AnyAsync(x =>
                            x.Salecode == code);

                if (!exists)
                    return code;
            }

            throw new InvalidOperationException(
                "تعذر إنشاء رقم فاتورة فريد."
            );
        }
    }
}
