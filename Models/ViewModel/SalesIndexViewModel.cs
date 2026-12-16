using System;
using System.Collections.Generic;

namespace Suppermaket.Models.ViewModel
{
    /// <summary>
    /// ViewModel خاص بقائمة فواتير المبيعات.
    /// يستخدم للبحث والتصفية وعرض الإحصائيات.
    /// </summary>
    public class SalesIndexViewModel
    {
        public string? Search { get; set; }

        public string? PaymentType { get; set; }

        public string? Status { get; set; }

        public List<Sale> Sales { get; set; } = new();

        public int TotalInvoices { get; set; }

        public decimal TotalAmount { get; set; }
    }

    /// <summary>
    /// ViewModel خاص بتفاصيل العميل.
    /// </summary>
    /// <summary>
    /// البيانات التي تظهر في صفحة تفاصيل العميل.
    /// </summary>
    public class CustomerDetailsViewModel
    {
        /// <summary>
        /// بيانات العميل الأساسية.
        /// </summary>
        public Customer Customer { get; set; } = null!;

        /// <summary>
        /// عدد فواتير المبيعات المرتبطة بالعميل.
        /// </summary>
        public int SalesCount { get; set; }

        /// <summary>
        /// إجمالي قيمة مبيعات العميل.
        /// </summary>
        public decimal SalesTotal { get; set; }

        /// <summary>
        /// إجمالي المبالغ التي تم تحصيلها من العميل.
        /// </summary>
        public decimal PaidAmount { get; set; }

        /// <summary>
        /// المبلغ المتبقي على العميل.
        /// </summary>
        public decimal RemainingAmount { get; set; }

        /// <summary>
        /// قائمة فواتير العميل.
        /// تستخدم في حال أردنا عرض الفواتير داخل صفحة التفاصيل.
        /// </summary>
        public List<Sale> Sales { get; set; } = new();
    }
}

