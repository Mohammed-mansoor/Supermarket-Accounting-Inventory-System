using System.ComponentModel.DataAnnotations;

//الثاني عشر: ViewModel للجرد
//InventoryAdjustmentCreateVM.cs

//using System.ComponentModel.DataAnnotations;

public class InventoryAdjustmentCreateVM
{
    [Required(ErrorMessage = "اختيار المنتج مطلوب")]
    [Range(
        1,
        int.MaxValue,
        ErrorMessage = "اختر منتجاً صحيحاً")]
    public int ProductID { get; set; }

    [Required(ErrorMessage = "الكمية الفعلية مطلوبة")]
    [Range(
        0,
        double.MaxValue,
        ErrorMessage = "الكمية لا يمكن أن تكون سالبة")]
    public decimal ActualQuantity { get; set; }

    [Required(ErrorMessage = "سبب التسوية مطلوب")]
    [StringLength(
        500,
        ErrorMessage = "السبب طويل جداً")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<InventoryAdjustmentProductVM> Products { get; set; }
        = new();
}

public class InventoryAdjustmentProductVM
{
    public int ProductID { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Barcode { get; set; }

    public decimal CurrentQuantity { get; set; }
}