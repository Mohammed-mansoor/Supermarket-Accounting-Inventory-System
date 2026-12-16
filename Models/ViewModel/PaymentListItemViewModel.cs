using System;
using System.Collections.Generic;

namespace Suppermaket.Models.ViewModel
{
    // ============================================================
    // صف واحد في قوائم السندات
    // ============================================================
    public class PaymentListItemViewModel
    {
        public int PaymentID { get; set; }

        public string RefNo { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public string Type { get; set; } = string.Empty;

        public string TypeName { get; set; } = string.Empty;

        public string Method { get; set; } = string.Empty;

        public string PayerPayee { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string InvoiceType { get; set; } = string.Empty;

        public int? InvoiceID { get; set; }

        public string InvoiceRefNo { get; set; } = string.Empty;

        public decimal InvoiceTotal { get; set; }

        public decimal AllocatedAmount { get; set; }

        public decimal RemainingAmount { get; set; }

        public string Status { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;
    }

    // ============================================================
    // ViewModel الرئيسي لصفحة المدفوعات
    // ============================================================
    public class PaymentIndexViewModel
    {
        public string? Search { get; set; }

        public List<PaymentListItemViewModel> AllVouchers { get; set; } = new();

        public List<PaymentListItemViewModel> SettledVouchers { get; set; } = new();

        public List<PaymentListItemViewModel> UnsettledVouchers { get; set; } = new();

        public List<PaymentListItemViewModel> Receipts { get; set; } = new();

        public List<PaymentListItemViewModel> Payments { get; set; } = new();

        public decimal TotalReceipts { get; set; }

        public decimal TotalPayments { get; set; }

        public int OpenInvoicesCount { get; set; }

        public decimal OpenInvoicesAmount { get; set; }
    }
}

