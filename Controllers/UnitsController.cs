using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    // ============================================================
    // إدارة الوحدات
    // ============================================================
    //[Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
    public class UnitsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UnitsController> _logger;
        private readonly IAuditService _audit;

        public UnitsController(
            ApplicationDbContext context,
            ILogger<UnitsController> logger,
            IAuditService audit)
        {
            _context = context;
            _logger = logger;
            _audit = audit;
        }

        // ============================================================
        // القائمة + البحث
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var query =
                _context.units
                    .AsNoTracking()
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.Name.Contains(search) ||
                    x.Code.Contains(search));
            }

            var units =
                await query
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Search = search;

            return View(units);
        }

        // ============================================================
        // التفاصيل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Details(
            int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var unit =
                await _context.units
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.UnitID == id.Value);

            if (unit == null)
                return NotFound();

            var productsCount =
                await _context.products
                    .AsNoTracking()
                    .CountAsync(
                        x => x.UnitID == id.Value);

            var conversionsCount =
                await _context.unitConversions
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.FromUnitID == id.Value ||
                            x.ToUnitID == id.Value);

            ViewBag.ProductsCount =
                productsCount;

            ViewBag.ConversionsCount =
                conversionsCount;

            return View(unit);
        }

        // ============================================================
        // فتح شاشة الإضافة
        // ============================================================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Unit());
        }

        // ============================================================
        // حفظ الوحدة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Code,Name")] Unit unit)
        {
            unit.Code =
                unit.Code?.Trim() ?? string.Empty;

            unit.Name =
                unit.Name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(unit.Code))
            {
                ModelState.AddModelError(
                    "Code",
                    "كود الوحدة مطلوب.");
            }

            if (string.IsNullOrWhiteSpace(unit.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "اسم الوحدة مطلوب.");
            }

            if (await _context.units
                .AnyAsync(x =>
                    x.Code == unit.Code))
            {
                ModelState.AddModelError(
                    "Code",
                    "كود الوحدة مستخدم مسبقاً.");
            }

            if (!ModelState.IsValid)
                return View(unit);

            try
            {
                _context.units.Add(unit);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "إضافة وحدة",
                    $"تمت إضافة الوحدة {unit.Code} - {unit.Name}",
                    "Unit",
                    unit.UnitID.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم إنشاء الوحدة بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء إنشاء الوحدة");

                ModelState.AddModelError(
                    "",
                    "تعذر حفظ الوحدة.");

                return View(unit);
            }
        }

        // ============================================================
        // فتح شاشة التعديل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Edit(
            int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var unit =
                await _context.units
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.UnitID == id.Value);

            if (unit == null)
                return NotFound();

            return View(unit);
        }

        // ============================================================
        // تنفيذ التعديل
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("UnitID,Code,Name")] Unit unit)
        {
            if (id != unit.UnitID)
                return NotFound();

            unit.Code =
                unit.Code?.Trim() ?? string.Empty;

            unit.Name =
                unit.Name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(unit.Code))
            {
                ModelState.AddModelError(
                    "Code",
                    "كود الوحدة مطلوب.");
            }

            if (string.IsNullOrWhiteSpace(unit.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "اسم الوحدة مطلوب.");
            }

            if (await _context.units
                .AnyAsync(x =>
                    x.UnitID != id &&
                    x.Code == unit.Code))
            {
                ModelState.AddModelError(
                    "Code",
                    "كود الوحدة مستخدم مسبقاً.");
            }

            if (!ModelState.IsValid)
                return View(unit);

            try
            {
                var existing =
                    await _context.units
                        .FirstOrDefaultAsync(
                            x => x.UnitID == id);

                if (existing == null)
                    return NotFound();

                var oldValue =
                    $"{existing.Code} - {existing.Name}";

                existing.Code =
                    unit.Code;

                existing.Name =
                    unit.Name;

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "تعديل وحدة",
                    $"تم تعديل الوحدة من [{oldValue}] إلى [{existing.Code} - {existing.Name}]",
                    "Unit",
                    existing.UnitID.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم تعديل الوحدة بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء تعديل الوحدة");

                ModelState.AddModelError(
                    "",
                    "تعذر تعديل الوحدة.");

                return View(unit);
            }
        }

        // ============================================================
        // شاشة الحذف
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Delete(
            int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var unit =
                await _context.units
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.UnitID == id.Value);

            if (unit == null)
                return NotFound();

            var productsCount =
                await _context.products
                    .AsNoTracking()
                    .CountAsync(
                        x => x.UnitID == id.Value);

            var conversionsCount =
                await _context.unitConversions
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.FromUnitID == id.Value ||
                            x.ToUnitID == id.Value);

            ViewBag.ProductsCount =
                productsCount;

            ViewBag.ConversionsCount =
                conversionsCount;

            return View(unit);
        }

        // ============================================================
        // تنفيذ الحذف
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var unit =
                await _context.units
                    .FirstOrDefaultAsync(
                        x => x.UnitID == id);

            if (unit == null)
                return NotFound();

            var usedByProducts =
                await _context.products
                    .AnyAsync(
                        x => x.UnitID == id);

            var usedByConversions =
                await _context.unitConversions
                    .AnyAsync(
                        x =>
                            x.FromUnitID == id ||
                            x.ToUnitID == id);

            if (usedByProducts ||
                usedByConversions)
            {
                TempData["ErrorMessage"] =
                    "❌ لا يمكن حذف الوحدة لأنها مستخدمة في المنتجات أو تحويلات الوحدات.";

                return RedirectToAction(
                    nameof(Index));
            }

            try
            {
                var unitName =
                    $"{unit.Code} - {unit.Name}";

                _context.units.Remove(unit);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "حذف وحدة",
                    $"تم حذف الوحدة: {unitName}",
                    "Unit",
                    id.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم حذف الوحدة بنجاح.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء حذف الوحدة");

                TempData["ErrorMessage"] =
                    "❌ تعذر حذف الوحدة.";
            }

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // Audit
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
