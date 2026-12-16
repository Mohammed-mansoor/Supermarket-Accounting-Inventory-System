
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Purchase
    {
    [Key]
    public int PurchaseID { get; set; }
    [Required, Display(Name = "Purchasecode")]
    public string Purchasecode { get; set; } = String.Empty;


    [Required, Display(Name = "SupplierName")]
    public int SupplierID { get; set; }

    [ForeignKey("SupplierID"), Display(Name = "SupplierName")]
    public Supplier? Supplier { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Required, Display(Name = "TotalAmount")]
    public decimal TotalAmount { get; set; }

    [Required, Display(Name = "Status")]
    public string Status { get; set; } = String.Empty;

    [Required]
    public bool is_return { get; set; } = false;


    public ICollection<PurchaseDetail> PurchaseDetails { get; set; } = new List<PurchaseDetail>();
}