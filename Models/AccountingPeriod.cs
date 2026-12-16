
using System.Collections;
using System.ComponentModel.DataAnnotations;

public class AccountingPeriod//الفتره المحاسبيه
    {
    [Key]
    public int PeriodID { get; set; }

    [Required, Display(Name = "StartDate")]
    public DateTime StartDate { get; set; }

    [Required, Display(Name = "EndDate")]
    public DateTime EndDate { get; set; }

    [Required, Display(Name = "Status")]
    public string Status { get; set; } // Open/Closed

   // public ICollection<CloseEntry> CloseEntries { get; set; }
}