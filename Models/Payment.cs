
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Payment
    {
    [Key]
    public int PaymentID { get; set; }

    [Required, Display(Name = "Type")]
    public string Type { get; set; }

    [Required, Display(Name = "Method")]
    public string Method { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Required, Display(Name = "Amount")]
    public decimal Amount { get; set; }

    [Required, Display(Name = "PayerPayee")]
    public string PayerPayee { get; set; }

    [Display(Name = "Username")]
    public string UserID { get; set; }

    [ForeignKey("UserID"), Display(Name = "Username")]
    public ApplicationUser User { get; set; }

    public ICollection<PaymentAllocation> PaymentAllocations { get; set; }
}


