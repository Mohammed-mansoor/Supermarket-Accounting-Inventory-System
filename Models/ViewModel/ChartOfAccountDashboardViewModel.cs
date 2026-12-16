using Suppermaket.Models;

namespace Suppermaket.Models.ViewModel
{
    // ============================
    // الصفحة الرئيسية للدليل
    // ============================
    public class ChartOfAccountDashboardViewModel
    {
        public string Search { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public string Status { get; set; } = "all";

        public string Structure { get; set; } = "all";

        public int TotalCount { get; set; }

        public int MainCount { get; set; }

        public int SubCount { get; set; }

        public int ActiveCount { get; set; }

        public int JournalLinkedCount { get; set; }

        public List<AccountTreeNodeViewModel> Tree { get; set; }
            = new();
    }

    // ============================
    // عقدة شجرة الحسابات
    // ============================
    public class AccountTreeNodeViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public string TypeName { get; set; } = string.Empty;

        public int? ParentID { get; set; }

        public bool IsActive { get; set; }

        public bool IsSystem { get; set; }

        public bool AllowPosting { get; set; }

        public decimal DirectBalance { get; set; }

        public decimal Balance { get; set; }

        public int DirectJournalCount { get; set; }

        public int Depth { get; set; }

        public List<AccountTreeNodeViewModel> Children { get; set; }
            = new();

        public bool HasChildren => Children.Count > 0;
    }

    // ============================
    // نموذج إضافة / تعديل الحساب
    // ============================
    public class ChartOfAccountEditorViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Type { get; set; } = "Asset";

        public int? ParentID { get; set; }

        public bool AllowPosting { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public bool IsSystem { get; set; }

        public bool HasChildren { get; set; }
    }

    // ============================
    // تفاصيل الحساب
    // ============================
    public class AccountDetailsDashboardViewModel
    {
        public ChartOfAccount Account { get; set; } = default!;

        public string TypeName { get; set; } = string.Empty;

        public bool IsSystem { get; set; }

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public decimal Balance { get; set; }

        public string BalanceNatureName { get; set; } = string.Empty;

        public int JournalCount { get; set; }

        public int PeriodJournalCount { get; set; }

        public decimal OpeningBalance { get; set; }

        public decimal PeriodDebit { get; set; }

        public decimal PeriodCredit { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public List<ChartOfAccount> Children { get; set; }
            = new();

        public List<AccountLedgerLineViewModel> LedgerLines { get; set; }
            = new();

        public List<AccountCounterpartSummaryViewModel> Counterparts { get; set; }
            = new();

        public List<AccountPostingRuleItemViewModel> PostingRules { get; set; }
            = new();
    }

    // ============================
    // سطر كشف الحساب
    // ============================
    public class AccountLedgerLineViewModel
    {
        public int DetailID { get; set; }

        public int EntryID { get; set; }

        public string RefNo { get; set; } = "-";

        public string Description { get; set; } = "-";

        public DateTime Date { get; set; }

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }

        public decimal RunningBalance { get; set; }

        public List<AccountCounterpartViewModel> Counterparts { get; set; }
            = new();
    }

    // ============================
    // الحسابات المقابلة لكل قيد
    // ============================
    public class AccountCounterpartViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = "-";

        public string Name { get; set; } = "حساب غير معروف";

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }
    }

    // ============================
    // ملخص الحسابات المقابلة
    // ============================
    public class AccountCounterpartSummaryViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = "-";

        public string Name { get; set; } = "حساب غير معروف";

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }

        public decimal Net { get; set; }

        public int JournalCount { get; set; }
    }

    // ============================
    // قواعد الترحيل المرتبطة
    // ============================
    public class AccountPostingRuleItemViewModel
    {
        public string Operation { get; set; } = string.Empty;

        public string OperationName { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string DebitAccountCode { get; set; } = "-";

        public string DebitAccountName { get; set; } = "-";

        public string CreditAccountCode { get; set; } = "-";

        public string CreditAccountName { get; set; } = "-";

        public bool IsDebitSide { get; set; }

        public bool IsCreditSide { get; set; }
    }
}