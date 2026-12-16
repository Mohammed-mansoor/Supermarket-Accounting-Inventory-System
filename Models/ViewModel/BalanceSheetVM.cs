public class BalanceSheetVM
{
    public decimal CurrentAssets { get; set; }
    public decimal FixedAssets { get; set; }
    public decimal TotalAssets { get; set; }

    public decimal CurrentLiabilities { get; set; }
    public decimal LongTermLiabilities { get; set; }
    public decimal TotalLiabilities { get; set; }

    public decimal Equity { get; set; }

    public decimal TotalLiabilitiesAndEquity { get; set; }

    public bool IsBalanced { get; set; }
}