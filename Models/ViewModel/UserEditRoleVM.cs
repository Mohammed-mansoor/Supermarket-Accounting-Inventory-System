
using System.ComponentModel.DataAnnotations;

public class UserEditRoleVM
{
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "الصلاحية مطلوبة")]
    public string Role { get; set; } = string.Empty;
}