using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Security.Claims;

namespace Suppermaket.Controllers
{
    //[Authorize(Roles =
    //    "Admin,SystemManager,WarehouseManager,Accountant")]
    public class InventoryAdjustmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IAuditService _audit;

        public InventoryAdjustmentController(
            ApplicationDbContext context,
            IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        // ============================================================
        // تقرير تسويات الجرد
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? adjustmentType,
            DateTime? fromDate,
            DateTime? toDate,
            int page = 1)
        {
            const int pageSize = 25;

            if (page < 1)
                page = 1;

            var query =
                _context.Set<InventoryAdjustment>()
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .AsQueryable();

            // --------------------------------------------------------
            // بحث شامل
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query =
                    query.Where(x =>
                        x.Product.Name.Contains(search) ||
                        (x.Product.Barcode != null &&
                         x.Product.Barcode.Contains(search)) ||
                        x.Reason.Contains(search) ||
                        (x.RefNo != null &&
                         x.RefNo.Contains(search)) ||
                        x.AdjustmentType.Contains(search) ||
                        x.User.UserName!.Contains(search));
            }

            // --------------------------------------------------------
            // نوع التسوية
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(
                adjustmentType))
            {
                query =
                    query.Where(
                        x => x.AdjustmentType ==
                             adjustmentType);
            }

            // --------------------------------------------------------
            // التاريخ
            // --------------------------------------------------------

            if (fromDate.HasValue)
            {
                var start =
                    fromDate.Value.Date;

                query =
                    query.Where(
                        x => x.Date >= start);
            }

            if (toDate.HasValue)
            {
                var end =
                    toDate.Value.Date.AddDays(1);

                query =
                    query.Where(
                        x => x.Date < end);
            }

            var totalCount =
                await query.CountAsync();

            var totalPages =
                Math.Max(
                    1,
                    (int)Math.Ceiling(
                        totalCount /
                        (double)pageSize));

            if (page > totalPages)
                page = totalPages;

            var rows =
                await query
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(
                        x => x.InventoryAdjustmentID)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(x =>
                        new InventoryAdjustmentRowVM
                        {
                            ID =
                                x.InventoryAdjustmentID,

                            ProductName =
                                x.Product.Name,

                            Barcode =
                                x.Product.Barcode,

                            BookQuantity =
                                x.BookQuantity,

                            ActualQuantity =
                                x.ActualQuantity,

                            Difference =
                                x.Difference,

                            AdjustmentType =
                                x.AdjustmentType,

                            Reason =
                                x.Reason,

                            RefNo =
                                x.RefNo,

                            Date =
                                x.Date,

                            UserName =
                                x.User.UserName ?? "-"
                        })
                    .ToListAsync();

            var model =
                new InventoryAdjustmentIndexVM
                {
                    Rows = rows,

                    Search = search,

                    AdjustmentType =
                        adjustmentType,

                    FromDate = fromDate,

                    ToDate = toDate,

                    Page = page,

                    PageSize = pageSize,

                    TotalCount = totalCount,

                    TotalPages = totalPages
                };

            return View(model);
        }

        // ============================================================
        // شاشة إنشاء تسوية
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var products =
                await _context.products
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .Select(x =>
                        new InventoryAdjustmentProductVM
                        {
                            ProductID =
                                x.ProductID,

                            ProductName =
                                x.Name,

                            Barcode =
                                x.Barcode,

                            CurrentQuantity =
                                _context.inventories
                                    .Where(i =>
                                        i.ProductID ==
                                        x.ProductID)
                                    .Select(i =>
                                        (decimal?)i.Quantity)
                                    .FirstOrDefault()
                                ?? 0m
                        })
                    .ToListAsync();

            return View(
                new InventoryAdjustmentCreateVM
                {
                    Products = products
                });
        }

        // ============================================================
        // تنفيذ التسوية
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            InventoryAdjustmentCreateVM model)
        {
            if (model.ActualQuantity < 0)
            {
                ModelState.AddModelError(
                    "ActualQuantity",
                    "الكمية الفعلية لا يمكن أن تكون سالبة.");
            }

            if (!ModelState.IsValid)
            {
                await LoadProductsAsync(model);

                return View(model);
            }

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                ModelState.AddModelError(
                    "",
                    "لا يوجد مستخدم مسجل دخول.");

                await LoadProductsAsync(model);

                return View(model);
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                // ----------------------------------------------------
                // المنتج
                // ----------------------------------------------------

                var product =
                    await _context.products
                        .FirstOrDefaultAsync(
                            x =>
                                x.ProductID ==
                                model.ProductID &&
                                x.IsActive);

                if (product == null)
                {
                    ModelState.AddModelError(
                        "ProductID",
                        "المنتج غير موجود أو غير نشط.");

                    await transaction.RollbackAsync();

                    await LoadProductsAsync(model);

                    return View(model);
                }

                // ----------------------------------------------------
                // المخزون
                // ----------------------------------------------------

                var inventory =
                    await _context.inventories
                        .FirstOrDefaultAsync(
                            x =>
                                x.ProductID ==
                                model.ProductID);

                if (inventory == null)
                {
                    inventory =
                        new Inventory
                        {
                            ProductID =
                                model.ProductID,

                            Quantity = 0m,

                            LastUpdated =
                                DateTime.Now
                        };

                    _context.inventories.Add(
                        inventory);

                    await _context.SaveChangesAsync();
                }

                var bookQuantity =
                    inventory.Quantity;

                var difference =
                    model.ActualQuantity -
                    bookQuantity;

                // ----------------------------------------------------
                // لا تسجل تسوية بدون فرق
                // ----------------------------------------------------

                if (difference == 0)
                {
                    ModelState.AddModelError(
                        "",
                        "الكمية الفعلية تساوي الكمية الدفترية، ولا توجد تسوية.");

                    await transaction.RollbackAsync();

                    await LoadProductsAsync(model);

                    return View(model);
                }

                // ----------------------------------------------------
                // نوع التسوية
                // ----------------------------------------------------

                var adjustmentType =
                    difference > 0
                        ? "زيادة جرد"
                        : "نقص جرد";

                // ----------------------------------------------------
                // سجل التسوية
                // ----------------------------------------------------

                var adjustment =
                    new InventoryAdjustment
                    {
                        ProductID =
                            model.ProductID,

                        BookQuantity =
                            bookQuantity,

                        ActualQuantity =
                            model.ActualQuantity,

                        Difference =
                            difference,

                        AdjustmentType =
                            adjustmentType,

                        Reason =
                            model.Reason.Trim(),

                        Notes =
                            string.IsNullOrWhiteSpace(
                                model.Notes)
                                ? null
                                : model.Notes.Trim(),

                        Date =
                            DateTime.Now,

                        UserID =
                            userId
                    };

                _context.Set<InventoryAdjustment>()
                    .Add(adjustment);

                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // الرقم المرجعي
                // ----------------------------------------------------

                adjustment.RefNo =
                    $"ADJ-{adjustment.InventoryAdjustmentID}";

                // ----------------------------------------------------
                // تحديث المخزون إلى الكمية الفعلية
                // ----------------------------------------------------

                inventory.Quantity =
                    model.ActualQuantity;

                inventory.LastUpdated =
                    DateTime.Now;

                // ----------------------------------------------------
                // حركة المخزون
                // ----------------------------------------------------

                var movement =
                    new StockMovement
                    {
                        ProductID =
                            model.ProductID,

                        Quantity =
                            Math.Abs(difference),

                        Type =
                            difference > 0
                                ? "InventoryAdjustmentIn"
                                : "InventoryAdjustmentOut",

                        RefTable =
                            "InventoryAdjustment",

                        RefID =
                            adjustment.InventoryAdjustmentID,

                        Date =
                            DateTime.Now,

                        UserID =
                            userId
                    };

                _context.stockMovements.Add(
                    movement);

                // ----------------------------------------------------
                // التأكد من حسابات فروقات الجرد
                // ----------------------------------------------------

                await EnsureAdjustmentAccountsAsync();

                // ----------------------------------------------------
                // الحسابات
                //
                // 1300 = المخزون
                // 6400 = أرباح فروقات الجرد
                // 7230 = خسائر فروقات الجرد
                // ----------------------------------------------------

                int debitAccountId;

                int creditAccountId;

                string journalDescription;

                if (difference > 0)
                {
                    // زيادة الجرد
                    debitAccountId = 1300;

                    creditAccountId = 6400;

                    journalDescription =
                        $"زيادة جرد للصنف {product.Name}";
                }
                else
                {
                    // نقص الجرد
                    debitAccountId = 7230;

                    creditAccountId = 1300;

                    journalDescription =
                        $"نقص جرد للصنف {product.Name}";
                }

                // ----------------------------------------------------
                // قيد اليومية
                // ----------------------------------------------------

                var journal =
                    new JournalEntry
                    {
                        Date =
                            adjustment.Date,

                        Description =
                            journalDescription,

                        RefNo =
                            adjustment.RefNo,

                        CreatedBy =
                            userId
                    };

                _context.journalEntries.Add(
                    journal);

                await _context.SaveChangesAsync();

                _context.journalDetails.AddRange(

                    new JournalDetail
                    {
                        EntryID =
                            journal.EntryID,

                        AccountID =
                            debitAccountId,

                        Debit =
                            Math.Abs(difference) *
                            (difference > 0
                                ? product.Cost
                                : product.Cost),

                        Credit = 0m
                    },

                    new JournalDetail
                    {
                        EntryID =
                            journal.EntryID,

                        AccountID =
                            creditAccountId,

                        Debit = 0m,

                        Credit =
                            Math.Abs(difference) *
                            product.Cost
                    });

                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // تسجيل Audit واضح
                // ----------------------------------------------------

                await _audit.LogAsync(
                    "تسوية جرد",
                    $"تسوية جرد للصنف {product.Name}: الدفتري {bookQuantity:N2}، الفعلي {model.ActualQuantity:N2}، الفرق {difference:N2}",
                    "InventoryAdjustment",
                    adjustment.InventoryAdjustmentID
                        .ToString());

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"✅ تمت تسوية جرد الصنف {product.Name} بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    $"حدث خطأ أثناء تنفيذ تسوية الجرد: {ex.Message}");

                await LoadProductsAsync(model);

                return View(model);
            }
        }

        // ============================================================
        // تفاصيل التسوية
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id)
        {
            var adjustment =
                await _context
                    .Set<InventoryAdjustment>()
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .FirstOrDefaultAsync(
                        x =>
                            x.InventoryAdjustmentID ==
                            id);

            if (adjustment == null)
                return NotFound();

            return View(adjustment);
        }

        // ============================================================
        // تحميل المنتجات
        // ============================================================

        private async Task LoadProductsAsync(
            InventoryAdjustmentCreateVM model)
        {
            model.Products =
                await _context.products
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .Select(x =>
                        new InventoryAdjustmentProductVM
                        {
                            ProductID =
                                x.ProductID,

                            ProductName =
                                x.Name,

                            Barcode =
                                x.Barcode,

                            CurrentQuantity =
                                _context.inventories
                                    .Where(i =>
                                        i.ProductID ==
                                        x.ProductID)
                                    .Select(i =>
                                        (decimal?)i.Quantity)
                                    .FirstOrDefault()
                                ?? 0m
                        })
                    .ToListAsync();
        }

        // ============================================================
        // إنشاء حسابات فروقات الجرد إن لم تكن موجودة
        // ============================================================

        private async Task
            EnsureAdjustmentAccountsAsync()
        {
            var gainExists =
                await _context.chartOfAccounts
                    .AnyAsync(
                        x => x.AccountID == 6400);

            var lossExists =
                await _context.chartOfAccounts
                    .AnyAsync(
                        x => x.AccountID == 7230);

            if (!gainExists)
            {
                _context.chartOfAccounts.Add(
                    new ChartOfAccount
                    {
                        AccountID = 6400,

                        Code = "6400",

                        Name =
                            "أرباح فروقات الجرد",

                        Type = "Revenue",

                        ParentID = 6000
                    });
            }

            if (!lossExists)
            {
                _context.chartOfAccounts.Add(
                    new ChartOfAccount
                    {
                        AccountID = 7230,

                        Code = "7230",

                        Name =
                            "خسائر فروقات الجرد",

                        Type = "Expense",

                        ParentID = 7200
                    });
            }

            if (!gainExists || !lossExists)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}