using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
    /// <summary>
    /// إدارة العملاء.
    /// </summary>
    //[Authorize(Roles = "Admin,SystemManager,Accountant,Cashier")]
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة العملاء
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            search = search?.Trim();

            var query = _context.customers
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

            if (status == "Active")
            {
                query = query.Where(x => x.IsActive);
            }
            else if (status == "Inactive")
            {
                query = query.Where(x => !x.IsActive);
            }

            var customers = await query
                .OrderByDescending(x => x.IsActive)
                .ThenBy(x => x.Name)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;

            ViewBag.TotalCustomers =
                await _context.customers.CountAsync();

            ViewBag.ActiveCustomers =
                await _context.customers.CountAsync(
                    x => x.IsActive);

            ViewBag.InactiveCustomers =
                await _context.customers.CountAsync(
                    x => !x.IsActive);

            return View(customers);
        }

        // =========================================================
        // تفاصيل العميل
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            var customer = await _context.customers
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.CustomerID == id);

            if (customer == null)
                return NotFound();

            var sales = await _context.sales
                .AsNoTracking()
                .Where(x =>
                    x.CustomerID == id)
                .Select(x => new
                {
                    x.SaleID,
                    x.TotalAmount
                })
                .ToListAsync();

            var saleIds = sales
                .Select(x => x.SaleID)
                .ToList();

            var paidAmount =
                saleIds.Count == 0
                    ? 0m
                    : await _context.paymentAllocations
                        .AsNoTracking()
                        .Where(x =>
                            x.InvoiceType == "Sale" &&
                        
                            saleIds.Contains(
                                x.InvoiceID))
                        .SumAsync(x =>
                            (decimal?)x.AllocatedAmount)
                        ?? 0m;

            var salesTotal =
                sales.Sum(x => x.TotalAmount);

            var model =
                new CustomerDetailsViewModel
                {
                    Customer = customer,

                    SalesCount =
                        sales.Count,

                    SalesTotal =
                        salesTotal,

                    PaidAmount =
                        paidAmount,

                    RemainingAmount =
                        Math.Max(
                            0m,
                            salesTotal - paidAmount)
                };

            return View(model);
        }

        // =========================================================
        // إضافة عميل - GET
        // =========================================================

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Customer
            {
                IsActive = true
            });
        }

        // =========================================================
        // إضافة عميل - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Phone,Address,IsActive")]
            Customer customer)
        {
            customer.Name =
                customer.Name?.Trim();

            customer.Phone =
                customer.Phone?.Trim();

            customer.Address =
                customer.Address?.Trim();

            if (string.IsNullOrWhiteSpace(
                    customer.Name))
            {
                ModelState.AddModelError(
                    nameof(customer.Name),
                    "اسم العميل مطلوب.");
            }

            if (!ModelState.IsValid)
                return View(customer);

            _context.customers.Add(customer);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم إضافة العميل بنجاح.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // تعديل العميل - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
                return NotFound();

            var customer =
                await _context.customers.FindAsync(id);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // =========================================================
        // تعديل العميل - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("CustomerID,Name,Phone,Address,IsActive")]
            Customer model)
        {
            if (id != model.CustomerID)
                return NotFound();

            model.Name =
                model.Name?.Trim();

            model.Phone =
                model.Phone?.Trim();

            model.Address =
                model.Address?.Trim();

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "اسم العميل مطلوب.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var customer =
                await _context.customers
                    .FirstOrDefaultAsync(
                        x => x.CustomerID == id);

            if (customer == null)
                return NotFound();

            // تحديث الحقول المسموح بها فقط
            customer.Name = model.Name!;
            customer.Phone = model.Phone;
            customer.Address = model.Address;
            customer.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم تعديل بيانات العميل بنجاح.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // حذف العميل - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
                return NotFound();

            var customer =
                await _context.customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.CustomerID == id);

            if (customer == null)
                return NotFound();

            var hasSales =
                await _context.sales
                    .AnyAsync(x =>
                        x.CustomerID == id);

            ViewBag.HasSales = hasSales;

            return View(customer);
        }

        // =========================================================
        // حذف العميل - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var customer =
                await _context.customers
                    .FirstOrDefaultAsync(
                        x => x.CustomerID == id);

            if (customer == null)
                return NotFound();

            // لا نحذف العميل إذا كان مرتبطاً بفواتير.
            var hasSales =
                await _context.sales
                    .AnyAsync(x =>
                        x.CustomerID == id);

            if (hasSales)
            {
                TempData["ErrorMessage"] =
                    "لا يمكن حذف العميل لأنه مرتبط بفواتير مبيعات. استخدم التعطيل بدلاً من الحذف.";

                return RedirectToAction(nameof(Index));
            }

            _context.customers.Remove(customer);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم حذف العميل بنجاح.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // تفعيل / تعطيل العميل
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var customer =
                await _context.customers
                    .FirstOrDefaultAsync(
                        x => x.CustomerID == id);

            if (customer == null)
                return NotFound();

            customer.IsActive =
                !customer.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                customer.IsActive
                    ? "تم تفعيل العميل."
                    : "تم تعطيل العميل.";

            return RedirectToAction(nameof(Index));
        }
    }
}
