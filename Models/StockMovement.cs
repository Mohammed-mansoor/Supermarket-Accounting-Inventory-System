
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class StockMovement
    {
    [Key]
    public int MovementID { get; set; }

    [Required, Display(Name = "ProductName")]
    public int ProductID { get; set; }

    [ForeignKey("ProductID"), Display(Name = "ProductName")]
    public Product Product { get; set; }

    [Required, Display(Name = "Quantity")]
    public decimal Quantity { get; set; }

    [Required, Display(Name = "Type")]
    public string? Type { get; set; }

    [Required, Display(Name = "RefTable")]
    public string? RefTable { get; set; }

    [Display(Name = "RefID")]
    public int? RefID { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Display(Name = "UserName")]
    public string UserID { get; set; }

    [ForeignKey("UserID"), Display(Name = "UserName")]
    public ApplicationUser User { get; set; }
}