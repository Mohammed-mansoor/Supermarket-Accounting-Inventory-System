using System.ComponentModel.DataAnnotations;
//ثالثا إداره المستخدمين فيو موديل
public class UserCreateVM
{
    [Required(ErrorMessage = "اسم المستخدم مطلوب")]
    [StringLength(100)]
    [Display(Name = "اسم المستخدم")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "اسم الموظف مطلوب")]
    [StringLength(150)]
    [Display(Name = "الاسم الكامل")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
    [Display(Name = "البريد الإلكتروني")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "الدور مطلوب")]
    [Display(Name = "الصلاحية")]
    public string Role { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    [StringLength(
        100,
        MinimumLength = 6,
        ErrorMessage = "كلمة المرور يجب ألا تقل عن 6 أحرف")]
    [Display(Name = "كلمة المرور")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(
        nameof(Password),
        ErrorMessage = "كلمتا المرور غير متطابقتين")]
    [Display(Name = "تأكيد كلمة المرور")]
    public string ConfirmPassword { get; set; } = string.Empty;
}