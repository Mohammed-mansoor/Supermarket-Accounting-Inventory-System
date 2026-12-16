using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class PurchaseDetail
    {
    [Key]
    public int ID { get; set; }

    [Required, Display(Name = "PurchaseName")]
    public int PurchaseID { get; set; }

    [ForeignKey("PurchaseID"), Display(Name = "PurchaseName")]
    public Purchase? Purchase { get; set; }

    [Required, Display(Name = "ProductName")]
    public int ProductID { get; set; }

    [ForeignKey("ProductID"), Display(Name = "ProductName")]
    public Product? Product { get; set; }

    [Required, Display(Name = "Quantity")]
    public decimal Quantity { get; set; }

    [Required, Display(Name = "UnitPrice")]
    public decimal UnitPrice { get; set; }

    [Required, Display(Name = "TaxRate")]
    public decimal TaxRate { get; set; }

    [Required, Display(Name = "LineTotal")]
    public decimal LineTotal { get; set; }
}
