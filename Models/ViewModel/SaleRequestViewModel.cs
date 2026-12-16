
public class SaleRequestViewModel
{
    /// <summary>
    /// العميل اختياري في البيع النقدي،
    /// وإجباري في البيع الآجل.
    /// </summary>
    public int? CustomerID { get; set; }

    public string Salecode { get; set; } = string.Empty;

    public int? UserID { get; set; }

    public List<SaleDetailRequest> Details { get; set; } = new();

    public PaymentRequests? Payment { get; set; }
}

public class SaleDetailRequest
{
    public int ProductID { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    /// <summary>
    /// الخصم هنا مبلغ وليس نسبة.
    /// </summary>
    public decimal Discount { get; set; } = 0m;

    /// <summary>
    /// الضريبة كنسبة مئوية.
    /// </summary>
    public decimal TaxRate { get; set; } = 0m;

    /// <summary>
    /// هذه القيمة لا يعتمد عليها السيرفر،
    /// ويتم إعادة حسابها داخل الكنترولر.
    /// </summary>
    public decimal LineTotal { get; set; }
}

public class PaymentRequests
{
    /// <summary>
    /// Cash أو Credit
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Cash / Bank / Credit
    /// </summary>
    public string Method { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PayerPayee { get; set; } = string.Empty;
}
