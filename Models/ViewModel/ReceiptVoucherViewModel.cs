//1- ViewModel سند القبض
public class ReceiptVoucherViewModel
{
    // رقم فاتورة البيع
    public int SaleID { get; set; }
    public string? SaleCode { get; set; }
    public string? CustomerName { get; set; } = string.Empty;
    public decimal InvoiceTotal { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount { get; set; }
    // المبلغ المقبوض
    public decimal Amount { get; set; }

    // طريقة الدفع
    public string Method { get; set; } = "Cash";

    // ملاحظات
    public string? Notes { get; set; }
}


