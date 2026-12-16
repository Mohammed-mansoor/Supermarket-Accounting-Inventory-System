using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

using Microsoft.AspNetCore.Mvc.Rendering;
using Suppermaket.Models.ViewModel;

namespace Suppermaket.Controllers
{
   // [Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class JournalDetailsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public JournalDetailsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // تفاصيل القيود
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? accountId,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? nature)
        {
            search = search?.Trim();

            nature = string.IsNullOrWhiteSpace(nature)
                ? "all"
                : nature.Trim().ToLowerInvariant();

            var query =
                _context.journalDetails
                    .AsNoTracking()
                    .Include(x => x.Account)
                    .Include(x => x.JournalEntry)
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query =
                    query.Where(x =>
                        (x.JournalEntry != null &&
                         (
                            (x.JournalEntry.RefNo != null &&
                             x.JournalEntry.RefNo.Contains(search))
                            ||
                            (x.JournalEntry.Description != null &&
                             x.JournalEntry.Description.Contains(search))
                         ))
                        ||
                        (x.Account != null &&
                         (
                            x.Account.Code.Contains(search) ||
                            x.Account.Name.Contains(search)
                         )));
            }

            if (accountId.HasValue &&
                accountId.Value > 0)
            {
                query =
                    query.Where(
                        x => x.AccountID == accountId.Value);
            }

            if (dateFrom.HasValue)
            {
                query =
                    query.Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date >=
                            dateFrom.Value.Date);
            }

            if (dateTo.HasValue)
            {
                query =
                    query.Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date <
                            dateTo.Value.Date.AddDays(1));
            }

            if (nature == "debit")
            {
                query =
                    query.Where(
                        x => x.Debit > 0);
            }
            else if (nature == "credit")
            {
                query =
                    query.Where(
                        x => x.Credit > 0);
            }

            var details =
                await query
                    .OrderByDescending(
                        x =>
                            x.JournalEntry != null
                                ? x.JournalEntry.Date
                                : DateTime.MinValue)
                    .ThenByDescending(x => x.DetailID)
                    .ToListAsync();

            var model =
                new JournalDetailsDashboardViewModel
                {
                    Search =
                        search,

                    AccountID =
                        accountId,

                    DateFrom =
                        dateFrom,

                    DateTo =
                        dateTo,

                    Nature =
                        nature,

                    DetailsCount =
                        details.Count,

                    EntryCount =
                        details
                            .Select(x => x.EntryID)
                            .Distinct()
                            .Count(),

                    TotalDebit =
                        details.Sum(x => x.Debit),

                    TotalCredit =
                        details.Sum(x => x.Credit),

                    Details =
                        details
                            .Select(
                                x =>
                                    new JournalDetailListItemViewModel
                                    {
                                        DetailID =
                                            x.DetailID,

                                        EntryID =
                                            x.EntryID,

                                        Date =
                                            x.JournalEntry?.Date
                                            ?? DateTime.MinValue,

                                        RefNo =
                                            x.JournalEntry?.RefNo
                                            ?? "-",

                                        Description =
                                            x.JournalEntry?.Description
                                            ?? "-",

                                        AccountCode =
                                            x.Account?.Code
                                            ?? "-",

                                        AccountName =
                                            x.Account?.Name
                                            ?? "حساب غير معروف",

                                        Debit =
                                            x.Debit,

                                        Credit =
                                            x.Credit,

                                        Nature =
                                            x.Debit > 0
                                                ? "مدين"
                                                : x.Credit > 0
                                                    ? "دائن"
                                                    : "—"
                                    })
                            .ToList()
                };

            await LoadAccountListAsync(
                accountId);

            return View(model);
        }

        // =========================================================
        // قائمة الحسابات
        // =========================================================
        private async Task LoadAccountListAsync(
            int? selectedId)
        {
            var accounts =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Code)
                    .ToListAsync();

            ViewBag.Accounts =
                accounts
                    .Select(
                        x =>
                            new SelectListItem
                            {
                                Value =
                                    x.AccountID.ToString(),

                                Text =
                                    $"{x.Code} - {x.Name}",

                                Selected =
                                    selectedId ==
                                    x.AccountID
                            })
                    .ToList();
        }
    }
}

