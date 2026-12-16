
namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // لوحة الفترات المحاسبية
    // =========================================================
    public class AccountingPeriodDashboardViewModel
    {
        public int TotalPeriods { get; set; }

        public int OpenPeriods { get; set; }

        public int ClosedPeriods { get; set; }

        public int? CurrentOpenPeriodId { get; set; }

        public DateTime? CurrentOpenStartDate { get; set; }

        public DateTime? CurrentOpenEndDate { get; set; }

        public List<AccountingPeriodListItemViewModel> Periods { get; set; }
            = new();
    }

    public class AccountingPeriodListItemViewModel
    {
        public int PeriodID { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public decimal NetProfit { get; set; }

        public bool IsCurrent { get; set; }
    }

    // =========================================================
    // مراجعة إقفال الفترة
    // =========================================================
    public class AccountingPeriodCloseViewModel
    {
        public int PeriodID { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal TotalExpenses { get; set; }

        public decimal NetProfit { get; set; }

        public int JournalEntriesCount { get; set; }

        public int UnbalancedEntriesCount { get; set; }

        public bool IsClosed { get; set; }

        public bool CanClose { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}