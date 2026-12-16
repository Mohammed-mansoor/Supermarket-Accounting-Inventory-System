
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class PostingRule//قواعد الترحيل 
{//قواعد تحدد كيف يتم تسجيل كل عمليه ماليه في الحسابات
 //الهدف تسهيل عمليه القيد المحاسبي بدون قواعد الترحيل تحتاج كل عمليه يدويا تحديد الحسابات المدينه والدئنه
    [Key]
    public int RuleID { get; set; }

    [Required, Display(Name = "Operation")]
    public string Operation { get; set; }

    [Display(Name = "DebitAccount")]
    public int DebitAccountID { get; set; }

    [ForeignKey("DebitAccountID"), Display(Name = "DebitAccount")]
    public ChartOfAccount? DebitAccount { get; set; }

    [Display(Name = "CreditAccount")]
    public int CreditAccountID { get; set; }

    [ForeignKey("CreditAccountID"), Display(Name = "CreditAccount")]
    public ChartOfAccount? CreditAccount { get; set; }

    [Display(Name = "Description")]
    public string Description { get; set; }
}