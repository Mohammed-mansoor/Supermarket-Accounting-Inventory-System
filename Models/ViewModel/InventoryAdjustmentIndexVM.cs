
//الثالث عشر: ViewModel تقرير الجرد
//InventoryAdjustmentIndexVM.cs
public class InventoryAdjustmentIndexVM
{
    public List<InventoryAdjustmentRowVM> Rows { get; set; }
        = new();

    public string? Search { get; set; }

    public string? AdjustmentType { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }
}

public class InventoryAdjustmentRowVM
{
    public int ID { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Barcode { get; set; }

    public decimal BookQuantity { get; set; }

    public decimal ActualQuantity { get; set; }

    public decimal Difference { get; set; }

    public string AdjustmentType { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string? RefNo { get; set; }

    public DateTime Date { get; set; }

    public string UserName { get; set; } = string.Empty;
}
