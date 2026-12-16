using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

//الحادي عشر: تسوية الجرد
////InventoryAdjustment.cs
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

public class InventoryAdjustment
{
    [Key]
    public int InventoryAdjustmentID { get; set; }

    [Required]
    [Display(Name = "المنتج")]
    public int ProductID { get; set; }

    [ForeignKey(nameof(ProductID))]
    public Product Product { get; set; } = null!;

    [Required]
    [Display(Name = "الكمية الدفترية")]
    public decimal BookQuantity { get; set; }

    [Required]
    [Display(Name = "الكمية الفعلية")]
    public decimal ActualQuantity { get; set; }

    [Required]
    [Display(Name = "الفرق")]
    public decimal Difference { get; set; }

    [Required]
    [StringLength(50)]
    [Display(Name = "نوع التسوية")]
    public string AdjustmentType { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [Display(Name = "سبب التسوية")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(100)]
    public string? RefNo { get; set; }

    [Required]
    public DateTime Date { get; set; } = DateTime.Now;

    [Required]
    public string UserID { get; set; } = string.Empty;

    [ForeignKey(nameof(UserID))]
    public ApplicationUser User { get; set; } = null!;
}