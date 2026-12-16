
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModels;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// سجل حركات المخزون.
    ///
    /// هذا السجل للعرض والتدقيق فقط.
    /// لا توجد عمليات Edit/Delete حتى لا يتم تغيير التاريخ
    /// الفعلي للمخزون بعد تسجيل العملية.
    /// </summary>
    //[Authorize(Roles = "Admin,SystemManager,Accountant,WarehouseManager,Cashier")]
    public class StockMovementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StockMovementController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة حركات المخزون
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? productId,
            string? type,
            DateTime? dateFrom,
            DateTime? dateTo)
        {
            search = search?.Trim();

            var query =
                _context.stockMovements
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .AsQueryable();

            // -----------------------------------------------------
            // البحث
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    (x.Product != null &&
                     x.Product.Name.Contains(search))

                    ||

                    (x.Product != null &&
                     x.Product.Barcode != null &&
                     x.Product.Barcode.Contains(search))

                    ||

                    (x.RefTable != null &&
                     x.RefTable.Contains(search)));
            }

            // -----------------------------------------------------
            // المنتج
            // -----------------------------------------------------

            if (productId.HasValue &&
                productId.Value > 0)
            {
                query = query.Where(x =>
                    x.ProductID ==
                    productId.Value);
            }

            // -----------------------------------------------------
            // نوع الحركة
            // -----------------------------------------------------

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(x =>
                    x.Type == type);
            }

            // -----------------------------------------------------
            // من تاريخ
            // -----------------------------------------------------

            if (dateFrom.HasValue)
            {
                query = query.Where(x =>
                    x.Date >=
                    dateFrom.Value.Date);
            }

            // -----------------------------------------------------
            // إلى تاريخ
            // -----------------------------------------------------

            if (dateTo.HasValue)
            {
                var endDate =
                    dateTo.Value.Date.AddDays(1);

                query = query.Where(x =>
                    x.Date < endDate);
            }

            var rawMovements =
                await query
                    .OrderByDescending(x => x.Date)
                    .ToListAsync();

            var movements =
                rawMovements
                    .Select(x =>
                        new StockMovementListItemViewModel
                        {
                            MovementID =
                                x.MovementID,

                            ProductID =
                                x.ProductID,

                            ProductName =
                                x.Product?.Name ??
                                "منتج غير متوفر",

                            Barcode =
                                x.Product?.Barcode ??
                                string.Empty,

                            Quantity =
                                x.Quantity,

                            Type =
                                x.Type ??
                                string.Empty,

                            TypeName =
                                GetMovementName(
                                    x.Type),

                            DirectionName =
                                IsIncomingType(
                                    x.Type)
                                    ? "إضافة"
                                    : "خصم",

                            IsIncoming =
                                IsIncomingType(
                                    x.Type),

                            RefTable =
                                x.RefTable ??
                                string.Empty,

                            RefID =
                                x.RefID,

                            Date =
                                x.Date,

                            UserName =
                                x.User?.FullName ??
                                "غير معروف"
                        })
                    .ToList();

            var model =
                new StockMovementIndexViewModel
                {
                    Search = search,

                    ProductID = productId,

                    Type = type,

                    DateFrom = dateFrom,

                    DateTo = dateTo,

                    Movements =
                        movements,

                    TotalMovements =
                        movements.Count,

                    IncomingQuantity =
                        movements
                            .Where(x =>
                                x.IsIncoming)
                            .Sum(x =>
                                x.Quantity),

                    OutgoingQuantity =
                        movements
                            .Where(x =>
                                !x.IsIncoming)
                            .Sum(x =>
                                x.Quantity)
                };

            return View(model);
        }

        // =========================================================
        // تفاصيل حركة واحدة
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var movement =
                await _context.stockMovements
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.User)
                    .FirstOrDefaultAsync(x =>
                        x.MovementID == id);

            if (movement == null)
                return NotFound();

            return View(movement);
        }

        // =========================================================
        // تحديد حركات الدخول
        // =========================================================

        private static bool IsIncomingType(
            string? type)
        {
            return type switch
            {
                "Purchase" => true,

                "SaleReturn" => true,

                "AdjustmentIn" => true,

                _ => false
            };
        }

        // =========================================================
        // اسم الحركة بالعربي
        // =========================================================

        private static string GetMovementName(
            string? type)
        {
            return type switch
            {
                "Purchase" =>
                    "شراء",

                "CreateSale" =>
                    "بيع",

                "Sale" =>
                    "بيع",

                "SaleReturn" =>
                    "مرتجع مبيعات",

                "PurchaseReturn" =>
                    "مرتجع مشتريات",

                "AdjustmentIn" =>
                    "تسوية جرد - إضافة",

                "AdjustmentOut" =>
                    "تسوية جرد - خصم",

                "CreateProduct" =>
                    "إضافة منتج",

                _ =>
                    type ?? "غير معروف"
            };
        }
    }
}
