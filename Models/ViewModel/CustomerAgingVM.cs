public class CustomerAgingVM
{
    public int CustomerID { get; set; }

    public string CustomerName { get; set; }

    public decimal Current { get; set; }

    public decimal Days30 { get; set; }

    public decimal Days60 { get; set; }

    public decimal Days90 { get; set; }

    public decimal Over90 { get; set; }

    // جديد
    public decimal RecentPayments { get; set; }

    public DateTime? LastPaymentDate { get; set; }

    public decimal Total =>
        Current +
        Days30 +
        Days60 +
        Days90 +
        Over90;
}