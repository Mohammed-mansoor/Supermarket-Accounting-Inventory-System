
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class CloseEntry
    {
    [Key]
    public int CloseID { get; set; }

    [Required, Display(Name = "PeriodName")]
    public int PeriodID { get; set; }

    [ForeignKey("PeriodID"), Display(Name = "PeriodName")]
    public AccountingPeriod Period { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Required, Display(Name = "NetProfit")]
    public decimal NetProfit { get; set; }

    [Display(Name = "TransferToAccountName")]
    public int? TransferToAccountID { get; set; }

    [ForeignKey("TransferToAccountID"), Display(Name = "TransferToAccountName")]
    public ChartOfAccount TransferToAccount { get; set; }
}