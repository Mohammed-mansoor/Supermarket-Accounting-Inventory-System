
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class JournalDetail//تفاصيل القيد المحاسبي داخل اليوميه داخل journalentry
{
    //بمعني القيد كامل =journalEntry
    //كل سطر في القيد =JournalDetail

    [Key]
    public int DetailID { get; set; }

    [Required, Display(Name = "EntryName")]
    public int EntryID { get; set; }

    [ForeignKey("EntryID"), Display(Name = "EntryName")]
    public JournalEntry? JournalEntry { get; set; }

    [Required, Display(Name = "AccountName")]
    public int AccountID { get; set; }

    [ForeignKey("AccountID"), Display(Name = "AccountName")]
    public ChartOfAccount? Account { get; set; }

    [Required, Display(Name = "Debit")]
    public decimal Debit { get; set; }

    [Required, Display(Name = "Credit")]
    public decimal Credit { get; set; }
}
