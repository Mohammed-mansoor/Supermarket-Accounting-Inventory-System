
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class JournalEntry//القيد المحاسبي 
    {

    [Key]
    public int EntryID { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; } = DateTime.Now;

    [Required, Display(Name = "Description")]
    public string Description { get; set; } = null;

    [Required, Display(Name = "RefNo")]
    public string RefNo { get; set; }

    [Display(Name = "CreatedBy")]
    public string CreatedBy { get; set; }

    [ForeignKey("CreatedBy"), Display(Name = "CreatedBy")]
    public ApplicationUser? User { get; set; }

    public ICollection<JournalDetail> JournalDetails { get; set; }
        = new List<JournalDetail>();
}