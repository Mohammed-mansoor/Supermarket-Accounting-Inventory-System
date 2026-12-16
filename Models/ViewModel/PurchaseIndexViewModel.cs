using System;
using System.Collections.Generic;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // ViewModel لقائمة المشتريات
    // =========================================================

    public class PurchaseIndexViewModel
    {
        public string? Search { get; set; }

        public string? PaymentType { get; set; }

        public string? Status { get; set; }

        public List<Purchase> Purchases { get; set; } = new();

        public int TotalInvoices { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal CashPurchasesAmount { get; set; }

        public decimal CreditPurchasesAmount { get; set; }

        public decimal OutstandingAmount { get; set; }
    }

    // =========================================================
    // ViewModel لتفاصيل فاتورة الشراء
    // =========================================================

    public class PurchaseDetailsViewModel
    {
        public Purchase Purchase { get; set; } = null!;

        public decimal PaidAmount { get; set; }

        public decimal RemainingAmount { get; set; }

        public int PaymentCount { get; set; }
    }

    // =========================================================
    // ViewModel لتفاصيل المورد
    // =========================================================

    public class SupplierDetailsViewModel
    {
        public Supplier Supplier { get; set; } = null!;

        public int PurchaseCount { get; set; }

        public decimal PurchasesTotal { get; set; }

        public decimal PaidAmount { get; set; }

        public decimal RemainingAmount { get; set; }

        public List<Purchase> Purchases { get; set; } = new();
    }
}