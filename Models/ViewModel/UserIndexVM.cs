//رابعا
//: ViewModel لإدارة المستخدمين
//UserIndexVM.cs

public class UserIndexVM
{
    public List<UserRowVM> Users { get; set; } = new();

    public List<string> Roles { get; set; } = new();

    public string? Search { get; set; }

    public string? Role { get; set; }

    public string? Status { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }
}

public class UserRowVM
{
    public string Id { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Role { get; set; } = string.Empty;

    public string RoleArabic =>
        RoleNames.GetArabicName(Role);

    public DateTime CreatedAt { get; set; }

    public bool IsLocked { get; set; }
}