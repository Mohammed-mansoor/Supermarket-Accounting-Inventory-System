using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;

namespace Suppermaket.Controllers
{
   // [Authorize(Roles = "Admin")]
    public class AuditController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuditController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // تقرير سجل النشاطات
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? actionType,
            DateTime? fromDate,
            DateTime? toDate,
            int page = 1)
        {
            const int pageSize = 50;

            if (page < 1)
                page = 1;

            var query =
                _context.AuditLogs
                    .AsNoTracking()
                    .AsQueryable();

            // --------------------------------------------------------
            // البحث
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    (x.UserName != null &&
                     x.UserName.Contains(search))
                    ||
                    (x.ActionType != null &&
                     x.ActionType.Contains(search))
                    ||
                    (x.EntityName != null &&
                     x.EntityName.Contains(search))
                    ||
                    (x.EntityId != null &&
                     x.EntityId.Contains(search))
                    ||
                    (x.Description != null &&
                     x.Description.Contains(search))
                    ||
                    (x.RequestPath != null &&
                     x.RequestPath.Contains(search))
                    ||
                    (x.IpAddress != null &&
                     x.IpAddress.Contains(search)));
            }

            // --------------------------------------------------------
            // نوع العملية
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(actionType))
            {
                query = query.Where(
                    x => x.ActionType == actionType);
            }

            // --------------------------------------------------------
            // من تاريخ
            // --------------------------------------------------------

            if (fromDate.HasValue)
            {
                var start =
                    fromDate.Value.Date;

                query =
                    query.Where(
                        x => x.Date >= start);
            }

            // --------------------------------------------------------
            // إلى تاريخ
            // --------------------------------------------------------

            if (toDate.HasValue)
            {
                var end =
                    toDate.Value.Date.AddDays(1);

                query =
                    query.Where(
                        x => x.Date < end);
            }

            // --------------------------------------------------------
            // العدد الإجمالي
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
            // البيانات
            // --------------------------------------------------------

            var logs =
                await query
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(
                        x => x.AuditLogId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

            // --------------------------------------------------------
            // أنواع العمليات
            // --------------------------------------------------------

            var actionTypes =
                await _context.AuditLogs
                    .AsNoTracking()
                    .Select(x => x.ActionType)
                    .Where(x => x != null)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync();

            var model =
                new AuditLogIndexVM
                {
                    Logs = logs,

                    Search = search,

                    ActionType = actionType,

                    FromDate = fromDate,

                    ToDate = toDate,

                    Page = page,

                    PageSize = pageSize,

                    TotalCount = totalCount,

                    TotalPages = totalPages,

                    ActionTypes = actionTypes!
                };

            return View(model);
        }

        // ============================================================
        // تفاصيل سجل النشاط
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Details(
            long id)
        {
            var log =
                await _context.AuditLogs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.AuditLogId == id);

            if (log == null)
                return NotFound();

            return View(log);
        }
    }
}