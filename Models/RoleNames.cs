public static class RoleNames
{
    public const string Admin = "Admin";
    public const string SystemManager = "SystemManager";
    public const string Accountant = "Accountant";
    public const string WarehouseManager = "WarehouseManager";
    public const string Cashier = "Cashier";

    public static readonly string[] All =
    {
        Admin,
        SystemManager,
        Accountant,
        WarehouseManager,
        Cashier
    };

    public static string GetArabicName(string role)
    {
        return role switch
        {
            Admin => "مدير النظام الكامل",
            SystemManager => "مدير النظام",
            Accountant => "محاسب",
            WarehouseManager => "مدير مخازن",
            Cashier => "كاشير",

            _ => role
        };
    }
}