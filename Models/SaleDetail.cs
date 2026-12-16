
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class SaleDetail
    {
    [Key]
    public int ID { get; set; }

    [Required, Display(Name = "SaleName")]
    public int SaleID { get; set; }

    [ForeignKey("SaleID"), Display(Name = "SaleName")]
    public Sale? SaleIMP { get; set; }

    [Required, Display(Name = "ProductName")]
    public int ProductID { get; set; }

    [ForeignKey("ProductID"), Display(Name = "ProductName")]
    public Product? Product { get; set; }

    [Required, Display(Name = "Quantity")]
    public decimal Quantity { get; set; }

    [Required, Display(Name = "UnitPrice")]
    public decimal UnitPrice { get; set; }

    [Required, Display(Name = "Discount")]
    public decimal Discount { get; set; }

    [Required, Display(Name = "TaxRate")]
    public decimal TaxRate { get; set; }

    [Required, Display(Name = "LineTotal")]
    public decimal LineTotal { get; set; }
}