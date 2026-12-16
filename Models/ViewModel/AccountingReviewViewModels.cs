
using System.ComponentModel.DataAnnotations;
using Suppermaket.Models;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // لوحة القيود اليومية
    // =========================================================
    public class JournalEntriesDashboardViewModel
    {
        public string? Search { get; set; }

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public string Status { get; set; } = "all";

        public int TotalEntries { get; set; }

        public int BalancedEntries { get; set; }

        public int UnbalancedEntries { get; set; }

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public List<JournalEntryListItemViewModel> Entries { get; set; }
            = new();
    }

    public class JournalEntryListItemViewModel
    {
        public int EntryID { get; set; }

        public DateTime Date { get; set; }

        public string RefNo { get; set; } = "-";

        public string Description { get; set; } = "-";

        public string UserName { get; set; } = "-";

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public decimal Difference { get; set; }

        public bool IsBalanced { get; set; }

        public int LinesCount { get; set; }
    }

    // =========================================================
    // مراجعة قيد
    // =========================================================
    public class JournalEntryReviewViewModel
    {
        public JournalEntry Entry { get; set; } = default!;

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public decimal Difference { get; set; }

        public bool IsBalanced { get; set; }

        public int LinesCount { get; set; }
    }

    // =========================================================
    // لوحة تفاصيل القيود
    // =========================================================
    public class JournalDetailsDashboardViewModel
    {
        public string? Search { get; set; }

        public int? AccountID { get; set; }

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public string Nature { get; set; } = "all";

        public int DetailsCount { get; set; }

        public int EntryCount { get; set; }

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public List<JournalDetailListItemViewModel> Details { get; set; }
            = new();
    }

    public class JournalDetailListItemViewModel
    {
        public int DetailID { get; set; }

        public int EntryID { get; set; }

        public DateTime Date { get; set; }

        public string RefNo { get; set; } = "-";

        public string Description { get; set; } = "-";

        public string AccountCode { get; set; } = "-";

        public string AccountName { get; set; } = "-";

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }

        public string Nature { get; set; } = "-";
    }

    // =========================================================
    // لوحة قواعد الترحيل
    // =========================================================
    public class PostingRulesDashboardViewModel
    {
        public string? Search { get; set; }

        public string Group { get; set; } = "all";

        public int TotalRules { get; set; }

        public int SystemRules { get; set; }

        public int GroupsCount { get; set; }

        public List<PostingRuleDashboardItemViewModel> Rules { get; set; }
            = new();
    }

    public class PostingRuleDashboardItemViewModel
    {
        public int RuleID { get; set; }

        public string Operation { get; set; } = string.Empty;

        public string OperationName { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;

        public string HelpText { get; set; } = string.Empty;

        public string DebitAccount { get; set; } = "-";

        public string CreditAccount { get; set; } = "-";

        public string Description { get; set; } = "-";

        public bool IsSystemRule { get; set; }
    }

    // =========================================================
    // نموذج إنشاء / تعديل قاعدة
    // =========================================================
    public class PostingRuleEditorViewModel
    {
        public int RuleID { get; set; }

        [Required]
        public string Operation { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int DebitAccountID { get; set; }

        [Range(1, int.MaxValue)]
        public int CreditAccountID { get; set; }

        public string? Description { get; set; }
    }

    // =========================================================
    // تفاصيل قاعدة الترحيل
    // =========================================================
    public class PostingRuleReviewViewModel
    {
        public PostingRule Rule { get; set; } = default!;

        public string OperationName { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;

        public string HelpText { get; set; } = string.Empty;

        public bool IsSystemRule { get; set; }
    }
}