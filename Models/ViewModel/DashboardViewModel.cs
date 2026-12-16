public class DashboardViewModel
{
    // مؤشرات رئيسية
    public int CustomersCount { get; set; }
    public int SuppliersCount { get; set; }
    public int ProductsCount { get; set; }
    public int InvoiceCount { get; set; }

    // اليوم
    public decimal TodaySales { get; set; }
    public decimal TodayPurchases { get; set; }

    // الشهر
    public decimal MonthSales { get; set; }
    public decimal MonthPurchases { get; set; }
    public decimal Profit { get; set; }

    // الصندوق
    public decimal CashBalance { get; set; }

    // الذمم
    public int CustomerDebts { get; set; }
    public int SupplierDebts { get; set; }

    // تنبيهات
    public bool OpenCash { get; set; }

    // جداول
    public List<TopProductVM> TopProducts { get; set; } = new();

    public List<Inventory> LowStock { get; set; } = new();

    public List<Sale> LastSales { get; set; } = new();

    public List<CashSessionTransaction> LastCashTransactions { get; set; } = new();

    public List<JournalEntry> LastJournals { get; set; } = new();

    // الرسوم البيانية
    public List<MonthlyChartVM> SalesChart { get; set; } = new();

    public List<MonthlyChartVM> PurchaseChart { get; set; } = new();

    public List<MonthlyChartVM> StockChart { get; set; } = new();
}
//2) ViewModel للرسوم
public class MonthlyChartVM
{
    public int Month { get; set; }

    public decimal Amount { get; set; }
}
public class TopProductVM
{
    public string   Product{ get; set; }

    public decimal Qty { get; set; }
}



