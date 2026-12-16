using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    // ============================================================
    // إدارة تحويلات الوحدات
    // ============================================================
   // [Authorize(Roles = "Admin,SystemManager,WarehouseManager")]
    public class UnitConversionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UnitConversionsController> _logger;
        private readonly IAuditService _audit;

        public UnitConversionsController(
            ApplicationDbContext context,
            ILogger<UnitConversionsController> logger,
            IAuditService audit)
        {
            _context = context;
            _logger = logger;
            _audit = audit;
        }

        // ============================================================
        // قائمة التحويلات + البحث
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var query =
                _context.unitConversions
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.FromUnit)
                    .Include(x => x.ToUnit)
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.Product.Name.Contains(search) ||
                    x.FromUnit.Name.Contains(search) ||
                    x.ToUnit.Name.Contains(search) ||
                    x.FromUnit.Code.Contains(search) ||
                    x.ToUnit.Code.Contains(search));
            }

            var conversions =
                await query
                    .OrderBy(x => x.Product.Name)
                    .ThenBy(x => x.FromUnit.Name)
                    .ToListAsync();

            ViewBag.Search = search;

            return View(conversions);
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

            var conversion =
                await _context.unitConversions
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.FromUnit)
                    .Include(x => x.ToUnit)
                    .FirstOrDefaultAsync(
                        x =>
                            x.ConversionID ==
                            id.Value);

            if (conversion == null)
                return NotFound();

            return View(conversion);
        }

        // ============================================================
        // شاشة الإضافة
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();

            return View(
                new UnitConversion
                {
                    Factor = 1
                });
        }

        // ============================================================
        // تنفيذ الإضافة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(
                "ProductID,FromUnitID,ToUnitID,Factor")]
            UnitConversion model)
        {
            await LoadListsAsync(
                model.ProductID,
                model.FromUnitID,
                model.ToUnitID);

            // --------------------------------------------------------
            // التحقق من العامل
            // --------------------------------------------------------

            if (model.Factor <= 0)
            {
                ModelState.AddModelError(
                    "Factor",
                    "معامل التحويل يجب أن يكون أكبر من صفر.");
            }

            // --------------------------------------------------------
            // منع نفس الوحدة
            // --------------------------------------------------------

            if (model.FromUnitID ==
                model.ToUnitID)
            {
                ModelState.AddModelError(
                    "ToUnitID",
                    "لا يمكن تحويل الوحدة إلى نفسها.");
            }

            // --------------------------------------------------------
            // التحقق من المنتج
            // --------------------------------------------------------

            var productExists =
                await _context.products.AnyAsync(
                    x =>
                        x.ProductID ==
                        model.ProductID &&
                        x.IsActive);

            if (!productExists)
            {
                ModelState.AddModelError(
                    "ProductID",
                    "المنتج غير موجود أو غير نشط.");
            }

            // --------------------------------------------------------
            // التحقق من الوحدات
            // --------------------------------------------------------

            var units =
                await _context.units
                    .AsNoTracking()
                    .Where(x =>
                        x.UnitID ==
                            model.FromUnitID ||
                        x.UnitID ==
                            model.ToUnitID)
                    .Select(x => x.UnitID)
                    .ToListAsync();

            if (!units.Contains(model.FromUnitID))
            {
                ModelState.AddModelError(
                    "FromUnitID",
                    "وحدة المصدر غير موجودة.");
            }

            if (!units.Contains(model.ToUnitID))
            {
                ModelState.AddModelError(
                    "ToUnitID",
                    "وحدة الهدف غير موجودة.");
            }

            // --------------------------------------------------------
            // منع تكرار التحويل
            // --------------------------------------------------------

            var duplicate =
                await _context.unitConversions
                    .AnyAsync(x =>
                        x.ProductID ==
                            model.ProductID &&
                        x.FromUnitID ==
                            model.FromUnitID &&
                        x.ToUnitID ==
                            model.ToUnitID);

            if (duplicate)
            {
                ModelState.AddModelError(
                    "",
                    "هذا التحويل موجود مسبقاً لهذا المنتج.");
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                _context.unitConversions.Add(
                    model);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "إضافة تحويل وحدات",
                    $"تم إنشاء تحويل للمنتج رقم {model.ProductID}: الوحدة {model.FromUnitID} إلى {model.ToUnitID} بمعامل {model.Factor}",
                    "UnitConversion",
                    model.ConversionID.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم إنشاء تحويل الوحدة بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء إنشاء تحويل وحدة");

                ModelState.AddModelError(
                    "",
                    "تعذر حفظ تحويل الوحدة.");

                return View(model);
            }
        }

        // ============================================================
        // شاشة التعديل
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Edit(
            int? id)
        {
            if (!id.HasValue)
                return NotFound();

            var conversion =
                await _context.unitConversions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.ConversionID ==
                            id.Value);

            if (conversion == null)
                return NotFound();

            await LoadListsAsync(
                conversion.ProductID,
                conversion.FromUnitID,
                conversion.ToUnitID);

            return View(conversion);
        }

        // ============================================================
        // تنفيذ التعديل
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind(
                "ConversionID,ProductID,FromUnitID,ToUnitID,Factor")]
            UnitConversion model)
        {
            if (id != model.ConversionID)
                return NotFound();

            await LoadListsAsync(
                model.ProductID,
                model.FromUnitID,
                model.ToUnitID);

            if (model.Factor <= 0)
            {
                ModelState.AddModelError(
                    "Factor",
                    "معامل التحويل يجب أن يكون أكبر من صفر.");
            }

            if (model.FromUnitID ==
                model.ToUnitID)
            {
                ModelState.AddModelError(
                    "ToUnitID",
                    "لا يمكن تحويل الوحدة إلى نفسها.");
            }

            var duplicate =
                await _context.unitConversions
                    .AnyAsync(x =>
                        x.ConversionID != id &&
                        x.ProductID ==
                            model.ProductID &&
                        x.FromUnitID ==
                            model.FromUnitID &&
                        x.ToUnitID ==
                            model.ToUnitID);

            if (duplicate)
            {
                ModelState.AddModelError(
                    "",
                    "يوجد تحويل آخر بنفس البيانات.");
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var existing =
                    await _context.unitConversions
                        .FirstOrDefaultAsync(
                            x =>
                                x.ConversionID ==
                                id);

                if (existing == null)
                    return NotFound();

                var oldValue =
                    $"{existing.ProductID}/{existing.FromUnitID}/{existing.ToUnitID}/{existing.Factor}";

                existing.ProductID =
                    model.ProductID;

                existing.FromUnitID =
                    model.FromUnitID;

                existing.ToUnitID =
                    model.ToUnitID;

                existing.Factor =
                    model.Factor;

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "تعديل تحويل وحدات",
                    $"تم تعديل التحويل من [{oldValue}] إلى [{model.ProductID}/{model.FromUnitID}/{model.ToUnitID}/{model.Factor}]",
                    "UnitConversion",
                    id.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم تعديل تحويل الوحدة بنجاح.";

                return RedirectToAction(
                    nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء تعديل تحويل الوحدة");

                ModelState.AddModelError(
                    "",
                    "تعذر تعديل تحويل الوحدة.");

                return View(model);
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

            var conversion =
                await _context.unitConversions
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Include(x => x.FromUnit)
                    .Include(x => x.ToUnit)
                    .FirstOrDefaultAsync(
                        x =>
                            x.ConversionID ==
                            id.Value);

            if (conversion == null)
                return NotFound();

            return View(conversion);
        }

        // ============================================================
        // تنفيذ الحذف
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var conversion =
                await _context.unitConversions
                    .Include(x => x.Product)
                    .FirstOrDefaultAsync(
                        x =>
                            x.ConversionID ==
                            id);

            if (conversion == null)
                return NotFound();

            try
            {
                var description =
                    $"تحويل وحدة للمنتج: {conversion.Product?.Name ?? conversion.ProductID.ToString()}";

                _context.unitConversions.Remove(
                    conversion);

                await _context.SaveChangesAsync();

                await SafeAuditAsync(
                    "حذف تحويل وحدات",
                    description,
                    "UnitConversion",
                    id.ToString());

                TempData["SuccessMessage"] =
                    "✅ تم حذف تحويل الوحدة بنجاح.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "خطأ أثناء حذف تحويل الوحدة");

                TempData["ErrorMessage"] =
                    "❌ تعذر حذف تحويل الوحدة.";
            }

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // تحميل القوائم
        // ============================================================
        private async Task LoadListsAsync(
            int? productId = null,
            int? fromUnitId = null,
            int? toUnitId = null)
        {
            var products =
                await _context.products
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            var units =
                await _context.units
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            ViewBag.Products =
                new SelectList(
                    products,
                    "ProductID",
                    "Name",
                    productId);

            ViewBag.UnitsFrom =
                new SelectList(
                    units,
                    "UnitID",
                    "Name",
                    fromUnitId);

            ViewBag.UnitsTo =
                new SelectList(
                    units,
                    "UnitID",
                    "Name",
                    toUnitId);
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
