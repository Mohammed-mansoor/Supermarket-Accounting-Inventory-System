using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Security.Claims;

namespace Suppermaket.Controllers
{
    public class CashSessionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CashSessionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // عرض كل الجلسات
        public async Task<IActionResult> Index()
        {
            var sessions = await _context.cashSessions.Include(c => c.User).OrderByDescending(c => c.OpenTime).ToListAsync();
            return View(sessions);
        }
        // GET: CashSession/Details/5
        // GET: CashSession/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var session = await _context.cashSessions
                .Include(c => c.User)
                .Include(c => c.CashSessionTransactions) // يحتاج ان تضيف Navigation Property في الموديل
                .FirstOrDefaultAsync(c => c.SessionID == id);

            if (session == null)
                return NotFound();

            return View(session);
        }






    }
}
