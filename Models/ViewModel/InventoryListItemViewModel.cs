namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // عنصر في قائمة المخزون
    // =========================================================

    public class InventoryListItemViewModel
    {
        public int InventoryID { get; set; }

        public int ProductID { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string Barcode { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public decimal Cost { get; set; }

        public decimal StockValue =>
            Quantity * Cost;

        public DateTime LastUpdated { get; set; }
    }

    // =========================================================
    // قائمة المخزون
    // =========================================================

    public class InventoryIndexViewModel
    {
        public string? Search { get; set; }

        public string? Status { get; set; }

        public List<InventoryListItemViewModel> Inventories { get; set; } = new();

        public int TotalItems { get; set; }

        public int OutOfStockItems { get; set; }

        public decimal TotalStockValue { get; set; }
    }

    // =========================================================
    // تفاصيل المخزون
    // =========================================================

    public class InventoryDetailsViewModel
    {
        public Inventory Inventory { get; set; } = null!;

        public decimal StockValue { get; set; }

        public List<StockMovement> RecentMovements { get; set; } = new();
    }
}
