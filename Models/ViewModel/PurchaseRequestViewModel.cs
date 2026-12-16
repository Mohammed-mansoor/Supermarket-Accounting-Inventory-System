
public class PurchaseRequestViewModel
{
    public int SupplierID { get; set; }

    public string Purchasecode { get; set; } = string.Empty;

    public int? UserID { get; set; }

    public List<PurchaseDetailRequest> Details { get; set; } = new();

    public PaymentRequest? Payment { get; set; }
}

public class PurchaseDetailRequest
{
    public int ProductID { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    // السيرفر يعيد حسابها ولا يثق بالقيمة القادمة من المتصفح
    public decimal LineTotal { get; set; }
}

public class PaymentRequest
{
    // Cash / Credit
    public string Type { get; set; } = string.Empty;

    // Cash / Bank / Credit
    public string Method { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PayerPayee { get; set; } = string.Empty;
}
