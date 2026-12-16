
using System.ComponentModel.DataAnnotations;

public class Return
    {
    [Key]
    public int ReturnID { get; set; }

    [Required, Display(Name = "Type")]
    public string Type { get; set; }

    [Display(Name = "RefID")]
    public int? RefID { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Required, Display(Name = "Reason")]
    public string Reason { get; set; }

    [Required, Display(Name = "Amount")]
    public decimal Amount { get; set; }
}

