
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class PaymentAllocation
{
    [Key]
    public int AllocationID { get; set; }

    [Required, Display(Name = "PaymentName")]
    public int PaymentID { get; set; }

    [ForeignKey("PaymentID"), Display(Name = "PaymentName")]
    public Payment Payment { get; set; }

    [Required, Display(Name = "InvoiceType")]
    public string InvoiceType { get; set; }

    [Required, Display(Name = "InvoiceID")]
    public int InvoiceID { get; set; }

    [Required, Display(Name = "AllocatedAmount")]
    public decimal AllocatedAmount { get; set; }
}