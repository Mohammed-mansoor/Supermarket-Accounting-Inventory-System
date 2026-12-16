using System.ComponentModel.DataAnnotations;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // نموذج إدخال الأرصدة الافتتاحية
    // =========================================================
    public class OpeningBalanceViewModel
    {
        [Required(ErrorMessage = "تاريخ الرصيد الافتتاحي مطلوب.")]
        public DateTime Date { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "البيان مطلوب.")]
        [StringLength(
            500,
            ErrorMessage = "البيان لا يجب أن يتجاوز 500 حرف.")]
        public string Description { get; set; } =
            "إثبات الأرصدة الافتتاحية";

        public List<OpeningBalanceLineViewModel> Lines { get; set; }
            = new();
    }

    // =========================================================
    // سطر الرصيد الافتتاحي
    // =========================================================
    public class OpeningBalanceLineViewModel
    {
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "يجب اختيار الحساب.")]
        public int AccountID { get; set; }

        [Required(ErrorMessage = "يجب اختيار طبيعة الرصيد.")]
        public string Nature { get; set; } = "Debit";

        [Range(
            0.01,
            double.MaxValue,
            ErrorMessage = "يجب أن يكون المبلغ أكبر من صفر.")]
        public decimal Amount { get; set; }
    }
}