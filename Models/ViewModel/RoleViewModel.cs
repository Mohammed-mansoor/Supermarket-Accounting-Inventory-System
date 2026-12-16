using System.ComponentModel.DataAnnotations;

namespace Suppermaket.Models.ViewModel
{
    public class RoleViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "اسم الدور مطلوب")]
        [StringLength(50, MinimumLength = 2,
            ErrorMessage = "اسم الدور يجب أن يكون بين 2 و50 حرفاً")]
        [Display(Name = "اسم الدور")]
        public string RoleName { get; set; } = string.Empty;
    }

    public class RoleListItemViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string ArabicName { get; set; } = string.Empty;

        public int UsersCount { get; set; }

        public bool IsSystemRole { get; set; }
    }

    public class RolesIndexViewModel
    {
        public string? Search { get; set; }

        public List<RoleListItemViewModel> Roles { get; set; } = new();
    }
}
