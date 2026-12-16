using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;

using System.Security.Cryptography;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إدارة المنتجات.
    /// 
    /// ملاحظة:
    /// المخزون لا يتم تعديله من هنا مباشرة.
    /// التغيير يتم من عمليات الشراء والبيع والمرتجعات والجرد.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,WarehouseManager,Accountant,Cashier")]
    public class ProdectsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProdectsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة المنتجات
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            int? unitId,
            string? status)
        {
            search = search?.Trim();

            var query = _context.products
                .AsNoTracking()
                .AsQueryable();

            // -----------------------------------------------------
            // البحث
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Name.Contains(search) ||
                    (x.Barcode != null &&
                     x.Barcode.Contains(search)) ||
                    (x.SKU != null &&
                     x.SKU.Contains(search)));
            }

            // -----------------------------------------------------
            // التصنيف
            // -----------------------------------------------------

            if (categoryId.HasValue &&
                categoryId.Value > 0)
            {
                query = query.Where(x =>
                    x.CategoryID == categoryId.Value);
            }

            // -----------------------------------------------------
            // الوحدة
            // -----------------------------------------------------

            if (unitId.HasValue &&
                unitId.Value > 0)
            {
                query = query.Where(x =>
                    x.UnitID == unitId.Value);
            }

            // -----------------------------------------------------
            // الحالة
            // -----------------------------------------------------

            if (status == "Active")
            {
                query = query.Where(x => x.IsActive);
            }
            else if (status == "Inactive")
            {
                query = query.Where(x => !x.IsActive);
            }
            else if (status == "Out")
            {
                query = query.Where(x =>
                    !_context.inventories.Any(i =>
                        i.ProductID == x.ProductID &&
                        i.Quantity > 0));
            }

            // -----------------------------------------------------
            // تحويل البيانات إلى ViewModel
            // -----------------------------------------------------

            var products = await query
                .OrderBy(x => x.Name)
                .Select(x =>
                    new ProductListItemViewModel
                    {
                        ProductID = x.ProductID,

                        Name = x.Name,

                        Barcode =
                            x.Barcode ?? string.Empty,

                        SKU =
                            x.SKU ?? string.Empty,

                        CategoryName =
                            _context.categories
                                .Where(c =>
                                    c.CategoryID ==
                                    x.CategoryID)
                                .Select(c => c.Name)
                                .FirstOrDefault()
                            ?? "غير محدد",

                        UnitName =
                            _context.units
                                .Where(u =>
                                    u.UnitID ==
                                    x.UnitID)
                                .Select(u => u.Name)
                                .FirstOrDefault()
                            ?? "غير محدد",

                        Price = x.Price,

                        Cost = x.Cost,

                        Quantity =
                            _context.inventories
                                .Where(i =>
                                    i.ProductID ==
                                    x.ProductID)
                                .Select(i =>
                                    (decimal?)i.Quantity)
                                .FirstOrDefault()
                            ?? 0m,

                        Taxable = x.Taxable,

                        IsActive = x.IsActive
                    })
                .ToListAsync();

            // -----------------------------------------------------
            // الإحصائيات العامة
            // -----------------------------------------------------

            var totalProducts =
                await _context.products.CountAsync();

            var activeProducts =
                await _context.products
                    .CountAsync(x => x.IsActive);

            var inactiveProducts =
                totalProducts -
                activeProducts;

            var outOfStockProducts =
                await _context.products
                    .CountAsync(x =>
                        !_context.inventories
                            .Any(i =>
                                i.ProductID ==
                                x.ProductID &&
                                i.Quantity > 0));

            var totalStockValue =
                products.Sum(x =>
                    x.StockValue);

            // -----------------------------------------------------
            // تجهيز ViewModel
            // -----------------------------------------------------

            var model =
                new ProductIndexViewModel
                {
                    Search = search,

                    CategoryID = categoryId,

                    UnitID = unitId,

                    Status = status,

                    Products = products,

                    TotalProducts = totalProducts,

                    ActiveProducts = activeProducts,

                    InactiveProducts = inactiveProducts,

                    OutOfStockProducts =
                        outOfStockProducts,

                    TotalStockValue =
                        totalStockValue
                };

            await LoadFilterListsAsync(
                categoryId,
                unitId);

            return View(model);
        }

        // =========================================================
        // تفاصيل المنتج
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            var product =
                await _context.products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            if (product == null)
                return NotFound();

            var categoryName =
                await _context.categories
                    .Where(x =>
                        x.CategoryID ==
                        product.CategoryID)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync()
                ?? "غير محدد";

            var unitName =
                await _context.units
                    .Where(x =>
                        x.UnitID ==
                        product.UnitID)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync()
                ?? "غير محدد";

            var inventory =
                await _context.inventories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            var quantity =
                inventory?.Quantity ?? 0m;

            var soldQuantity =
                await _context.saleDetails
                    .Where(x =>
                        x.ProductID == id)
                    .SumAsync(x =>
                        (decimal?)x.Quantity)
                ?? 0m;

            var purchasedQuantity =
                await _context.purchaseDetails
                    .Where(x =>
                        x.ProductID == id)
                    .SumAsync(x =>
                        (decimal?)x.Quantity)
                ?? 0m;

            var movementCount =
                await _context.stockMovements
                    .CountAsync(x =>
                        x.ProductID == id);

            var recentMovements =
                await _context.stockMovements
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .Where(x =>
                        x.ProductID == id)
                    .OrderByDescending(x => x.Date)
                    .Take(15)
                    .ToListAsync();

            var model =
                new ProductDetailsViewModel
                {
                    Product = product,

                    CategoryName =
                        categoryName,

                    UnitName =
                        unitName,

                    InventoryID =
                        inventory?.InventoryID,

                    Quantity =
                        quantity,

                    StockValue =
                        quantity *
                        product.Cost,

                    SoldQuantity =
                        soldQuantity,

                    PurchasedQuantity =
                        purchasedQuantity,

                    MovementCount =
                        movementCount,

                    RecentMovements =
                        recentMovements
                };

            return View(model);
        }

        // =========================================================
        // إنشاء منتج - GET
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> Create()
        {
            await LoadFormListsAsync();

            var model =
                new ProductFormViewModel
                {
                    Barcode =
                        await GenerateBarcodeAsync(),

                    SKU =
                        await GenerateSkuAsync(),

                    Taxable = false,

                    IsActive = true
                };

            return View(model);
        }

        // =========================================================
        // إنشاء منتج - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> Create(
            ProductFormViewModel model)
        {
            NormalizeProductModel(model);

            if (!await ValidateCategoryAndUnitAsync(
                    model))
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            if (!await ValidateUniqueCodesAsync(
                    model))
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            if (!ModelState.IsValid)
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                var now = DateTime.Now;

                var product =
                    new Product
                    {
                        Name =
                            model.Name,

                        Barcode =
                            NormalizeNullable(
                                model.Barcode),

                        SKU =
                            NormalizeNullable(
                                model.SKU),

                        CategoryID =
                            model.CategoryID,

                        UnitID =
                            model.UnitID,

                        Price =
                            model.Price,

                        Cost =
                            model.Cost,

                        Taxable =
                            model.Taxable,

                        IsActive =
                            model.IsActive,

                        CreatedAt =
                            now,

                        UpdatedAt =
                            now
                    };

                _context.products.Add(
                    product);

                await _context.SaveChangesAsync();

                // -------------------------------------------------
                // إنشاء سجل مخزون ابتدائي
                // -------------------------------------------------

                _context.inventories.Add(
                    new Inventory
                    {
                        ProductID =
                            product.ProductID,

                        Quantity =
                            0m,

                        LastUpdated =
                            now
                    });

                // -------------------------------------------------
                // لا نسجل StockMovement بكمية صفر.
                // إنشاء المنتج ليس حركة مخزون.
                // -------------------------------------------------

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"تم إنشاء المنتج «{product.Name}» بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    $"حدث خطأ أثناء حفظ المنتج: {ex.InnerException?.Message ?? ex.Message}");

                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }
        }

        // =========================================================
        // تعديل المنتج - GET
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
                return NotFound();

            var product =
                await _context.products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            if (product == null)
                return NotFound();

            await LoadFormListsAsync(
                product.CategoryID,
                product.UnitID);

            var model =
                new ProductFormViewModel
                {
                    ProductID =
                        product.ProductID,

                    Name =
                        product.Name,

                    Barcode =
                        product.Barcode,

                    SKU =
                        product.SKU,

                    CategoryID =
                        product.CategoryID,

                    UnitID =
                        product.UnitID,

                    Price =
                        product.Price,

                    Cost =
                        product.Cost,

                    Taxable =
                        product.Taxable,

                    IsActive =
                        product.IsActive
                };

            return View(model);
        }

        // =========================================================
        // تعديل المنتج - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> Edit(
            ProductFormViewModel model)
        {
            NormalizeProductModel(model);

            var product =
                await _context.products
                    .FirstOrDefaultAsync(x =>
                        x.ProductID ==
                        model.ProductID);

            if (product == null)
                return NotFound();

            if (!await ValidateCategoryAndUnitAsync(
                    model))
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            if (!await ValidateUniqueCodesAsync(
                    model,
                    model.ProductID))
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            if (!ModelState.IsValid)
            {
                await LoadFormListsAsync(
                    model.CategoryID,
                    model.UnitID);

                return View(model);
            }

            // -----------------------------------------------------
            // تحديث الحقول المسموح بها فقط
            // -----------------------------------------------------

            product.Name =
                model.Name;

            product.Barcode =
                NormalizeNullable(
                    model.Barcode);

            product.SKU =
                NormalizeNullable(
                    model.SKU);

            product.CategoryID =
                model.CategoryID;

            product.UnitID =
                model.UnitID;

            product.Price =
                model.Price;

            product.Cost =
                model.Cost;

            product.Taxable =
                model.Taxable;

            product.IsActive =
                model.IsActive;

            product.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"تم تعديل المنتج «{product.Name}» بنجاح.";

            return RedirectToAction(
                nameof(Details),
                new
                {
                    id = product.ProductID
                });
        }

        // =========================================================
        // حذف المنتج - GET
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
                return NotFound();

            var product =
                await _context.products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            if (product == null)
                return NotFound();

            var hasSales =
                await _context.saleDetails
                    .AnyAsync(x =>
                        x.ProductID == id);

            var hasPurchases =
                await _context.purchaseDetails
                    .AnyAsync(x =>
                        x.ProductID == id);

            var hasRealMovements =
                await _context.stockMovements
                    .AnyAsync(x =>
                        x.ProductID == id &&
                        x.Quantity != 0);

            var inventory =
                await _context.inventories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            var hasStock =
                inventory != null &&
                inventory.Quantity != 0;

            ViewBag.CanDelete =
                !hasSales &&
                !hasPurchases &&
                !hasRealMovements &&
                !hasStock;

            ViewBag.HasHistory =
                hasSales ||
                hasPurchases ||
                hasRealMovements;

            return View(product);
        }

        // =========================================================
        // حذف المنتج - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var product =
                await _context.products
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            if (product == null)
                return NotFound();

            var hasSales =
                await _context.saleDetails
                    .AnyAsync(x =>
                        x.ProductID == id);

            var hasPurchases =
                await _context.purchaseDetails
                    .AnyAsync(x =>
                        x.ProductID == id);

            var hasRealMovements =
                await _context.stockMovements
                    .AnyAsync(x =>
                        x.ProductID == id &&
                        x.Quantity != 0);

            var inventory =
                await _context.inventories
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            var hasStock =
                inventory != null &&
                inventory.Quantity != 0;

            if (hasSales ||
                hasPurchases ||
                hasRealMovements ||
                hasStock)
            {
                TempData["ErrorMessage"] =
                    "لا يمكن حذف المنتج لأنه مرتبط بسجلات تشغيلية. استخدم تعطيل المنتج بدلاً من الحذف.";

                return RedirectToAction(
                    nameof(Index));
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                if (inventory != null)
                {
                    _context.inventories.Remove(
                        inventory);
                }

                _context.products.Remove(
                    product);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"تم حذف المنتج «{product.Name}» بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    $"تعذر حذف المنتج: {ex.InnerException?.Message ?? ex.Message}";

                return RedirectToAction(
                    nameof(Index));
            }
        }

        // =========================================================
        // تفعيل / تعطيل المنتج
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var product =
                await _context.products
                    .FirstOrDefaultAsync(x =>
                        x.ProductID == id);

            if (product == null)
                return NotFound();

            product.IsActive =
                !product.IsActive;

            product.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                product.IsActive
                    ? $"تم تفعيل المنتج «{product.Name}»."
                    : $"تم تعطيل المنتج «{product.Name}».";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // تحميل التصنيفات والوحدات
        // =========================================================

        private async Task LoadFormListsAsync(
            int? selectedCategory = null,
            int? selectedUnit = null)
        {
            var categories =
                await _context.categories
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            var units =
                await _context.units
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Categories =
                new SelectList(
                    categories,
                    "CategoryID",
                    "Name",
                    selectedCategory);

            ViewBag.Units =
                new SelectList(
                    units,
                    "UnitID",
                    "Name",
                    selectedUnit);
        }

        // =========================================================
        // قوائم الفلترة
        // =========================================================

        private async Task LoadFilterListsAsync(
            int? selectedCategory,
            int? selectedUnit)
        {
            var categories =
                await _context.categories
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            var units =
                await _context.units
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Categories =
                new SelectList(
                    categories,
                    "CategoryID",
                    "Name",
                    selectedCategory);

            ViewBag.Units =
                new SelectList(
                    units,
                    "UnitID",
                    "Name",
                    selectedUnit);
        }

        // =========================================================
        // تحقق من التصنيف والوحدة
        // =========================================================

        private async Task<bool> ValidateCategoryAndUnitAsync(
            ProductFormViewModel model)
        {
            var categoryExists =
                await _context.categories
                    .AnyAsync(x =>
                        x.CategoryID ==
                        model.CategoryID);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryID),
                    "التصنيف المحدد غير موجود.");
            }

            var unitExists =
                await _context.units
                    .AnyAsync(x =>
                        x.UnitID ==
                        model.UnitID);

            if (!unitExists)
            {
                ModelState.AddModelError(
                    nameof(model.UnitID),
                    "الوحدة المحددة غير موجودة.");
            }

            return
                categoryExists &&
                unitExists;
        }

        // =========================================================
        // التحقق من عدم تكرار Barcode / SKU
        // =========================================================

        private async Task<bool> ValidateUniqueCodesAsync(
            ProductFormViewModel model,
            int? ignoreProductId = null)
        {
            if (!string.IsNullOrWhiteSpace(model.Barcode))
            {
                var barcodeQuery =
                    _context.products
                        .Where(x =>
                            x.Barcode ==
                            model.Barcode);

                if (ignoreProductId.HasValue)
                {
                    barcodeQuery =
                        barcodeQuery.Where(x =>
                            x.ProductID !=
                            ignoreProductId.Value);
                }

                if (await barcodeQuery.AnyAsync())
                {
                    ModelState.AddModelError(
                        nameof(model.Barcode),
                        "الباركود مستخدم بالفعل.");
                }
            }

            if (!string.IsNullOrWhiteSpace(model.SKU))
            {
                var skuQuery =
                    _context.products
                        .Where(x =>
                            x.SKU == model.SKU);

                if (ignoreProductId.HasValue)
                {
                    skuQuery =
                        skuQuery.Where(x =>
                            x.ProductID !=
                            ignoreProductId.Value);
                }

                if (await skuQuery.AnyAsync())
                {
                    ModelState.AddModelError(
                        nameof(model.SKU),
                        "رمز SKU مستخدم بالفعل.");
                }
            }

            return ModelState.IsValid;
        }

        // =========================================================
        // توليد Barcode داخلي فريد
        // =========================================================

        private async Task<string> GenerateBarcodeAsync()
        {
            for (int i = 0; i < 30; i++)
            {
                var number =
                    DateTime.UtcNow.Ticks %
                    1_000_000_000_000L;

                var barcode =
                    "2" +
                    number.ToString("D12");

                var exists =
                    await _context.products
                        .AnyAsync(x =>
                            x.Barcode ==
                            barcode);

                if (!exists)
                    return barcode;
            }

            throw new InvalidOperationException(
                "تعذر إنشاء باركود فريد.");
        }

        // =========================================================
        // توليد SKU فريد
        // =========================================================

        private async Task<string> GenerateSkuAsync()
        {
            for (int i = 0; i < 30; i++)
            {
                var random =
                    RandomNumberGenerator.GetInt32(
                        1000,
                        9999);

                var sku =
                    $"SKU-{DateTime.Now:yyyyMMddHHmmssfff}-{random}";

                var exists =
                    await _context.products
                        .AnyAsync(x =>
                            x.SKU == sku);

                if (!exists)
                    return sku;
            }

            throw new InvalidOperationException(
                "تعذر إنشاء SKU فريد.");
        }

        // =========================================================
        // تنظيف نموذج المنتج
        // =========================================================

        private static void NormalizeProductModel(
            ProductFormViewModel model)
        {
            model.Name =
                model.Name?.Trim() ??
                string.Empty;

            model.Barcode =
                NormalizeNullable(
                    model.Barcode);

            model.SKU =
                NormalizeNullable(
                    model.SKU);

            if (model.Price < 0)
            {
                model.Price = 0;
            }

            if (model.Cost < 0)
            {
                model.Cost = 0;
            }
        }

        private static string? NormalizeNullable(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            return value.Trim();
        }
    }
}

