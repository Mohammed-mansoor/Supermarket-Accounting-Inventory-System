//2- ViewModel سند الصرف
public class PaymentVoucherViewModel
{
    // رقم فاتورة الشراء
    public int PurchaseID { get; set; }

    // المبلغ المدفوع
    public decimal Amount { get; set; }

    // طريقة الدفع
    public string Method { get; set; } = "Cash";

    // ملاحظات
    public string? Notes { get; set; }

    public string? PurchaseCode { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public decimal InvoiceTotal { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount { get; set; }
}

