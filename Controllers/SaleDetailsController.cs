using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// عرض تفاصيل فواتير المبيعات.
    /// لا يتم إنشاء أو تعديل تفاصيل بشكل منفصل،
    /// لأن ذلك يجب أن يتم من خلال فاتورة البيع.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant,Cashier")]
    public class SaleDetailsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SaleDetailsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة تفاصيل المبيعات
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            int? saleId,
            string? search)
        {
            search = search?.Trim();

            var query = _context.saleDetails
                .AsNoTracking()
                .Include(x => x.SaleIMP)
                .Include(x => x.Product)
                .AsQueryable();

            // عرض تفاصيل فاتورة محددة
            if (saleId.HasValue && saleId.Value > 0)
            {
                query = query.Where(x =>
                    x.SaleID == saleId.Value);
            }

            // البحث
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    (x.SaleIMP != null &&
                     x.SaleIMP.Salecode.Contains(search))
                    ||
                    (x.Product != null &&
                     x.Product.Name.Contains(search))
                    ||
                    (x.Product != null &&
                     x.Product.Barcode != null &&
                     x.Product.Barcode.Contains(search)));
            }

            var details = await query
                .OrderByDescending(x => x.SaleID)
                .ThenBy(x => x.ID)
                .ToListAsync();

            ViewBag.SaleId = saleId;
            ViewBag.Search = search;

            return View(details);
        }
    }
}