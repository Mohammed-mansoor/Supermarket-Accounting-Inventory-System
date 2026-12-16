using Suppermaket.Models.Accounting;


namespace Suppermaket.Models.Accounting
{
    public static class AccountTypeCatalog
    {
        public static readonly List<AccountTypeItem> All =
        new()
        {
            new AccountTypeItem("Asset", "الأصول"),
            new AccountTypeItem("Liability", "الخصوم"),
            new AccountTypeItem("Equity", "حقوق الملكية"),
            new AccountTypeItem("Revenue", "الإيرادات"),
            new AccountTypeItem("Expense", "المصروفات")
        };

        public static AccountTypeItem? Find(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            return All.FirstOrDefault(
                x => string.Equals(
                    x.Code,
                    code,
                    StringComparison.OrdinalIgnoreCase));
        }

        public static string GetArabicName(string? code)
        {
            return Find(code)?.Name
                   ?? code
                   ?? "غير محدد";
        }
    }

    public sealed class AccountTypeItem
    {
        public string Code { get; }
        public string Name { get; }

        public AccountTypeItem(string code, string name)
        {
            Code = code;
            Name = name;
        }
    }
}
