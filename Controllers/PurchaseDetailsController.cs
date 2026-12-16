using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// عرض تفاصيل المشتريات.
    /// لا يتم إنشاء أو تعديل تفاصيل بشكل مستقل.
    /// التفاصيل تنشأ مع فاتورة الشراء.
    /// </summary>
    //[Authorize(Roles = "Admin,SystemManager,Accountant,WarehouseManager,Cashier")]
    public class PurchaseDetailsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PurchaseDetailsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة التفاصيل
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            int? purchaseId,
            string? search)
        {
            search = search?.Trim();

            var query =
                _context.purchaseDetails
                    .AsNoTracking()
                    .Include(x => x.Purchase)
                    .Include(x => x.Product)
                    .AsQueryable();

            if (purchaseId.HasValue &&
                purchaseId.Value > 0)
            {
                query = query.Where(x =>
                    x.PurchaseID ==
                    purchaseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    (x.Purchase != null &&
                     x.Purchase.Purchasecode.Contains(search))

                    ||

                    (x.Product != null &&
                     x.Product.Name.Contains(search))

                    ||

                    (x.Product != null &&
                     x.Product.Barcode != null &&
                     x.Product.Barcode.Contains(search)));
            }

            var details =
                await query
                    .OrderByDescending(x =>
                        x.PurchaseID)
                    .ThenBy(x => x.ID)
                    .ToListAsync();

            ViewBag.PurchaseId =
                purchaseId;

            ViewBag.Search =
                search;

            return View(details);
        }
    }
}
