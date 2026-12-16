
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Sale
{
    [Key]
    public int SaleID { get; set; }
    [Required, Display(Name = "Salecode")]
    public string Salecode { get; set; } = string.Empty;


    [Display(Name = "CustomerName")]
    public int? CustomerID { get; set; }

    [ForeignKey("CustomerID"), Display(Name = "CustomerName")]
    public Customer? Customer { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Required, Display(Name = "TotalAmount")]
    public decimal TotalAmount { get; set; }

    [Required, Display(Name = "PaymentType")]
    public string PaymentType { get; set; } = string.Empty;

    [Required, Display(Name = "Status")]
    public string Status { get; set; } = string.Empty;

    [Required]
    public bool is_return { get; set; } = false;

    public ICollection<SaleDetail> SaleDetails { get; set; }
    = new List<SaleDetail>();
}