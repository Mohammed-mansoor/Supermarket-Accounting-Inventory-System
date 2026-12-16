
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Inventory//المخزون
    {//المخزون مرتبط بمنتج واحد
    [Key]
    public int InventoryID { get; set; }

    [Required, Display(Name = "ProductName")]
    public int ProductID { get; set; }

    [ForeignKey("ProductID"), Display(Name = "ProductName")]
    public Product Product { get; set; }

    [Required, Display(Name = "Quantity")]
    public decimal Quantity { get; set; }

    [Required, Display(Name = "LastUpdated")]
    public DateTime LastUpdated { get; set; }

    // public ICollection StockMovements { get; set; }//حركه المخزون اضافه او سحب

}

