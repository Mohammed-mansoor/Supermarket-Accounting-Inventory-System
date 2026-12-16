using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models.ViewModel;
using Suppermaket.Models;
using Suppermaket.Models.Accounting;


namespace Suppermaket.Controllers
{
    //[Authorize(Roles = "Admin,SystemManager,Accountant")]
    public class JournalEntriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public JournalEntriesController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // قائمة القيود
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? status)
        {
            search = search?.Trim();

            status = string.IsNullOrWhiteSpace(status)
                ? "all"
                : status.Trim().ToLowerInvariant();

            if (dateFrom.HasValue &&
                dateTo.HasValue &&
                dateFrom.Value > dateTo.Value)
            {
                (dateFrom, dateTo) =
                    (dateTo, dateFrom);
            }

            var query =
                _context.journalEntries
                    .AsNoTracking()
                    .Include(x => x.User)
                    .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query =
                    query.Where(x =>
                        (x.Description != null &&
                         x.Description.Contains(search))
                        ||
                        (x.RefNo != null &&
                         x.RefNo.Contains(search))
                        ||
                        (x.User != null &&
                         x.User.FullName.Contains(search)));
            }

            if (dateFrom.HasValue)
            {
                query =
                    query.Where(
                        x => x.Date >= dateFrom.Value.Date);
            }

            if (dateTo.HasValue)
            {
                query =
                    query.Where(
                        x =>
                            x.Date <
                            dateTo.Value.Date.AddDays(1));
            }

            var entries =
                await query
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.EntryID)
                    .ToListAsync();

            var entryIds =
                entries
                    .Select(x => x.EntryID)
                    .ToList();

            var details =
                entryIds.Count == 0
                    ?new List<JournalDetail>()
                    : await _context.journalDetails
                        .AsNoTracking()
                        .Where(x =>
                            entryIds.Contains(x.EntryID))
                        .ToListAsync();

            var grouped =
                details
                    .GroupBy(x => x.EntryID)
                    .ToDictionary(
                        g => g.Key,
                        g => new
                        {
                            Debit =
                                g.Sum(x => x.Debit),

                            Credit =
                                g.Sum(x => x.Credit),

                            Count =
                                g.Count()
                        });

            var items =
                entries
                    .Select(entry =>
                    {
                        grouped.TryGetValue(
                            entry.EntryID,
                            out var totals);

                        var debit =
                            totals?.Debit ?? 0m;

                        var credit =
                            totals?.Credit ?? 0m;

                        var difference =
                            debit - credit;

                        var isBalanced =
                            Math.Abs(difference) < 0.005m;

                        return new JournalEntryListItemViewModel
                        {
                            EntryID =
                                entry.EntryID,

                            Date =
                                entry.Date,

                            RefNo =
                                entry.RefNo ?? "-",

                            Description =
                                entry.Description ?? "-",

                            UserName =
                                entry.User?.FullName
                                ?? "-",

                            TotalDebit =
                                debit,

                            TotalCredit =
                                credit,

                            Difference =
                                difference,

                            IsBalanced =
                                isBalanced,

                            LinesCount =
                                totals?.Count ?? 0
                        };
                    })
                    .Where(x =>
                        status == "all"
                        ||
                        (status == "balanced" &&
                         x.IsBalanced)
                        ||
                        (status == "unbalanced" &&
                         !x.IsBalanced))
                    .ToList();

            var model =
                new JournalEntriesDashboardViewModel
                {
                    Search =
                        search,

                    DateFrom =
                        dateFrom,

                    DateTo =
                        dateTo,

                    Status =
                        status,

                    TotalEntries =
                        items.Count,

                    BalancedEntries =
                        items.Count(x =>
                            x.IsBalanced),

                    UnbalancedEntries =
                        items.Count(x =>
                            !x.IsBalanced),

                    TotalDebit =
                        items.Sum(x =>
                            x.TotalDebit),

                    TotalCredit =
                        items.Sum(x =>
                            x.TotalCredit),

                    Entries =
                        items
                };

            return View(model);
        }

        // =========================================================
        // تفاصيل القيد
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Details(
            int id)
        {
            if (id <= 0)
                return NotFound();

            var entry =
                await _context.journalEntries
                    .AsNoTracking()
                    .Include(x => x.User)
                    .Include(x => x.JournalDetails)
                        .ThenInclude(x => x.Account)
                    .FirstOrDefaultAsync(
                        x => x.EntryID == id);

            if (entry == null)
                return NotFound();

            var totalDebit =
                entry.JournalDetails
                    .Sum(x => x.Debit);

            var totalCredit =
                entry.JournalDetails
                    .Sum(x => x.Credit);

            var difference =
                totalDebit - totalCredit;

            var model =
                new JournalEntryReviewViewModel
                {
                    Entry =
                        entry,

                    TotalDebit =
                        totalDebit,

                    TotalCredit =
                        totalCredit,

                    Difference =
                        difference,

                    IsBalanced =
                        Math.Abs(difference) < 0.005m,

                    LinesCount =
                        entry.JournalDetails.Count
                };

            return View(model);
        }
    }
}