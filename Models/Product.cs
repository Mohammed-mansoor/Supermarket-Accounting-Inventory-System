
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Product
{
    [Key]
    [Display(Name = "ProductID")]
    public int ProductID { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    [Required, Display(Name = "Barcode")]
    public string? Barcode { get; set; }

    [Required, Display(Name = "SKU")]
    public string? SKU { get; set; }

    [Display(Name = "CategoryName")]
    //   public int? CategoryID { get; set; }
    public int CategoryID { get; set; }

    [ForeignKey("CategoryID"), Display(Name = "CategoryName")]
    public Category Category { get; set; }

    [Display(Name = "UnitName")]
    //   public int? UnitID  { get; set; } هكذا كانت لكن غيرناها بسبب الكونترولر 
    public int UnitID { get; set; }

    [ForeignKey("UnitID"), Display(Name = "UnitName")]
    public Unit Unit { get; set; }

    [Required, Display(Name = "Price")]
    public decimal Price { get; set; }

    [Required, Display(Name = "Cost")]
    public decimal Cost { get; set; }

    [Required, Display(Name = "Taxable")]
    public bool Taxable { get; set; }

    [Required, Display(Name = "IsActive")]
    public bool IsActive { get; set; }

    [Required, Display(Name = "CreatedAt")]
    public DateTime CreatedAt { get; set; }

    [Display(Name = "UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Inventory> Inventories { get; set; }
    public ICollection<UnitConversion> UnitConversionsFrom { get; set; }
    public ICollection<UnitConversion> UnitConversionsTo { get; set; }
    public ICollection<PurchaseDetail> PurchaseDetails { get; set; }
    public ICollection<SaleDetail> SaleDetails { get; set; }
    public ICollection<StockMovement> StockMovements { get; set; }
}
