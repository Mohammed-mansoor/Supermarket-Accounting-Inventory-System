using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;


namespace Suppermaket.Controllers.analysies
{
    public class AnalysiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AnalysiesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard(int? periodId, string accountType = "All")
        {
            // اختر الفترة (أحدث فترة إذا لم يتم تحديد)
            var period = periodId.HasValue
                ? _context.accountingPeriods.FirstOrDefault(p => p.PeriodID == periodId.Value)
                : _context.accountingPeriods.OrderByDescending(p => p.StartDate).FirstOrDefault();

           // if (period == null) return NotFound();

            // جلب الحسابات مع تفاصيل القيود
            var accountsQuery = _context.chartOfAccounts
                                    .Include(a => a.JournalDetails)
                                    .ThenInclude(j => j.JournalEntry)
                                    .AsQueryable();

            if (accountType != "All")
            {
                accountsQuery = accountsQuery.Where(a => a.Type == accountType);
            }

            var accounts = accountsQuery.ToList();

            var report = new List<AccountDashboardViewModel>();

            foreach (var acc in accounts)
            {
                var details = acc.JournalDetails
                    .Where(j => j.JournalEntry.Date >= period.StartDate && j.JournalEntry.Date <= period.EndDate)
                    .Select(j => new JournalDetailViewModel
                    {
                        Date = j.JournalEntry.Date,
                        Description = j.JournalEntry.Description,
                        Debit = j.Debit,
                        Credit = j.Credit,
                        RefNo = j.JournalEntry.RefNo
                    })
                    .OrderBy(j => j.Date)
                    .ToList();

                report.Add(new AccountDashboardViewModel
                {
                    AccountID = acc.AccountID,
                    AccountName = acc.Name,
                    AccountType = acc.Type,
                    JournalDetails = details,
                
                });
            }

            // تمرير بيانات الفترة ونوع الحساب للفيو
            ViewBag.PeriodStart = period.StartDate.ToString("yyyy/MM/dd");
            ViewBag.PeriodEnd = period.EndDate.ToString("yyyy/MM/dd");
            ViewBag.SelectedType = accountType;

            return View("Dashboard", report);
        }
    }
}
