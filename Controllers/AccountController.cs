using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suppermaket.Data;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Suppermaket.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> Signinmanager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> _userManager,
            SignInManager<ApplicationUser> _SignInManager,
            ApplicationDbContext context)
        {
            userManager = _userManager;
            Signinmanager = _SignInManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _context.applicationUsers.ToListAsync();
            return View(users);
        }

        [HttpGet]
        public IActionResult AddAdmin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAdmin(RegisterUserViewModel newUserVM)
        {
            if (ModelState.IsValid)
            {
                ApplicationUser usermodel = new ApplicationUser
                {
                    UserName = newUserVM.UserName,
                    FullName = newUserVM.FullName,
                    Role = newUserVM.Role,
                    CreatedAt = DateTime.Now
                };

                IdentityResult result = await userManager.CreateAsync(usermodel, newUserVM.Password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(usermodel, "Admin");
                    await Signinmanager.SignInAsync(usermodel, false);
                    return RedirectToAction("Index", "Categories");
                }
                else
                {
                    foreach (var item in result.Errors)
                    {
                        ModelState.AddModelError("", item.Description);
                    }
                }
            }
            return View(newUserVM);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUserViewModel newUserVM)
        {
            if (ModelState.IsValid)
            {
                ApplicationUser usermodel = new ApplicationUser
                {
                    UserName = newUserVM.UserName,
                    FullName = newUserVM.FullName,
                    Role = newUserVM.Role,
                    CreatedAt = DateTime.Now
                };

                IdentityResult result = await userManager.CreateAsync(usermodel, newUserVM.Password);
                if (result.Succeeded)
                {
                    await Signinmanager.SignInAsync(usermodel, false);
                    return RedirectToAction("Index", "Categories");
                }
                else
                {
                    foreach (var item in result.Errors)
                    {
                        ModelState.AddModelError("", item.Description);
                    }
                }
            }
            return View(newUserVM);
        }

        // صفحة تسجيل الدخول
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel UserVm)
        {
            // التحقق من صحة البيانات المدخلة
            if (ModelState.IsValid)
            {
                // البحث عن المستخدم باسم المستخدم
                ApplicationUser usermodel =
                    await userManager.FindByNameAsync(
                        UserVm.UserName);

                if (usermodel != null)
                {
                    // التحقق من كلمة المرور
                    bool found =
                        await userManager.CheckPasswordAsync(
                            usermodel,
                            UserVm.PAssword);

                    if (found)
                    {
                        // تسجيل دخول المستخدم
                        await Signinmanager.SignInAsync(
                            usermodel,
                            UserVm.RememberMe);

                        // فتح جلسة صندوق تلقائياً
                        // إذا لم يكن لديه جلسة مفتوحة
                        await OpenCashSessionIfNotExists(
                            usermodel.Id);

                        // الانتقال للصفحة الرئيسية
                        return RedirectToAction(
                            "Index",
                            "Categories");
                    }
                }

                // رسالة خطأ إذا كانت البيانات غير صحيحة
                ModelState.AddModelError(
                    "",
                    "اسم المستخدم أو كلمة المرور غير صحيحة");
            }

            return View(UserVm);
        }

        // تسجيل الخروج
        public async Task<IActionResult> Logout()
        {
            // جلب رقم المستخدم الحالي
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // إغلاق جلسة الصندوق المفتوحة للمستخدم
            if (!string.IsNullOrEmpty(userId))
            {
                await CloseCashSessionIfExists(userId);
            }

            // تسجيل خروج المستخدم من النظام
            await Signinmanager.SignOutAsync();

            // العودة لصفحة تسجيل الدخول
            return RedirectToAction(
                "Login",
                "Account");
        }

        // فتح جلسة صندوق جديدة إذا لم توجد جلسة مفتوحة
        private async Task OpenCashSessionIfNotExists(
            string userId)
        {
            // البحث عن جلسة مفتوحة للمستخدم
            var openSession =
                await _context.cashSessions
                .FirstOrDefaultAsync(x =>
                    x.UserID == userId &&
                    x.CloseTime == null);

            // إذا لم توجد جلسة مفتوحة
            if (openSession == null)
            {
                var session = new CashSession
                {
                    // صاحب الجلسة
                    UserID = userId,

                    // وقت فتح الجلسة
                    OpenTime = DateTime.Now,

                    // الرصيد الافتتاحي
                    OpeningBalance = 0m,

                    // الرصيد الحالي داخل الصندوق
                    // يتم تحديثه أثناء البيع والشراء والقبض والصرف
                    ClosingBalance = 0m,

                    // الفرق بين الرصيد الافتتاحي والنهائي
                    Difference = 0m
                };

                _context.cashSessions.Add(session);

                await _context.SaveChangesAsync();
            }
        }

        // إغلاق جلسة الصندوق المفتوحة للمستخدم
        private async Task CloseCashSessionIfExists(
            string userId)
        {
            // البحث عن الجلسة المفتوحة
            var session =
                await _context.cashSessions
                .FirstOrDefaultAsync(x =>
                    x.UserID == userId &&
                    x.CloseTime == null);

            if (session != null)
            {
                // تسجيل وقت الإغلاق
                session.CloseTime = DateTime.Now;

                // حساب الفرق بين الرصيد الافتتاحي والرصيد النهائي
                session.Difference =
                    session.ClosingBalance -
                    session.OpeningBalance;

                // حفظ التعديلات
                _context.cashSessions.Update(session);

                await _context.SaveChangesAsync();
            }
        }
        //                                                                             شاشه اختيار الحسابات
        public async Task<IActionResult> GeneralLedgerAccounts()
        {
            var accounts = await _context.chartOfAccounts
                .Where(a =>
                    _context.journalDetails
                    .Any(j => j.AccountID == a.AccountID))
                .OrderBy(a => a.Code)
                .ToListAsync();

            return View(accounts);
        }
        //                                                              شاشه الاستاذ العام 
        [HttpGet]
        public async Task<IActionResult> GeneralLedger(
    int accountId,
    DateTime? fromDate,
    DateTime? toDate)
        {
            var account = await _context.chartOfAccounts
                .FirstOrDefaultAsync(x => x.AccountID == accountId);

            if (account == null)
                return NotFound();

            var query = _context.journalDetails
                .Include(x => x.JournalEntry)
                .Where(x => x.AccountID == accountId);

            if (fromDate.HasValue)
                query = query.Where(x =>
                    x.JournalEntry.Date >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(x =>
                    x.JournalEntry.Date <= toDate.Value);

            var rows = await query
                .OrderBy(x => x.JournalEntry.Date)
                .ThenBy(x => x.DetailID)
                .Select(x => new GeneralLedgerRowVM
                {
                    Date = x.JournalEntry.Date,
                    RefNo = x.JournalEntry.RefNo,
                    Description = x.JournalEntry.Description,
                    Debit = x.Debit,
                    Credit = x.Credit
                })
                .ToListAsync();

            decimal runningBalance = 0;

            foreach (var row in rows)
            {
                if (account.Type == "Asset" ||
                    account.Type == "Expense")
                {
                    runningBalance +=
                        row.Debit - row.Credit;
                }
                else
                {
                    runningBalance +=
                        row.Credit - row.Debit;
                }

                row.Balance = runningBalance;
            }

            ViewBag.AccountID = account.AccountID;
            ViewBag.AccountCode = account.Code;
            ViewBag.AccountName = account.Name;

            ViewBag.TotalDebit =
                rows.Sum(x => x.Debit);

            ViewBag.TotalCredit =
                rows.Sum(x => x.Credit);

            ViewBag.FinalBalance =
                runningBalance;

            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            return View(rows);
        }
        //                                                                      شاشه ميزان المراجعه
        //
        // 
        public async Task<IActionResult> TrialBalance()
        {
            var accounts = await _context.chartOfAccounts
                .OrderBy(a => a.Code)
                .ToListAsync();

            var model = new List<TrialBalanceVM>();

            foreach (var account in accounts)
            {
                var details = await _context.journalDetails
                    .Where(d => d.AccountID == account.AccountID)
                    .ToListAsync();

                if (!details.Any())
                    continue;

                decimal debit =
                    details.Sum(x => x.Debit);

                decimal credit =
                    details.Sum(x => x.Credit);

                decimal balance;

                if (account.Type == "Asset" ||
                    account.Type == "Expense")
                {
                    balance = debit - credit;

                    if (balance > 0)
                    {
                        model.Add(new TrialBalanceVM
                        {
                            AccountID = account.AccountID,
                            AccountCode = account.Code,
                            AccountName = account.Name,
                            Debit = balance,
                            Credit = 0
                        });
                    }
                }
                else
                {
                    balance = credit - debit;

                    if (balance > 0)
                    {
                        model.Add(new TrialBalanceVM
                        {
                            AccountID = account.AccountID,
                            AccountCode = account.Code,
                            AccountName = account.Name,
                            Debit = 0,
                            Credit = balance
                        });
                    }
                }
            }

            ViewBag.TotalDebit =
                model.Sum(x => x.Debit);

            ViewBag.TotalCredit =
                model.Sum(x => x.Credit);

            return View(model);
        }
        //
        //
        //                                      قايمه الدخل
        [HttpGet]
        public async Task<IActionResult> IncomeStatement(
         DateTime? fromDate,
         DateTime? toDate)
        {
            var details = _context.journalDetails
                .Include(x => x.Account)
                .Include(x => x.JournalEntry)
                .AsQueryable();

            if (fromDate.HasValue)
            {
                details = details.Where(x =>
                    x.JournalEntry.Date >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                details = details.Where(x =>
                    x.JournalEntry.Date <= toDate.Value);
            }

            // الإيرادات
            decimal salesRevenue =
                await details
                .Where(x => x.AccountID == 6100)
                .SumAsync(x => x.Credit - x.Debit);

            // مردودات المبيعات
            decimal salesReturns =
                await details
                .Where(x => x.AccountID == 6300)
                .SumAsync(x => x.Debit - x.Credit);

            decimal netSales =
                salesRevenue - salesReturns;

            // تكلفة البضاعة
            decimal cogs =
                await details
                .Where(x => x.AccountID == 7000)
                .SumAsync(x => x.Debit - x.Credit);

            decimal grossProfit =
                netSales - cogs;

            // مصاريف التشغيل
            decimal operatingExpenses =
                await details
                .Where(x =>
                    x.AccountID == 7110 ||
                    x.AccountID == 7120 ||
                    x.AccountID == 7130 ||
                    x.AccountID == 7140 ||
                    x.AccountID == 7150)
                .SumAsync(x => x.Debit - x.Credit);

            // مصاريف أخرى
            decimal otherExpenses =
                await details
                .Where(x =>
                    x.AccountID == 7210 ||
                    x.AccountID == 7220)
                .SumAsync(x => x.Debit - x.Credit);

            decimal totalExpenses =
                operatingExpenses + otherExpenses;

            decimal netIncome =
                grossProfit - totalExpenses;

            var model = new IncomeStatementVM
            {
                SalesRevenue = salesRevenue,
                SalesReturns = salesReturns,
                NetSales = netSales,
                CostOfGoodsSold = cogs,
                GrossProfit = grossProfit,
                OperatingExpenses = operatingExpenses,
                OtherExpenses = otherExpenses,
                TotalExpenses = totalExpenses,
                NetIncome = netIncome
            };

            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            return View(model);
        }

        //                                                 تغيير حقوق الملكيه 
        public IActionResult StatementOfChangesInEquity()
        {
            // رأس المال
            decimal capitalBalance =
                _context.journalDetails
                .Where(x => x.AccountID == 5100)
                .Sum(x => x.Credit - x.Debit);

            // المسحوبات الشخصية
            decimal withdrawals =
                _context.journalDetails
                .Where(x => x.AccountID == 5300)
                .Sum(x => x.Debit - x.Credit);

            // الإيرادات
            decimal revenues =
                _context.journalDetails
                .Include(x => x.Account)
                .Where(x => x.Account.Type == "Revenue")
                .Sum(x => x.Credit - x.Debit);

            // المصروفات
            decimal expenses =
                _context.journalDetails
                .Include(x => x.Account)
                .Where(x => x.Account.Type == "Expense")
                .Sum(x => x.Debit - x.Credit);

            decimal netProfit = revenues - expenses;

            var vm = new StatementOfEquityVM
            {
                OpeningCapital = capitalBalance,
                AdditionalCapital = capitalBalance,
                Withdrawals = withdrawals,
                NetProfit = netProfit,
                ClosingEquity =
                    capitalBalance +
                    netProfit -
                    withdrawals
            };

            return View(vm);
        }
        [HttpGet]
        public IActionResult BalanceSheet()
        {
            decimal GetBalance(int accountId)
            {
                var account = _context.chartOfAccounts
                    .FirstOrDefault(x => x.AccountID == accountId);

                if (account == null)
                    return 0;

                var details = _context.journalDetails
                    .Where(x => x.AccountID == accountId);

                decimal debit = details.Sum(x => x.Debit);
                decimal credit = details.Sum(x => x.Credit);

                if (account.Type == "Asset" ||
                    account.Type == "Expense")
                {
                    return debit - credit;
                }

                return credit - debit;
            }

            // الأصول المتداولة
            decimal cash = GetBalance(1110);
            decimal bank = GetBalance(1120);
            decimal receivables = GetBalance(1200);
            decimal inventory = GetBalance(1300);
            decimal prepaid = GetBalance(1400);

            decimal currentAssets =
                cash +
                bank +
                receivables +
                inventory +
                prepaid;

            // الأصول الثابتة
            decimal buildings = GetBalance(2100);
            decimal machines = GetBalance(2200);
            decimal furniture = GetBalance(2300);
            decimal cars = GetBalance(2400);

            decimal fixedAssets =
                buildings +
                machines +
                furniture +
                cars;

            decimal totalAssets =
                currentAssets +
                fixedAssets;

            // الخصوم المتداولة
            decimal suppliers = GetBalance(3100);
            decimal notesPayable = GetBalance(3200);
            decimal accruedExpenses = GetBalance(3300);

            decimal currentLiabilities =
                suppliers +
                notesPayable +
                accruedExpenses;

            // الخصوم طويلة الأجل
            decimal loans = GetBalance(4100);

            decimal totalLiabilities =
                currentLiabilities +
                loans;

            // حقوق الملكية
            decimal capital =
                GetBalance(5100);

            decimal retainedEarnings =
                GetBalance(5200);

            decimal withdrawals =
                Math.Abs(GetBalance(5300));

            // الإيرادات
            decimal revenues =
                _context.journalDetails
                .Where(x =>
                    x.Account.Type == "Revenue")
                .Sum(x =>
                    x.Credit - x.Debit);

            // المصروفات
            decimal expenses =
                _context.journalDetails
                .Where(x =>
                    x.Account.Type == "Expense")
                .Sum(x =>
                    x.Debit - x.Credit);

            decimal netProfit =
                revenues - expenses;

            decimal equity =
                capital +
                retainedEarnings +
                netProfit -
                withdrawals;

            var vm = new BalanceSheetVM
            {
                CurrentAssets = currentAssets,
                FixedAssets = fixedAssets,
                TotalAssets = totalAssets,

                CurrentLiabilities = currentLiabilities,
                LongTermLiabilities = loans,
                TotalLiabilities = totalLiabilities,

                Equity = equity,

                TotalLiabilitiesAndEquity =
                    totalLiabilities + equity,

                IsBalanced =
                    Math.Round(totalAssets, 2) ==
                    Math.Round(totalLiabilities + equity, 2)
            };

            return View(vm);
        }
        [HttpGet]
        public IActionResult CustomerAging()
        {
            var today = DateTime.Today;

            var report =
                new List<CustomerAgingVM>();

            var customers =
                _context.customers
                .OrderBy(x => x.Name)
                .ToList();

            foreach (var customer in customers)
            {
                decimal current = 0;
                decimal d30 = 0;
                decimal d60 = 0;
                decimal d90 = 0;
                decimal over90 = 0;

                var sales =
                    _context.sales
                    .Where(x =>
                        x.CustomerID ==
                        customer.CustomerID)
                    .ToList();

                foreach (var sale in sales)
                {
                    decimal paidAmount =
                        _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Sale"
                            &&
                            x.InvoiceID == sale.SaleID)
                        .Sum(x => (decimal?)x.AllocatedAmount)
                        ?? 0;

                    decimal remaining =
                        sale.TotalAmount - paidAmount;

                    if (remaining <= 0)
                        continue;

                    int days =
                        (today - sale.Date.Date).Days;

                    if (days <= 30)
                        current += remaining;

                    else if (days <= 60)
                        d30 += remaining;

                    else if (days <= 90)
                        d60 += remaining;

                    else if (days <= 120)
                        d90 += remaining;

                    else
                        over90 += remaining;
                }

                // آخر عملية سداد للعميل

                var customerPaymentIds =
                    _context.paymentAllocations
                    .Where(x =>
                        x.InvoiceType == "Sale")
                    .Join(
                        _context.sales,
                        pa => pa.InvoiceID,
                        s => s.SaleID,
                        (pa, s) => new
                        {
                            pa,
                            s
                        })
                    .Where(x =>
                        x.s.CustomerID ==
                        customer.CustomerID)
                    .Select(x =>
                        x.pa.PaymentID)
                    .Distinct()
                    .ToList();

                var lastPayment =
                    _context.payments
                    .Where(x =>
                        customerPaymentIds.Contains(
                            x.PaymentID))
                    .OrderByDescending(x => x.Date)
                    .FirstOrDefault();

                if ((current + d30 + d60 + d90 + over90) > 0)
                {
                    report.Add(
                        new CustomerAgingVM
                        {
                            CustomerID =
                                customer.CustomerID,

                            CustomerName =
                                customer.Name,

                            Current =
                                current,

                            Days30 =
                                d30,

                            Days60 =
                                d60,

                            Days90 =
                                d90,

                            Over90 =
                                over90,

                            LastPaymentDate =
                                lastPayment?.Date,

                            RecentPayments =
                                lastPayment?.Amount ?? 0
                        });
                }
            }

            // ترتيب أكبر المدينين أولاً

            report =
                report
                .OrderByDescending(x => x.Total)
                .ToList();

            // العملاء الذين سددوا خلال آخر 30 يوم

            ViewBag.ActiveCustomers =
                report
                .Where(x =>
                    x.LastPaymentDate.HasValue
                    &&
                    x.LastPaymentDate.Value >=
                    today.AddDays(-30))
                .OrderByDescending(x =>
                    x.LastPaymentDate)
                .ToList();

            // أعلى المدينين

            ViewBag.TopDebtors =
                report
                .OrderByDescending(x => x.Total)
                .Take(10)
                .ToList();

            ViewBag.TotalCurrent =
                report.Sum(x => x.Current);

            ViewBag.Total30 =
                report.Sum(x => x.Days30);

            ViewBag.Total60 =
                report.Sum(x => x.Days60);

            ViewBag.Total90 =
                report.Sum(x => x.Days90);

            ViewBag.TotalOver90 =
                report.Sum(x => x.Over90);

            ViewBag.GrandTotal =
                report.Sum(x => x.Total);

            return View(report);
        }

        //                                      تفرير الموردين اعمار                                                    
        [HttpGet]
        public IActionResult SupplierAging()
        {
            var today = DateTime.Today;

            var report =
                new List<SupplierAgingVM>();

            var suppliers =
                _context.suppliers
                .OrderBy(x => x.Name)
                .ToList();

            foreach (var supplier in suppliers)
            {
                decimal current = 0;
                decimal d30 = 0;
                decimal d60 = 0;
                decimal d90 = 0;
                decimal over90 = 0;

                var purchases =
                    _context.purchases
                    .Where(x =>
                        x.SupplierID ==
                        supplier.SupplierID)
                    .ToList();

                foreach (var purchase in purchases)
                {
                    decimal paidAmount =
                        _context.paymentAllocations
                        .Where(x =>
                            x.InvoiceType == "Purchase"
                            &&
                            x.InvoiceID == purchase.PurchaseID)
                        .Sum(x => (decimal?)x.AllocatedAmount)
                        ?? 0;

                    decimal remaining =
                        purchase.TotalAmount -
                        paidAmount;

                    if (remaining <= 0)
                        continue;

                    int days =
                        (today - purchase.Date.Date).Days;

                    if (days <= 30)
                        current += remaining;

                    else if (days <= 60)
                        d30 += remaining;

                    else if (days <= 90)
                        d60 += remaining;

                    else if (days <= 120)
                        d90 += remaining;

                    else
                        over90 += remaining;
                }

                var lastPayment =
                    (from pa in _context.paymentAllocations
                     join p in _context.payments
                     on pa.PaymentID equals p.PaymentID
                     where pa.InvoiceType == "Purchase"
                     select p)
                    .OrderByDescending(x => x.Date)
                    .FirstOrDefault();

                if ((current + d30 + d60 + d90 + over90) > 0)
                {
                    report.Add(
                        new SupplierAgingVM
                        {
                            SupplierID =
                                supplier.SupplierID,

                            SupplierName =
                                supplier.Name,

                            Current = current,

                            Days30 = d30,

                            Days60 = d60,

                            Days90 = d90,

                            Over90 = over90,

                            LastPaymentDate =
                                lastPayment?.Date,

                            RecentPayments =
                                lastPayment?.Amount ?? 0
                        });
                }
            }

            report =
                report
                .OrderByDescending(x => x.Total)
                .ToList();

            ViewBag.ActiveSuppliers =
                report
                .Where(x =>
                    x.LastPaymentDate.HasValue &&
                    x.LastPaymentDate.Value >=
                    today.AddDays(-30))
                .ToList();

            ViewBag.TotalCurrent =
                report.Sum(x => x.Current);

            ViewBag.Total30 =
                report.Sum(x => x.Days30);

            ViewBag.Total60 =
                report.Sum(x => x.Days60);

            ViewBag.Total90 =
                report.Sum(x => x.Days90);

            ViewBag.TotalOver90 =
                report.Sum(x => x.Over90);

            ViewBag.GrandTotal =
                report.Sum(x => x.Total);

            return View(report);
        }

        //                                                              كرت الصنف

        public IActionResult StockCard(int productId)
        {
            var product = _context.products
                .FirstOrDefault(x => x.ProductID == productId);

            if (product == null)
                return NotFound();

            var movements = _context.stockMovements
                .Where(x => x.ProductID == productId)
                .OrderBy(x => x.Date)
                .ToList();

            List<StockCardViewModel> rows =
                new List<StockCardViewModel>();

            decimal balance = 0;

            foreach (var item in movements)
            {
                decimal qtyIn = 0;
                decimal qtyOut = 0;

                switch (item.Type)
                {
                    case "Purchase":
                        qtyIn = item.Quantity;
                        balance += item.Quantity;
                        break;

                    case "Sale":
                    case "CreateSale":
                        qtyOut = item.Quantity;
                        balance -= item.Quantity;
                        break;

                    case "SaleReturn":
                        qtyIn = item.Quantity;
                        balance += item.Quantity;
                        break;

                    case "PurchaseReturn":
                        qtyOut = item.Quantity;
                        balance -= item.Quantity;
                        break;
                }

                rows.Add(new StockCardViewModel
                {
                    Date = item.Date,
                    Type = item.Type,
                    RefNo = $"{item.RefTable}-{item.RefID}",
                    QtyIn = qtyIn,
                    QtyOut = qtyOut,
                    Balance = balance
                });
            }
        
            ViewBag.ProductName = product.Name;
            ViewBag.Barcode = product.Barcode;

            var inventory = _context.inventories
                .FirstOrDefault(x => x.ProductID == productId);

            ViewBag.CurrentBalance = inventory?.Quantity ?? 0;

            ViewBag.StockValue =
                (inventory?.Quantity ?? 0) *
                (product?.Cost?? 0);

            ViewBag.LastMovement =
                rows
                .OrderByDescending(x => x.Date)
                .FirstOrDefault()?.Date;

            ViewBag.TotalPurchased = rows.Sum(x => x.QtyIn);
            ViewBag.TotalSold = rows.Sum(x => x.QtyOut);
            ViewBag.MovementCount = rows.Count;

            ViewBag.ProductName = product.Name;

            ViewBag.CurrentBalance = balance;


            return View(rows);
        }


        //                                                   صفحه اختيار المنتج
        public IActionResult StockCards()
        {
            var products = _context.products
                .OrderBy(x => x.Name)
                .ToList();

            return View(products);
        }
    }

}
