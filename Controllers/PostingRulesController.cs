
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using Suppermaket.Models.Accounting;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
    //[Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class PostingRulesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PostingRulesController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // القائمة
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? group)
        {
            search = search?.Trim();

            group = string.IsNullOrWhiteSpace(group)
                ? "all"
                : group.Trim();

            var query =
                _context.postingRules
                    .AsNoTracking()
                    .Include(x => x.DebitAccount)
                    .Include(x => x.CreditAccount)
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query =
                    query.Where(
                        x =>
                            x.Operation.Contains(search)
                            ||
                            (x.Description != null &&
                             x.Description.Contains(search))
                            ||
                            x.DebitAccount.Code.Contains(search)
                            ||
                            x.DebitAccount.Name.Contains(search)
                            ||
                            x.CreditAccount.Code.Contains(search)
                            ||
                            x.CreditAccount.Name.Contains(search));
            }

            var rules =
                await query
                    .OrderBy(x => x.Operation)
                    .ToListAsync();

            var items =
                rules
                    .Select(
                        x =>
                        {
                            var operation =
                                PostingOperationCatalog.Find(
                                    x.Operation);

                            return new PostingRuleDashboardItemViewModel
                            {
                                RuleID =
                                    x.RuleID,

                                Operation =
                                    x.Operation,

                                OperationName =
                                    operation?.Name
                                    ?? x.Operation,

                                Group =
                                    operation?.Group
                                    ?? "أخرى",

                                HelpText =
                                    operation?.HelpText
                                    ?? "عملية محفوظة في النظام.",

                                DebitAccount =
                                    $"{x.DebitAccount.Code} - {x.DebitAccount.Name}",

                                CreditAccount =
                                    $"{x.CreditAccount.Code} - {x.CreditAccount.Name}",

                                Description =
                                    x.Description ?? "-",

                                IsSystemRule =
                                    operation != null
                            };
                        })
                    .Where(
                        x =>
                            group == "all"
                            ||
                            x.Group == group)
                    .ToList();

            var model =
                new PostingRulesDashboardViewModel
                {
                    Search =
                        search,

                    Group =
                        group,

                    TotalRules =
                        items.Count,

                    SystemRules =
                        items.Count(x =>
                            x.IsSystemRule),

                    GroupsCount =
                        items.Select(x =>
                                x.Group)
                             .Distinct()
                             .Count(),

                    Rules =
                        items
                };

            ViewBag.Groups =
                PostingOperationCatalog.All
                    .Select(x => x.Group)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

            return View(model);
        }

        // =========================================================
        // التفاصيل
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Details(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var rule =
                await _context.postingRules
                    .AsNoTracking()
                    .Include(x => x.DebitAccount)
                    .Include(x => x.CreditAccount)
                    .FirstOrDefaultAsync(
                        x => x.RuleID == id);

            if (rule == null)
                return NotFound();

            var operation =
                PostingOperationCatalog.Find(
                    rule.Operation);

            var model =
                new PostingRuleReviewViewModel
                {
                    Rule =
                        rule,

                    OperationName =
                        operation?.Name
                        ?? rule.Operation,

                    Group =
                        operation?.Group
                        ?? "أخرى",

                    HelpText =
                        operation?.HelpText
                        ?? "عملية محفوظة في النظام.",

                    IsSystemRule =
                        operation != null
                };

            return View(model);
        }

        // =========================================================
        // إنشاء - GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model =
                new PostingRuleEditorViewModel();

            LoadOperationList(
                model.Operation);

            await LoadAccountListsAsync();

            return View(model);
        }

        // =========================================================
        // إنشاء - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PostingRuleEditorViewModel model)
        {
            model.Operation =
                model.Operation?.Trim()
                ?? string.Empty;

            model.Description =
                model.Description?.Trim();

            // العملية يجب أن تكون من الكتالوج
            var operation =
                PostingOperationCatalog.Find(
                    model.Operation);

            if (operation == null)
            {
                ModelState.AddModelError(
                    nameof(model.Operation),
                    "عملية الترحيل غير موجودة ضمن العمليات المعتمدة.");
            }

            if (model.DebitAccountID ==
                model.CreditAccountID &&
                model.DebitAccountID > 0)
            {
                ModelState.AddModelError(
                    "",
                    "لا يمكن استخدام الحساب نفسه في طرفي القيد.");
            }

            var duplicate =
                await _context.postingRules
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Operation ==
                            model.Operation);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(model.Operation),
                    "توجد قاعدة ترحيل لهذه العملية بالفعل.");
            }

            await ValidateAccountsAsync(
                model.DebitAccountID,
                model.CreditAccountID);

            if (!ModelState.IsValid)
            {
                LoadOperationList(
                    model.Operation);

                await LoadAccountListsAsync(
                    model.DebitAccountID,
                    model.CreditAccountID);

                return View(model);
            }

            var rule =
                new PostingRule
                {
                    Operation =
                        model.Operation,

                    DebitAccountID =
                        model.DebitAccountID,

                    CreditAccountID =
                        model.CreditAccountID,

                    Description =
                        model.Description
                };

            _context.postingRules.Add(
                rule);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم إنشاء قاعدة الترحيل بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // تعديل - GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Edit(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var rule =
                await _context.postingRules
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.RuleID == id);

            if (rule == null)
                return NotFound();

            var model =
                new PostingRuleEditorViewModel
                {
                    RuleID =
                        rule.RuleID,

                    Operation =
                        rule.Operation,

                    DebitAccountID =
                        rule.DebitAccountID,

                    CreditAccountID =
                        rule.CreditAccountID,

                    Description =
                        rule.Description
                };

            LoadOperationList(
                model.Operation);

            await LoadAccountListsAsync(
                model.DebitAccountID,
                model.CreditAccountID);

            ViewBag.IsSystemRule =
                PostingOperationCatalog.Find(
                    rule.Operation) != null;

            return View(model);
        }

        // =========================================================
        // تعديل - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            PostingRuleEditorViewModel model)
        {
            model.Operation =
                model.Operation?.Trim()
                ?? string.Empty;

            model.Description =
                model.Description?.Trim();

            var rule =
                await _context.postingRules
                    .FirstOrDefaultAsync(
                        x =>
                            x.RuleID ==
                            model.RuleID);

            if (rule == null)
                return NotFound();

            var oldOperation =
                PostingOperationCatalog.Find(
                    rule.Operation);

            var newOperation =
                PostingOperationCatalog.Find(
                    model.Operation);

            // العملية الجديدة يجب أن تكون من الكتالوج
            if (newOperation == null)
            {
                ModelState.AddModelError(
                    nameof(model.Operation),
                    "عملية الترحيل غير صالحة.");
            }

            // العمليات النظامية لا نغير كودها
            if (oldOperation != null &&
                !string.Equals(
                    rule.Operation,
                    model.Operation,
                    StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.Operation),
                    "لا يمكن تغيير رمز عملية نظامية. عدّل الحسابات فقط.");
            }

            if (model.DebitAccountID ==
                model.CreditAccountID)
            {
                ModelState.AddModelError(
                    "",
                    "الحساب المدين يجب أن يختلف عن الحساب الدائن.");
            }

            var duplicate =
                await _context.postingRules
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.RuleID != model.RuleID &&
                            x.Operation ==
                            model.Operation);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(model.Operation),
                    "توجد قاعدة أخرى بهذه العملية.");
            }

            await ValidateAccountsAsync(
                model.DebitAccountID,
                model.CreditAccountID);

            if (!ModelState.IsValid)
            {
                ViewBag.IsSystemRule =
                    oldOperation != null;

                LoadOperationList(
                    model.Operation);

                await LoadAccountListsAsync(
                    model.DebitAccountID,
                    model.CreditAccountID);

                return View(model);
            }

            rule.DebitAccountID =
                model.DebitAccountID;

            rule.CreditAccountID =
                model.CreditAccountID;

            rule.Description =
                model.Description;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم تحديث قاعدة الترحيل بنجاح.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // حذف - GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Delete(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var rule =
                await _context.postingRules
                    .AsNoTracking()
                    .Include(x => x.DebitAccount)
                    .Include(x => x.CreditAccount)
                    .FirstOrDefaultAsync(
                        x => x.RuleID == id);

            if (rule == null)
                return NotFound();

            var operation =
                PostingOperationCatalog.Find(
                    rule.Operation);

            if (operation != null)
            {
                TempData["ErrorMessage"] =
                    "قاعدة النظام الأساسية لا يمكن حذفها.";

                return RedirectToAction(
                    nameof(Details),
                    new
                    {
                        id
                    });
            }

            return View(rule);
        }

        // =========================================================
        // حذف - POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var rule =
                await _context.postingRules
                    .FirstOrDefaultAsync(
                        x => x.RuleID == id);

            if (rule == null)
                return NotFound();

            if (PostingOperationCatalog.Find(
                    rule.Operation) != null)
            {
                TempData["ErrorMessage"] =
                    "لا يمكن حذف قاعدة ترحيل نظامية.";

                return RedirectToAction(
                    nameof(Index));
            }

            _context.postingRules.Remove(
                rule);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "تم حذف قاعدة الترحيل.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // قائمة العمليات
        // =========================================================
        private void LoadOperationList(
            string? selectedOperation)
        {
            var items =
                PostingOperationCatalog.All
                    .Select(
                        x =>
                            new SelectListItem
                            {
                                Value =
                                    x.Code,

                                Text =
                                    $"{x.Name} — {x.Group}",

                                Selected =
                                    string.Equals(
                                        x.Code,
                                        selectedOperation,
                                        StringComparison.OrdinalIgnoreCase)
                            })
                    .ToList();

            // الحفاظ على عملية قديمة موجودة في قاعدة البيانات
            if (!string.IsNullOrWhiteSpace(selectedOperation) &&
                !items.Any(
                    x =>
                        x.Value ==
                        selectedOperation))
            {
                items.Insert(
                    0,
                    new SelectListItem
                    {
                        Value =
                            selectedOperation,

                        Text =
                            $"عملية موجودة: {selectedOperation}",

                        Selected =
                            true
                    });
            }

            ViewBag.Operations =
                items;
        }

        // =========================================================
        // الحسابات
        // =========================================================
        private async Task LoadAccountListsAsync(
            int? debitAccountId = null,
            int? creditAccountId = null)
        {
            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.IsActive &&
                            (
                                x.AllowPosting
                                ||
                                x.AccountID ==
                                debitAccountId
                                ||
                                x.AccountID ==
                                creditAccountId
                            ))
                    .OrderBy(x => x.Code)
                    .ToListAsync();

            ViewBag.DebitAccounts =
                accounts.Select(
                    x =>
                        new SelectListItem
                        {
                            Value =
                                x.AccountID.ToString(),

                            Text =
                                $"{x.Code} - {x.Name}",

                            Selected =
                                debitAccountId ==
                                x.AccountID
                        })
                    .ToList();

            ViewBag.CreditAccounts =
                accounts.Select(
                    x =>
                        new SelectListItem
                        {
                            Value =
                                x.AccountID.ToString(),

                            Text =
                                $"{x.Code} - {x.Name}",

                            Selected =
                                creditAccountId ==
                                x.AccountID
                        })
                    .ToList();
        }

        // =========================================================
        // التحقق من الحسابات
        // =========================================================
        private async Task ValidateAccountsAsync(
            int debitAccountId,
            int creditAccountId)
        {
            if (debitAccountId <= 0)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.DebitAccountID),
                    "اختر الحساب المدين.");
            }

            if (creditAccountId <= 0)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.CreditAccountID),
                    "اختر الحساب الدائن.");
            }

            if (debitAccountId <= 0 ||
                creditAccountId <= 0)
                return;

            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AccountID ==
                            debitAccountId
                            ||
                            x.AccountID ==
                            creditAccountId)
                    .ToListAsync();

            var debitAccount =
                accounts.FirstOrDefault(
                    x =>
                        x.AccountID ==
                        debitAccountId);

            var creditAccount =
                accounts.FirstOrDefault(
                    x =>
                        x.AccountID ==
                        creditAccountId);

            if (debitAccount == null)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.DebitAccountID),
                    "الحساب المدين غير موجود.");
            }
            else if (!debitAccount.IsActive)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.DebitAccountID),
                    "الحساب المدين غير نشط.");
            }
            else if (!debitAccount.AllowPosting)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.DebitAccountID),
                    "الحساب المدين حساب تجميعي ولا يسمح بالترحيل المباشر.");
            }

            if (creditAccount == null)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.CreditAccountID),
                    "الحساب الدائن غير موجود.");
            }
            else if (!creditAccount.IsActive)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.CreditAccountID),
                    "الحساب الدائن غير نشط.");
            }
            else if (!creditAccount.AllowPosting)
            {
                ModelState.AddModelError(
                    nameof(PostingRuleEditorViewModel.CreditAccountID),
                    "الحساب الدائن حساب تجميعي ولا يسمح بالترحيل المباشر.");
            }
        }
    }
}

