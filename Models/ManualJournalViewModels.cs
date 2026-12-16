



using System.ComponentModel.DataAnnotations;

namespace Suppermaket.Models.ViewModel
{
    // =========================================================
    // القيد اليدوي
    // =========================================================
    public class ManualJournalEntryViewModel
    {
        [Required(
            ErrorMessage = "البيان مطلوب.")]
        [StringLength(
            500,
            ErrorMessage = "البيان طويل جداً.")]
        public string Description { get; set; }
            = string.Empty;

        [Required]
        public DateTime Date { get; set; }
            = DateTime.Now;

        public List<ManualJournalLineViewModel> Lines { get; set; }
            = new();
    }

    // =========================================================
    // سطر القيد
    // =========================================================
    public class ManualJournalLineViewModel
    {
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "اختر الحساب.")]
        public int AccountID { get; set; }

        [Range(
            0,
            double.MaxValue,
            ErrorMessage = "المبلغ غير صالح.")]
        public decimal Debit { get; set; }

        [Range(
            0,
            double.MaxValue,
            ErrorMessage = "المبلغ غير صالح.")]
        public decimal Credit { get; set; }
    }
}
