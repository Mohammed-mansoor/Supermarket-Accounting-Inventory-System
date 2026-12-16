
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;


namespace Suppermaket.Controllers
{
    /// <summary>
    /// عرض المخزون.
    ///
    /// لا يتم تعديل الكمية من CRUD مباشر.
    /// التعديل يكون عن طريق:
    /// شراء - بيع - مرتجع - جرد/تسوية مستقبلية.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant,WarehouseManager,Cashier")]
    public class InventoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة المخزون
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            search = search?.Trim();

            var query =
                _context.inventories
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Product != null &&
                    (
                        x.Product.Name.Contains(search) ||
                        (x.Product.Barcode != null &&
                         x.Product.Barcode.Contains(search)) ||
                        (x.Product.SKU != null &&
                         x.Product.SKU.Contains(search))
                    ));
            }

            if (status == "Out")
            {
                query = query.Where(x =>
                    x.Quantity <= 0);
            }
            else if (status == "Available")
            {
                query = query.Where(x =>
                    x.Quantity > 0);
            }

            var inventories =
                await query
                    .OrderBy(x =>
                        x.Product!.Name)
                    .Select(x =>
                        new InventoryListItemViewModel
                        {
                            InventoryID =
                                x.InventoryID,

                            ProductID =
                                x.ProductID,

                            ProductName =
                                x.Product != null
                                    ? x.Product.Name
                                    : "منتج غير متوفر",

                            Barcode =
                                x.Product != null &&
                                x.Product.Barcode != null
                                    ? x.Product.Barcode
                                    : string.Empty,

                            Quantity =
                                x.Quantity,

                            Cost =
                                x.Product != null
                                    ? x.Product.Cost
                                    : 0m,

                            LastUpdated =
                                x.LastUpdated
                        })
                    .ToListAsync();

            var model =
                new InventoryIndexViewModel
                {
                    Search = search,

                    Status = status,

                    Inventories =
                        inventories,

                    TotalItems =
                        await _context.inventories
                            .CountAsync(),

                    OutOfStockItems =
                        await _context.inventories
                            .CountAsync(x =>
                                x.Quantity <= 0),

                    TotalStockValue =
                        inventories.Sum(x =>
                            x.StockValue)
                };

            return View(model);
        }

        // =========================================================
        // تفاصيل المخزون
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            var inventory =
                await _context.inventories
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .FirstOrDefaultAsync(x =>
                        x.InventoryID == id);

            if (inventory == null)
                return NotFound();

            var recentMovements =
                await _context.stockMovements
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .Where(x =>
                        x.ProductID ==
                        inventory.ProductID)
                    .OrderByDescending(x =>
                        x.Date)
                    .Take(20)
                    .ToListAsync();

            var cost =
                inventory.Product?.Cost ?? 0m;

            var model =
                new InventoryDetailsViewModel
                {
                    Inventory =
                        inventory,

                    StockValue =
                        inventory.Quantity *
                        cost,

                    RecentMovements =
                        recentMovements
                };

            return View(model);
        }
    }
}
