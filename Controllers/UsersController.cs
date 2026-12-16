using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Suppermaket.Controllers;
using Suppermaket.Data;
using System.Data;

//خامسا
//خامساً: UsersController.cs
//هذا Controller جديد ولا يتعارض مع AccountController
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
//using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    //[Authorize(Roles =
    //    "Admin,SystemManager")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly RoleManager<IdentityRole> _roleManager;

        private readonly ApplicationDbContext _context;

        private readonly IAuditService _audit;

        public UsersController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context,
            IAuditService audit)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _audit = audit;
        }

        // ============================================================
        // قائمة المستخدمين
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? role,
            string? status,
            int page = 1)
        {
            const int pageSize = 25;

            if (page < 1)
                page = 1;

            var query =
                _userManager.Users
                    .AsNoTracking()
                    .AsQueryable();

            // --------------------------------------------------------
            // بحث شامل
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.UserName!.Contains(search) ||
                    x.FullName.Contains(search) ||
                    (x.Email != null &&
                     x.Email.Contains(search)) ||
                    x.Role.Contains(search));
            }

            // --------------------------------------------------------
            // الدور
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(role))
            {
                query =
                    query.Where(
                        x => x.Role == role);
            }

            // --------------------------------------------------------
            // الحالة
            // --------------------------------------------------------

            if (status == "Locked")
            {
                query = query.Where(
                    x =>
                        x.LockoutEnd != null &&
                        x.LockoutEnd >
                        DateTimeOffset.UtcNow);
            }
            else if (status == "Active")
            {
                query = query.Where(
                    x =>
                        x.LockoutEnd == null ||
                        x.LockoutEnd <=
                        DateTimeOffset.UtcNow);
            }

            // --------------------------------------------------------
            // العدد
            // --------------------------------------------------------

            var totalCount =
                await query.CountAsync();

            var totalPages =
                Math.Max(
                    1,
                    (int)Math.Ceiling(
                        totalCount /
                        (double)pageSize));

            if (page > totalPages)
                page = totalPages;

            // --------------------------------------------------------
            // المستخدمون
            // --------------------------------------------------------

            var users =
                await query
                    .OrderBy(x => x.FullName)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

            // --------------------------------------------------------
            // ViewModel
            // --------------------------------------------------------

            var model =
                new UserIndexVM
                {
                    Search = search,

                    Role = role,

                    Status = status,

                    Page = page,

                    PageSize = pageSize,

                    TotalCount = totalCount,

                    TotalPages = totalPages,

                    Roles = RoleNames.All.ToList(),

                    Users = users.Select(x =>
                        new UserRowVM
                        {
                            Id = x.Id,

                            UserName =
                                x.UserName ?? "",

                            FullName =
                                x.FullName,

                            Email =
                                x.Email,

                            Role =
                                x.Role,

                            CreatedAt =
                                x.CreatedAt,

                            IsLocked =
                                x.LockoutEnd != null &&
                                x.LockoutEnd >
                                DateTimeOffset.UtcNow
                        })
                        .ToList()
                };

            return View(model);
        }

        // ============================================================
        // إنشاء مستخدم
        // ============================================================

        [HttpGet]
        public IActionResult Create()
        {
            return View(
                new UserCreateVM
                {
                    Role = RoleNames.Cashier
                });
        }

        // ============================================================
        // حفظ المستخدم
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            UserCreateVM model)
        {
            if (!RoleNames.All.Contains(model.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "الصلاحية المحددة غير صحيحة.");
            }

            if (!ModelState.IsValid)
                return View(model);

            if (!await _roleManager.RoleExistsAsync(model.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "الدور المحدد غير موجود.");

                return View(model);
            }

            var currentUserId =
                _userManager.GetUserId(User);

            if (string.IsNullOrWhiteSpace(
                currentUserId))
            {
                ModelState.AddModelError(
                    "",
                    "لا يوجد مستخدم مسجل دخول.");

                return View(model);
            }

            var exists =
                await _userManager
                    .FindByNameAsync(
                        model.UserName);

            if (exists != null)
            {
                ModelState.AddModelError(
                    "UserName",
                    "اسم المستخدم مستخدم مسبقاً.");

                return View(model);
            }

            var user =
                new ApplicationUser
                {
                    UserName =
                        model.UserName.Trim(),

                    Email =
                        string.IsNullOrWhiteSpace(
                            model.Email)
                            ? null
                            : model.Email.Trim(),

                    FullName =
                        model.FullName.Trim(),

                    Role =
                        model.Role,

                    CreatedAt =
                        DateTime.Now
                };

            var result =
                await _userManager.CreateAsync(
                    user,
                    model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            var roleResult =
                await _userManager.AddToRoleAsync(
                    user,
                    model.Role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            await _audit.LogAsync(
                "إضافة مستخدم",
                $"تم إنشاء المستخدم {user.UserName} بصلاحية {RoleNames.GetArabicName(user.Role)}",
                "ApplicationUser",
                user.Id);

            TempData["SuccessMessage"] =
                "تم إنشاء المستخدم بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // تفاصيل المستخدم
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Details(
            string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var actualRoles =
                await _userManager.GetRolesAsync(user);

            ViewBag.ActualRoles =
                actualRoles;

            return View(user);
        }

        // ============================================================
        // تعديل الصلاحية
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> EditRole(
            string id)
        {
            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            return View(
                new UserEditRoleVM
                {
                    UserId = user.Id,

                    UserName =
                        user.UserName ?? "",

                    FullName =
                        user.FullName,

                    Role =
                        user.Role
                });
        }

        // ============================================================
        // حفظ الصلاحية
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(
            UserEditRoleVM model)
        {
            if (!RoleNames.All.Contains(model.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "الدور المحدد غير صحيح.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var user =
                await _userManager.FindByIdAsync(
                    model.UserId);

            if (user == null)
                return NotFound();

            // --------------------------------------------------------
            // منع إزالة صلاحية المدير الوحيد
            // من نفسه
            // --------------------------------------------------------

            var currentUserId =
                _userManager.GetUserId(User);

            if (user.Id == currentUserId &&
                user.Role == RoleNames.Admin &&
                model.Role != RoleNames.Admin)
            {
                ModelState.AddModelError(
                    "",
                    "لا يمكن للمدير إزالة صلاحية Admin من حسابه.");

                return View(model);
            }

            var oldRole =
                user.Role;

            var oldRoles =
                await _userManager.GetRolesAsync(user);

            if (oldRoles.Count > 0)
            {
                var removeResult =
                    await _userManager
                        .RemoveFromRolesAsync(
                            user,
                            oldRoles);

                if (!removeResult.Succeeded)
                {
                    foreach (var error in
                             removeResult.Errors)
                    {
                        ModelState.AddModelError(
                            "",
                            error.Description);
                    }

                    return View(model);
                }
            }

            var addResult =
                await _userManager.AddToRoleAsync(
                    user,
                    model.Role);

            if (!addResult.Succeeded)
            {
                foreach (var error in
                         addResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            user.Role =
                model.Role;

            var updateResult =
                await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in
                         updateResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            await _audit.LogAsync(
                "تعديل صلاحيات مستخدم",
                $"تم تغيير صلاحية المستخدم {user.UserName} من {RoleNames.GetArabicName(oldRole)} إلى {RoleNames.GetArabicName(model.Role)}",
                "ApplicationUser",
                user.Id);

            TempData["SuccessMessage"] =
                "تم تعديل صلاحية المستخدم.";

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // إيقاف المستخدم
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(
            string id)
        {
            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var currentUserId =
                _userManager.GetUserId(User);

            if (user.Id == currentUserId)
            {
                TempData["ErrorMessage"] =
                    "لا يمكنك إيقاف حسابك الحالي.";

                return RedirectToAction(
                    nameof(Index));
            }

            user.LockoutEnabled = true;

            user.LockoutEnd =
                DateTimeOffset.UtcNow.AddYears(100);

            var result =
                await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "فشل إيقاف المستخدم.";

                return RedirectToAction(
                    nameof(Index));
            }

            await _audit.LogAsync(
                "إيقاف مستخدم",
                $"تم إيقاف المستخدم {user.UserName}",
                "ApplicationUser",
                user.Id);

            TempData["SuccessMessage"] =
                "تم إيقاف المستخدم.";

            return RedirectToAction(
                nameof(Index));
        }

        // ============================================================
        // إعادة تفعيل المستخدم
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(
            string id)
        {
            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            user.LockoutEnd = null;

            user.AccessFailedCount = 0;

            var result =
                await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "فشل إعادة تفعيل المستخدم.";

                return RedirectToAction(
                    nameof(Index));
            }

            await _audit.LogAsync(
                "إعادة تفعيل مستخدم",
                $"تمت إعادة تفعيل المستخدم {user.UserName}",
                "ApplicationUser",
                user.Id);

            TempData["SuccessMessage"] =
                "تمت إعادة تفعيل المستخدم.";

            return RedirectToAction(
                nameof(Index));
        }
    }
}