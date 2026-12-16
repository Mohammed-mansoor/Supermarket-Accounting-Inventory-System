using System;
using System.Collections.Generic;

namespace Suppermaket.Models.ViewModels
{
    // عنصر فاتورة في قوائم التسديد
    public class SettlementInvoiceItemViewModel
    {
        public string InvoiceType { get; set; } = string.Empty;

        public string InvoiceTypeName { get; set; } = string.Empty;

        public int InvoiceID { get; set; }

        public string InvoiceCode { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public string PartyName { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public decimal PaidAmount { get; set; }

        public decimal RemainingAmount { get; set; }

        public bool IsPaid { get; set; }
    }

    // السندات / الفواتير غير المسددة
    public class PendingVouchersViewModel
    {
        public string? Search { get; set; }

        public List<SettlementInvoiceItemViewModel> Sales { get; set; } = new();

        public List<SettlementInvoiceItemViewModel> Purchases { get; set; } = new();
    }

    // السندات / الفواتير المسددة
    public class PaidVouchersViewModel
    {
        public string? Search { get; set; }

        public List<SettlementInvoiceItemViewModel> Sales { get; set; } = new();

        public List<SettlementInvoiceItemViewModel> Purchases { get; set; } = new();
    }
}

