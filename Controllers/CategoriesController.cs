using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    // ============================================================
    // إدارة التصنيفات
    // ============================================================
    //[Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CategoriesController> _logger;
        private readonly IAuditService _audit;

        public CategoriesController(
            ApplicationDbContext context,
            ILogger<CategoriesController> logger,
            IAuditService audit)
        {
            _context = context;
            _logger = logger;
            _audit = audit;
        }

        // ============================================================
        // عرض التصنيفات + البحث
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.categories
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.Name.Contains(search));
            }

            var categories = await query
                .OrderBy(x => x.Name)
                .ToListAsync();

            ViewBag.Search = search;

            return View(categories);
        }

        // ============================================================
        // التفاصيل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var category = await _context.categories
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.CategoryID == id.Value);

            if (category == null)
                return NotFound();

            var productsCount = await _context.products
                .AsNoTracking()
                .CountAsync(x =>
                    x.CategoryID == id.Value);

            ViewBag.ProductsCount = productsCount;

            return View(category);
        }

        // ============================================================
        // فتح شاشة الإضافة
        // ============================================================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Category());
        }

        // ============================================================
        // تنفيذ الإضافة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name")] Category category)
        {
            category.Name =
                category.Name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(category.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "اسم التصنيف مطلوب.");
            }

            if (await _context.categories
                .AnyAsync(x => x.Name == category.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "هذا التصنيف موجود مسبقاً.");
            }

            if (!ModelState.IsValid)
                return View(category);

            try
            {
                _context.categories.Add(category);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "إضافة تصنيف",
                    $"تمت إضافة التصنيف: {category.Name}",
                    "Category",
                    category.CategoryID.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم إضافة التصنيف بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء إضافة تصنيف");

                ModelState.AddModelError(
                    "",
                    "تعذر حفظ التصنيف. قد يكون مستخدماً مسبقاً.");

                return View(category);
            }
        }

        // ============================================================
        // فتح شاشة التعديل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var category = await _context.categories
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.CategoryID == id.Value);

            if (category == null)
                return NotFound();

            return View(category);
        }

        // ============================================================
        // تنفيذ التعديل
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("CategoryID,Name")] Category category)
        {
            if (id != category.CategoryID)
                return NotFound();

            category.Name =
                category.Name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(category.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "اسم التصنيف مطلوب.");
            }

            if (await _context.categories
                .AnyAsync(x =>
                    x.CategoryID != id &&
                    x.Name == category.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "يوجد تصنيف آخر بنفس الاسم.");
            }

            if (!ModelState.IsValid)
                return View(category);

            try
            {
                var existing =
                    await _context.categories
                        .FirstOrDefaultAsync(
                            x => x.CategoryID == id);

                if (existing == null)
                    return NotFound();

                var oldName = existing.Name;

                existing.Name = category.Name;

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "تعديل تصنيف",
                    $"تم تعديل التصنيف من [{oldName}] إلى [{existing.Name}]",
                    "Category",
                    existing.CategoryID.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم تعديل التصنيف بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء تعديل التصنيف");

                ModelState.AddModelError(
                    "",
                    "تعذر تعديل التصنيف.");

                return View(category);
            }
        }

        // ============================================================
        // شاشة تأكيد الحذف
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var category = await _context.categories
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.CategoryID == id.Value);

            if (category == null)
                return NotFound();

            var productsCount =
                await _context.products
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.CategoryID == id.Value);

            ViewBag.ProductsCount =
                productsCount;

            return View(category);
        }

        // ============================================================
        // تنفيذ الحذف
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var category =
                await _context.categories
                    .FirstOrDefaultAsync(
                        x => x.CategoryID == id);

            if (category == null)
                return NotFound();

            var hasProducts =
                await _context.products
                    .AnyAsync(x =>
                        x.CategoryID == id);

            if (hasProducts)
            {
                TempData["ErrorMessage"] =
                    "❌ لا يمكن حذف التصنيف لأنه مرتبط بمنتجات. انقل المنتجات إلى تصنيف آخر أولاً.";

                return RedirectToAction(
                    nameof(Index));
            }

            try
            {
                var categoryName =
                    category.Name;

                _context.categories.Remove(
                    category);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "حذف تصنيف",
                    $"تم حذف التصنيف: {categoryName}",
                    "Category",
                    id.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم حذف التصنيف بنجاح.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء حذف التصنيف");

                TempData["ErrorMessage"] =
                    "❌ تعذر حذف التصنيف.";
            }

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // تسجيل Audit بدون التأثير على العملية الأساسية
        // ============================================================
        private async Task SafeAuditAsync(
            string actionType,
            string description,
            string entityName,
            string? entityId)
        {
            try
            {
                await _audit.LogAsync(
                    actionType,
                    description,
                    entityName,
                    entityId,
                    null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "فشل تسجيل Audit");
            }
        }
    }
}
