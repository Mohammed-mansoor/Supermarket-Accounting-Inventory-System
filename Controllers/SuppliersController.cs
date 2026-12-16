using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إدارة الموردين.
    /// </summary>
   // [Authorize(Roles = "Admin,SystemManager,Accountant,WarehouseManager,Cashier")]
    public class SuppliersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SuppliersController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة الموردين
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            search = search?.Trim();

            var query =
                _context.suppliers
                    .AsNoTracking()
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Name.Contains(search) ||
                    (x.Phone != null &&
                     x.Phone.Contains(search)) ||
                    (x.Address != null &&
                     x.Address.Contains(search)));
            }

            var suppliers =
                await query
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Search =
                search;

            ViewBag.TotalSuppliers =
                await _context.suppliers
                    .CountAsync();

            ViewBag.SuppliersWithPurchases =
                await _context.purchases
                    .Select(x => x.SupplierID)
                    .Distinct()
                    .CountAsync();

            return View(suppliers);
        }

        // =========================================================
        // تفاصيل المورد
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var supplier =
                await _context.suppliers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.SupplierID == id);

            if (supplier == null)
                return NotFound();

            var purchases =
                await _context.purchases
                    .AsNoTracking()
                    .Where(x =>
                        x.SupplierID == id)
                    .OrderByDescending(x =>
                        x.Date)
                    .ToListAsync();

            var purchaseIds =
                purchases
                    .Select(x =>
                        x.PurchaseID)
                    .ToList();

            var paidAmount =
                purchaseIds.Count == 0
                    ? 0m
                    : await _context.paymentAllocations
                        .AsNoTracking()
                        .Where(x =>
                            x.InvoiceType == "Purchase" &&
                            purchaseIds.Contains(
                                x.InvoiceID))
                        .SumAsync(x =>
                            (decimal?)x.AllocatedAmount)
                        ?? 0m;

            var purchasesTotal =
                purchases.Sum(x =>
                    x.TotalAmount);

            var model =
                new SupplierDetailsViewModel
                {
                    Supplier =
                        supplier,

                    Purchases =
                        purchases,

                    PurchaseCount =
                        purchases.Count,

                    PurchasesTotal =
                        purchasesTotal,

                    PaidAmount =
                        paidAmount,

                    RemainingAmount =
                        Math.Max(
                            0m,
                            purchasesTotal -
                            paidAmount)
                };

            return View(model);
        }

        // =========================================================
        // إضافة مورد - GET
        // =========================================================

        [HttpGet]
        public IActionResult Create()
        {
            return View(
                new Supplier());
        }

        // =========================================================
        // إضافة مورد - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(
                "Name,Phone,Address")]
            Supplier supplier)
        {
            supplier.Name =
                supplier.Name?.Trim();

            supplier.Phone =
                supplier.Phone?.Trim();

            supplier.Address =
                supplier.Address?.Trim();

            if (string.IsNullOrWhiteSpace(
                    supplier.Name))
            {
                ModelState.AddModelError(
                    nameof(supplier.Name),
                    "اسم المورد مطلوب.");
            }

            if (!ModelState.IsValid)
                return View(supplier);

            var duplicate =
                await _context.suppliers
                    .AnyAsync(x =>
                        x.Name == supplier.Name);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(supplier.Name),
                    "يوجد مورد بهذا الاسم بالفعل.");

                return View(supplier);
            }

            _context.suppliers.Add(
                supplier);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم إضافة المورد بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // تعديل المورد - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Edit(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var supplier =
                await _context.suppliers
                    .FindAsync(id);

            if (supplier == null)
                return NotFound();

            return View(supplier);
        }

        // =========================================================
        // تعديل المورد - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind(
                "SupplierID,Name,Phone,Address")]
            Supplier model)
        {
            if (id != model.SupplierID)
                return NotFound();

            model.Name =
                model.Name?.Trim();

            model.Phone =
                model.Phone?.Trim();

            model.Address =
                model.Address?.Trim();

            if (string.IsNullOrWhiteSpace(
                    model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "اسم المورد مطلوب.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var supplier =
                await _context.suppliers
                    .FirstOrDefaultAsync(x =>
                        x.SupplierID == id);

            if (supplier == null)
                return NotFound();

            var duplicate =
                await _context.suppliers
                    .AnyAsync(x =>
                        x.SupplierID != id &&
                        x.Name == model.Name);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "يوجد مورد آخر بهذا الاسم.");

                return View(model);
            }

            supplier.Name =
                model.Name!;

            supplier.Phone =
                model.Phone;

            supplier.Address =
                model.Address;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم تعديل بيانات المورد بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // حذف المورد - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Delete(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var supplier =
                await _context.suppliers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.SupplierID == id);

            if (supplier == null)
                return NotFound();

            var hasPurchases =
                await _context.purchases
                    .AnyAsync(x =>
                        x.SupplierID == id);

            ViewBag.HasPurchases =
                hasPurchases;

            return View(supplier);
        }

        // =========================================================
        // حذف المورد - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var supplier =
                await _context.suppliers
                    .FirstOrDefaultAsync(x =>
                        x.SupplierID == id);

            if (supplier == null)
                return NotFound();

            var hasPurchases =
                await _context.purchases
                    .AnyAsync(x =>
                        x.SupplierID == id);

            if (hasPurchases)
            {
                TempData["ErrorMessage"] =
                    "لا يمكن حذف المورد لأنه مرتبط بفواتير شراء. استخدم المورد في السجلات ولا تحذفه.";

                return RedirectToAction(
                    nameof(Index));
            }

            _context.suppliers.Remove(
                supplier);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم حذف المورد بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }
    }
}
