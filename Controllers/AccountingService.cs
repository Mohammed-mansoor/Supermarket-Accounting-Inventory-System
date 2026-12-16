using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
    public class AccountingService : Controller
    {

        private ApplicationDbContext _context;
        public AccountingService(ApplicationDbContext context)
        {
            _context = context;
        }
        protected override void Dispose(bool disposing)
        {
            _context.Dispose();

        }
        // GET: JournalEntries
        public async Task<IActionResult> Index()
        {
            var entries = await _context.journalEntries
                .Include(j => j.JournalDetails)
                .ThenInclude(d => d.Account)
                .OrderByDescending(j => j.Date)
                .ToListAsync();

            return View(entries);
        }
            
     
        public IActionResult Create()
        {
            ViewBag.Accounts = new SelectList(_context.chartOfAccounts, "AccountID", "Name");
            return View();
        }
        // 1. إضافة قيد يومية
        // POST: JournalEntries/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JournalEntry entry, List<JournalDetail> Accounts)
        {
         

            if (ModelState.IsValid)
            {
                entry.RefNo = Guid.NewGuid().ToString();
                entry.CreatedBy = "1"; // مثال: رقم المستخدم
                entry.JournalDetails = Accounts;

                _context.Add(entry);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Accounts = new SelectList(_context.chartOfAccounts, "AccountID", "Name");
            return View(entry);
        }
        public void PostTransaction(string transactionType, decimal amount, string description)
        {
            var rule = _context.postingRules.Include(r => r.DebitAccount)
            .Include(r => r.CreditAccount).FirstOrDefault(r => r.Operation == transactionType);

            if (rule == null)
                throw new Exception($"No posting rule defined for {transactionType}");

            var entry = new JournalEntry
            {
                Date = DateTime.Now,
                Description = description,
             JournalDetails = new List<JournalDetail>
            {
                new JournalDetail {
                  
                    AccountID =rule.DebitAccountID,
                    Debit = amount,
                    Credit = 0
                },
                new JournalDetail {
                    AccountID = rule.CreditAccountID,
                    Debit = 0,
                    Credit = amount
                }
            }
            };

            _context.journalEntries.Add(entry);
            _context.SaveChanges();
        }
    
    }
}
