using System.ComponentModel.DataAnnotations;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // نموذج إضافة / تعديل المنتج
    // =========================================================

    public class ProductFormViewModel
    {
        public int ProductID { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [StringLength(200, ErrorMessage = "اسم المنتج طويل جداً")]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "الباركود")]
        public string? Barcode { get; set; }

        [StringLength(100)]
        [Display(Name = "SKU")]
        public string? SKU { get; set; }

        [Required(ErrorMessage = "يجب اختيار التصنيف")]
        [Range(1, int.MaxValue, ErrorMessage = "التصنيف غير صحيح")]
        [Display(Name = "التصنيف")]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "يجب اختيار الوحدة")]
        [Range(1, int.MaxValue, ErrorMessage = "الوحدة غير صحيحة")]
        [Display(Name = "الوحدة")]
        public int UnitID { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "سعر البيع غير صحيح")]
        [Display(Name = "سعر البيع")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "التكلفة غير صحيحة")]
        [Display(Name = "التكلفة")]
        public decimal Cost { get; set; }

        [Display(Name = "خاضع للضريبة")]
        public bool Taxable { get; set; }

        [Display(Name = "منتج نشط")]
        public bool IsActive { get; set; } = true;
    }

    // =========================================================
    // عنصر واحد في قائمة المنتجات
    // =========================================================

    public class ProductListItemViewModel
    {
        public int ProductID { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Barcode { get; set; } = string.Empty;

        public string SKU { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string UnitName { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public decimal Cost { get; set; }

        public decimal Quantity { get; set; }

        public bool Taxable { get; set; }

        public bool IsActive { get; set; }

        public decimal StockValue =>
            Quantity * Cost;
    }

    // =========================================================
    // قائمة المنتجات
    // =========================================================

    public class ProductIndexViewModel
    {
        public string? Search { get; set; }

        public int? CategoryID { get; set; }

        public int? UnitID { get; set; }

        public string? Status { get; set; }

        public List<ProductListItemViewModel> Products { get; set; } = new();

        public int TotalProducts { get; set; }

        public int ActiveProducts { get; set; }

        public int InactiveProducts { get; set; }

        public int OutOfStockProducts { get; set; }

        public decimal TotalStockValue { get; set; }
    }

    // =========================================================
    // تفاصيل المنتج
    // =========================================================

    public class ProductDetailsViewModel
    {
        public Product Product { get; set; } = null!;

        public string CategoryName { get; set; } = "غير محدد";

        public string UnitName { get; set; } = "غير محدد";

        public int? InventoryID { get; set; }

        public decimal Quantity { get; set; }

        public decimal StockValue { get; set; }

        public decimal SoldQuantity { get; set; }

        public decimal PurchasedQuantity { get; set; }

        public int MovementCount { get; set; }

        public List<StockMovement> RecentMovements { get; set; } = new();
    }
}

