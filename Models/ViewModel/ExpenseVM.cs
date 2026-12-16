using System.ComponentModel.DataAnnotations;

public class ExpenseVM
{
    [Required(ErrorMessage = "الرجاء اختيار نوع المصروف.")]
    public string? ExpenseType { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "يجب أن يكون المبلغ أكبر من صفر.")]
    public decimal Amount { get; set; }

    // الملاحظات اختيارية
    public string? Description { get; set; }
}