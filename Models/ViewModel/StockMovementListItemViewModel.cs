namespace Suppermaket.Models.ViewModel
{
    public class StockMovementListItemViewModel
    {
        public int MovementID { get; set; }

        public int ProductID { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string Barcode { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public string Type { get; set; } = string.Empty;

        public string TypeName { get; set; } = string.Empty;

        public string DirectionName { get; set; } = string.Empty;

        public bool IsIncoming { get; set; }

        public string RefTable { get; set; } = string.Empty;

        public int? RefID { get; set; }

        public DateTime Date { get; set; }

        public string UserName { get; set; } = string.Empty;
    }

    public class StockMovementIndexViewModel
    {
        public string? Search { get; set; }

        public int? ProductID { get; set; }

        public string? Type { get; set; }

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public List<StockMovementListItemViewModel> Movements { get; set; } = new();

        public int TotalMovements { get; set; }

        public decimal IncomingQuantity { get; set; }

        public decimal OutgoingQuantity { get; set; }
    }
}
