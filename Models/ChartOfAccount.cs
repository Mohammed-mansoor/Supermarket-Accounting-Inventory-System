
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Xml.Linq;

public class ChartOfAccount//الدليل المحاسبس
{
    [Key]
  
    public int AccountID { get; set; }

    [Required, Display(Name = "Code")]
    public string Code { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    [Required, Display(Name = "Type")]
    public string Type { get; set; } // Asset, Liability, Equity, Revenue, Expense

    [Display(Name = "ParentName")]
    public int? ParentID { get; set; }

    [ForeignKey("ParentID"), Display(Name = "ParentName")]
    public ChartOfAccount? Parent { get; set; }

    public bool IsActive { get; set; } = true;

    // هل يسمح بترحيل القيود مباشرة إلى هذا الحساب؟
    public bool AllowPosting { get; set; } = true;

    public ICollection<ChartOfAccount> Children { get; set; }
    = new List<ChartOfAccount>();

    public ICollection<JournalDetail> JournalDetails { get; set; }
    = new List<JournalDetail>();
    public ICollection<CloseEntry> CloseEntries { get; set; }
      = new List<CloseEntry>();
    public ICollection<PostingRule> DebitPostingRules { get; set; }
     = new List<PostingRule>();
    public ICollection<PostingRule> CreditPostingRules { get; set; }
     = new List<PostingRule>();
}

