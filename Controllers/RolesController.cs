
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models.ViewModels;

namespace Suppermaket.Controllers
{
   // [Authorize(Roles = "Admin")]
    public class RolesController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public RolesController(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        // =========================================================
        // قائمة الأدوار
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            search = search?.Trim();

            var query = _roleManager.Roles
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Name != null &&
                    x.Name.Contains(search));
            }

            var roles = await query
                .OrderBy(x => x.Name)
                .ToListAsync();

            var model = new RolesIndexViewModel
            {
                Search = search
            };

            foreach (var role in roles)
            {
                var roleName = role.Name ?? string.Empty;

                var users = await _userManager
                    .GetUsersInRoleAsync(roleName);

                model.Roles.Add(new RoleListItemViewModel
                {
                    Id = role.Id,
                    Name = roleName,
                    ArabicName = GetArabicRoleName(roleName),
                    UsersCount = users.Count,
                    IsSystemRole = IsSystemRole(roleName)
                });
            }

            return View(model);
        }

        // =========================================================
        // إضافة دور - GET
        // =========================================================

        [HttpGet]
        public IActionResult NewRole()
        {
            return View(new RoleViewModel());
        }

        // =========================================================
        // إضافة دور - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewRole(RoleViewModel model)
        {
            model.RoleName = model.RoleName?.Trim() ?? string.Empty;

            if (!ModelState.IsValid)
                return View(model);

            var normalizedName = model.RoleName.ToUpperInvariant();

            var exists = await _roleManager.Roles
                .AnyAsync(x => x.NormalizedName == normalizedName);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.RoleName),
                    "هذا الدور موجود بالفعل."
                );

                return View(model);
            }

            var role = new IdentityRole
            {
                Name = model.RoleName
            };

            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    $"تم إنشاء الدور «{model.RoleName}» بنجاح.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // =========================================================
        // تفاصيل الدور
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            var roleName = role.Name ?? string.Empty;

            var users = await _userManager
                .GetUsersInRoleAsync(roleName);

            ViewBag.UsersCount = users.Count;
            ViewBag.IsSystemRole = IsSystemRole(roleName);
            ViewBag.ArabicName = GetArabicRoleName(roleName);

            return View(role);
        }

        // =========================================================
        // تعديل الدور - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            var roleName = role.Name ?? string.Empty;

            // حماية الأدوار الأساسية
            if (IsSystemRole(roleName))
            {
                TempData["ErrorMessage"] =
                    "لا يمكن تعديل أسماء أدوار النظام الأساسية.";

                return RedirectToAction(nameof(Index));
            }

            return View(new RoleViewModel
            {
                Id = role.Id,
                RoleName = roleName
            });
        }

        // =========================================================
        // تعديل الدور - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(RoleViewModel model)
        {
            model.RoleName = model.RoleName?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(model.Id))
                return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            var role = await _roleManager.FindByIdAsync(model.Id);

            if (role == null)
                return NotFound();

            var oldRoleName = role.Name ?? string.Empty;

            // حماية الأدوار الأساسية
            if (IsSystemRole(oldRoleName))
            {
                ModelState.AddModelError(
                    "",
                    "لا يمكن تعديل أسماء أدوار النظام الأساسية."
                );

                return View(model);
            }

            var normalizedName = model.RoleName.ToUpperInvariant();

            var exists = await _roleManager.Roles
                .AnyAsync(x =>
                    x.Id != role.Id &&
                    x.NormalizedName == normalizedName);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.RoleName),
                    "اسم الدور مستخدم بالفعل."
                );

                return View(model);
            }

            role.Name = model.RoleName;

            var result = await _roleManager.UpdateAsync(role);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    $"تم تعديل الدور «{model.RoleName}» بنجاح.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // =========================================================
        // حذف الدور - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            var roleName = role.Name ?? string.Empty;

            var users = await _userManager
                .GetUsersInRoleAsync(roleName);

            ViewBag.UsersCount = users.Count;
            ViewBag.IsSystemRole = IsSystemRole(roleName);
            ViewBag.ArabicName = GetArabicRoleName(roleName);

            return View(role);
        }

        // =========================================================
        // حذف الدور - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            var roleName = role.Name ?? string.Empty;

            // عدم السماح بحذف أدوار النظام
            if (IsSystemRole(roleName))
            {
                TempData["ErrorMessage"] =
                    "لا يمكن حذف أدوار النظام الأساسية.";

                return RedirectToAction(nameof(Index));
            }

            // لا نحذف دوراً مستخدماً
            var users = await _userManager
                .GetUsersInRoleAsync(roleName);

            if (users.Count > 0)
            {
                TempData["ErrorMessage"] =
                    $"لا يمكن حذف الدور «{roleName}» لأنه مستخدم من قبل {users.Count} مستخدم.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _roleManager.DeleteAsync(role);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    $"تم حذف الدور «{roleName}» بنجاح.";
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                TempData["ErrorMessage"] =
                    "حدث خطأ أثناء محاولة حذف الدور.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // التحقق من الأدوار الأساسية
        // =========================================================

        private static bool IsSystemRole(string roleName)
        {
            return roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || roleName.Equals("SystemManager", StringComparison.OrdinalIgnoreCase)
                || roleName.Equals("Accountant", StringComparison.OrdinalIgnoreCase)
                || roleName.Equals("WarehouseManager", StringComparison.OrdinalIgnoreCase)
                || roleName.Equals("Cashier", StringComparison.OrdinalIgnoreCase);
        }

        // =========================================================
        // الاسم العربي للدور
        // =========================================================

        private static string GetArabicRoleName(string roleName)
        {
            return roleName switch
            {
                "Admin" => "مدير النظام الكامل",
                "SystemManager" => "مدير النظام",
                "Accountant" => "محاسب",
                "WarehouseManager" => "مدير المخازن",
                "Cashier" => "كاشير",
                _ => roleName
            };
        }
    }
}