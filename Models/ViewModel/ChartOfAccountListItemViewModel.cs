using System;
using System.Collections.Generic;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // ViewModel لقائمة الحسابات
    // =========================================================

    public class ChartOfAccountListItemViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public string TypeName { get; set; } = string.Empty;

        public string ParentName { get; set; } = "حساب رئيسي";

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public decimal Balance { get; set; }

        public bool IsSystemAccount { get; set; }

        public bool HasChildren { get; set; }

        public int JournalCount { get; set; }
    }

    public class ChartOfAccountIndexViewModel
    {
        public string? Search { get; set; }

        public string? Type { get; set; }

        public List<ChartOfAccountListItemViewModel> Accounts { get; set; } = new();

        public int TotalAccounts { get; set; }

        public decimal AssetsBalance { get; set; }

        public decimal LiabilitiesBalance { get; set; }

        public decimal EquityBalance { get; set; }

        public decimal RevenueBalance { get; set; }

        public decimal ExpenseBalance { get; set; }
    }

    // =========================================================
    // إنشاء / تعديل حساب
    // =========================================================

    public class ChartOfAccountFormViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public int? ParentID { get; set; }

        public bool IsSystemAccount { get; set; }
    }

    // =========================================================
    // تفاصيل الحساب
    // =========================================================

    public class JournalCounterpartViewModel
    {
        public int AccountID { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }
    }

    public class AccountJournalLineViewModel
    {
        public int DetailID { get; set; }

        public int EntryID { get; set; }

        public string RefNo { get; set; } = "-";

        public string Description { get; set; } = "-";

        public DateTime Date { get; set; }

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }

        public List<JournalCounterpartViewModel> Counterparts { get; set; } = new();
    }

    public class ChartOfAccountDetailsViewModel
    {
        public ChartOfAccount Account { get; set; } = null!;

        public string TypeName { get; set; } = string.Empty;

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public decimal Balance { get; set; }

        public int JournalCount { get; set; }

        public List<ChartOfAccount> Children { get; set; } = new();

        public List<AccountJournalLineViewModel> JournalLines { get; set; } = new();
    }

    // =========================================================
    // القيود اليومية
    // =========================================================

    public class JournalEntriesIndexViewModel
    {
        public string? Search { get; set; }

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public List<JournalEntry> Entries { get; set; } = new();

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }
    }

    public class JournalEntryDetailsViewModel
    {
        public JournalEntry Entry { get; set; } = null!;

        public decimal TotalDebit { get; set; }

        public decimal TotalCredit { get; set; }

        public bool IsBalanced { get; set; }
    }

    // =========================================================
    // تفاصيل القيود
    // =========================================================

    public class JournalDetailsIndexViewModel
    {
        public string? Search { get; set; }

        public int? AccountID { get; set; }

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public List<JournalDetail> Details { get; set; } = new();
    }

    // =========================================================
    // قواعد الترحيل
    // =========================================================

    public class PostingRuleFormViewModel
    {
        public int RuleID { get; set; }

        public string Operation { get; set; } = string.Empty;

        public int DebitAccountID { get; set; }

        public int CreditAccountID { get; set; }

        public string? Description { get; set; }
    }

    public class PostingRuleListItemViewModel
    {
        public int RuleID { get; set; }

        public string Operation { get; set; } = string.Empty;

        public string OperationName { get; set; } = string.Empty;

        public string DebitAccount { get; set; } = string.Empty;

        public string CreditAccount { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public bool IsSystemRule { get; set; }
    }
}
