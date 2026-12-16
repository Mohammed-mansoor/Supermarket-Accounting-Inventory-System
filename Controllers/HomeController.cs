using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using Suppermaket.Models;
using System.Diagnostics;

namespace Suppermaket.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            ILogger<HomeController> logger,
            ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // =========================================================
        // لوحة التحكم
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var today =
                DateTime.Today;

            var tomorrow =
                today.AddDays(1);

            var monthStart =
                new DateTime(
                    today.Year,
                    today.Month,
                    1);

            var nextMonth =
                monthStart.AddMonths(1);

            var year =
                today.Year;

            var model =
                new DashboardViewModel();

            // =====================================================
            // الرسوم الشهرية
            // =====================================================

            model.SalesChart =
                new List<MonthlyChartVM>();

            model.PurchaseChart =
                new List<MonthlyChartVM>();

            model.StockChart =
                new List<MonthlyChartVM>();

            for (var month = 1; month <= 12; month++)
            {
                var start =
                    new DateTime(
                        year,
                        month,
                        1);

                var end =
                    start.AddMonths(1);

                var salesAmount =
                    await _context.sales
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.Date >= start &&
                                x.Date < end)
                        .SumAsync(
                            x =>
                                (decimal?)x.TotalAmount)
                    ?? 0m;

                var purchaseAmount =
                    await _context.purchases
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.Date >= start &&
                                x.Date < end)
                        .SumAsync(
                            x =>
                                (decimal?)x.TotalAmount)
                    ?? 0m;

                // -------------------------------------------------
                // حركة المخزون الصافية
                // -------------------------------------------------
                var stockAmount =
                    await _context.stockMovements
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.Date >= start &&
                                x.Date < end)
                        .SumAsync(
                            x =>
                                (
                                    x.Type == "Purchase" ||
                                    x.Type == "SaleReturn"
                                )
                                    ? x.Quantity
                                    :
                                    (
                                        x.Type == "Sale" ||
                                        x.Type == "CreateSale" ||
                                        x.Type == "PurchaseReturn"
                                    )
                                        ? -x.Quantity
                                        : 0m);

                model.SalesChart.Add(
                    new MonthlyChartVM
                    {
                        Month =
                            month,

                        Amount =
                            salesAmount
                    });

                model.PurchaseChart.Add(
                    new MonthlyChartVM
                    {
                        Month =
                            month,

                        Amount =
                            purchaseAmount
                    });

                model.StockChart.Add(
                    new MonthlyChartVM
                    {
                        Month =
                            month,

                        Amount =
                            stockAmount
                    });
            }

            // =====================================================
            // العدادات
            // =====================================================

            model.CustomersCount =
                await _context.customers
                    .AsNoTracking()
                    .CountAsync();

            model.SuppliersCount =
                await _context.suppliers
                    .AsNoTracking()
                    .CountAsync();

            model.ProductsCount =
                await _context.products
                    .AsNoTracking()
                    .CountAsync();

            model.InvoiceCount =
                await _context.sales
                    .AsNoTracking()
                    .CountAsync()
                +
                await _context.purchases
                    .AsNoTracking()
                    .CountAsync();

            // =====================================================
            // اليوم
            // =====================================================

            model.TodaySales =
                await _context.sales
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Date >= today &&
                            x.Date < tomorrow)
                    .SumAsync(
                        x =>
                            (decimal?)x.TotalAmount)
                ?? 0m;

            model.TodayPurchases =
                await _context.purchases
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Date >= today &&
                            x.Date < tomorrow)
                    .SumAsync(
                        x =>
                            (decimal?)x.TotalAmount)
                ?? 0m;

            // =====================================================
            // الشهر
            // =====================================================

            model.MonthSales =
                await _context.sales
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Date >= monthStart &&
                            x.Date < nextMonth)
                    .SumAsync(
                        x =>
                            (decimal?)x.TotalAmount)
                ?? 0m;

            model.MonthPurchases =
                await _context.purchases
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Date >= monthStart &&
                            x.Date < nextMonth)
                    .SumAsync(
                        x =>
                            (decimal?)x.TotalAmount)
                ?? 0m;

            // =====================================================
            // الربح المحاسبي للشهر
            //
            // نستبعد قيود الإقفال CLOSE- حتى لا تؤثر على
            // عرض نتيجة الفترة التشغيلية.
            // =====================================================

            var monthJournalDetails =
                await _context.journalDetails
                    .AsNoTracking()
                    .Include(x => x.Account)
                    .Include(x => x.JournalEntry)
                    .Where(
                        x =>
                            x.JournalEntry != null &&
                            x.JournalEntry.Date >= monthStart &&
                            x.JournalEntry.Date < nextMonth &&
                            (
                                x.JournalEntry.RefNo == null ||
                                !x.JournalEntry.RefNo.StartsWith(
                                    "CLOSE-")
                            ) &&
                            x.Account != null &&
                            (
                                x.Account.Type == "Revenue" ||
                                x.Account.Type == "Expense"
                            ))
                    .ToListAsync();

            var revenue =
                monthJournalDetails
                    .Where(
                        x =>
                            x.Account!.Type ==
                            "Revenue")
                    .Sum(
                        x =>
                            x.Credit - x.Debit);

            var expenses =
                monthJournalDetails
                    .Where(
                        x =>
                            x.Account!.Type ==
                            "Expense")
                    .Sum(
                        x =>
                            x.Debit - x.Credit);

            model.Profit =
                revenue -
                expenses;

            // =====================================================
            // أفضل المنتجات
            // =====================================================

            model.TopProducts =
                await _context.saleDetails
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Where(
                        x => x.Product != null)
                    .GroupBy(
                        x => x.Product!.Name)
                    .Select(
                        g =>
                            new TopProductVM
                            {
                                Product =
                                    g.Key,

                                Qty =
                                    g.Sum(
                                        x => x.Quantity)
                            })
                    .OrderByDescending(
                        x => x.Qty)
                    .Take(10)
                    .ToListAsync();

            // =====================================================
            // المخزون المنخفض
            // =====================================================

            model.LowStock =
                await _context.inventories
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .Where(
                        x =>
                            x.Product != null &&
                            x.Quantity <= 10)
                    .OrderBy(
                        x => x.Quantity)
                    .Take(10)
                    .ToListAsync();

            // =====================================================
            // آخر المبيعات
            // =====================================================

            model.LastSales =
                await _context.sales
                    .AsNoTracking()
                    .Include(x => x.Customer)
                    .OrderByDescending(
                        x => x.Date)
                    .Take(10)
                    .ToListAsync();

            // =====================================================
            // آخر القيود
            // =====================================================

            model.LastJournals =
                await _context.journalEntries
                    .AsNoTracking()
                    .OrderByDescending(
                        x => x.Date)
                    .ThenByDescending(
                        x => x.EntryID)
                    .Take(10)
                    .ToListAsync();

            // =====================================================
            // آخر حركات الصندوق
            // =====================================================

            model.LastCashTransactions =
                await _context.CashSessionTransactions
                    .AsNoTracking()
                    .OrderByDescending(
                        x => x.Date)
                    .ThenByDescending(
                        x => x.TransactionID)
                    .Take(10)
                    .ToListAsync();

            // =====================================================
            // عدد الفواتير الآجلة
            // =====================================================

            model.CustomerDebts =
                await _context.sales
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.PaymentType ==
                            "Credit");

            model.SupplierDebts =
                await _context.purchases
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.Status ==
                            "Pending");

            // =====================================================
            // الصندوق
            // =====================================================

            model.OpenCash =
                await _context.cashSessions
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.CloseTime == null);

            var cashAccount =
                await _context.chartOfAccounts
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Code == "1110");

            model.CashBalance = 0m;

            if (cashAccount != null)
            {
                var cashTotals =
                    await _context.journalDetails
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.AccountID ==
                                cashAccount.AccountID)
                        .GroupBy(
                            x => x.AccountID)
                        .Select(
                            g => new
                            {
                                Debit =
                                    g.Sum(
                                        x => x.Debit),

                                Credit =
                                    g.Sum(
                                        x => x.Credit)
                            })
                        .FirstOrDefaultAsync();

                if (cashTotals != null)
                {
                    model.CashBalance =
                        cashTotals.Debit -
                        cashTotals.Credit;
                }
            }

            return View(model);
        }

        // =========================================================
        // Privacy
        // =========================================================
        [HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }

        // =========================================================
        // Error
        // =========================================================
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(
                new ErrorViewModel
                {
                    RequestId =
                        Activity.Current?.Id
                        ??
                        HttpContext.TraceIdentifier
                });
        }
    }
}