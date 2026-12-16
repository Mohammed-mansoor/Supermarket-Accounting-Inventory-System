namespace Suppermaket.Models.Accounting
{
    /// <summary>
    /// الكتالوج المركزي لعمليات الترحيل المحاسبي.
    /// يمنع كتابة أسماء العمليات بشكل عشوائي.
    /// </summary>
    public static class PostingOperationCatalog
    {
        public static readonly List<PostingOperationItem> All =
            new()
            {
                new(
                    "CashSale",
                    "بيع نقدي",
                    "المبيعات",
                    "مدين: الصندوق ← دائن: إيرادات المبيعات"),

                new(
                    "CreditSale",
                    "بيع آجل",
                    "المبيعات",
                    "مدين: العملاء ← دائن: إيرادات المبيعات"),

                new(
                    "CashPurchase",
                    "شراء نقدي",
                    "المشتريات",
                    "مدين: المخزون ← دائن: الصندوق"),

                new(
                    "CreditPurchase",
                    "شراء آجل",
                    "المشتريات",
                    "مدين: المخزون ← دائن: الموردين"),

                new(
                    "SaleReturn",
                    "مرتجع مبيعات",
                    "المرتجعات",
                    "مدين: مردودات المبيعات ← دائن: العملاء"),

                new(
                    "PurchaseReturn",
                    "مرتجع مشتريات",
                    "المرتجعات",
                    "مدين: الموردين ← دائن: المخزون"),

                new(
                    "CashSaleReturn",
                    "مرتجع بيع نقدي",
                    "المرتجعات",
                    "مدين: مردودات المبيعات ← دائن: الصندوق"),

                new(
                    "CreditSaleReturn",
                    "مرتجع بيع آجل",
                    "المرتجعات",
                    "مدين: مردودات المبيعات ← دائن: العملاء"),

                new(
                    "CashPurchaseReturn",
                    "مرتجع شراء نقدي",
                    "المرتجعات",
                    "مدين: الصندوق ← دائن: المخزون"),

                new(
                    "CreditPurchaseReturn",
                    "مرتجع شراء آجل",
                    "المرتجعات",
                    "مدين: الموردين ← دائن: المخزون"),

                new(
                    "CashReceipt",
                    "سند قبض",
                    "الصندوق",
                    "مدين: الصندوق ← دائن: العملاء"),

                new(
                    "CashPayment",
                    "سند صرف",
                    "الصندوق",
                    "مدين: الموردين ← دائن: الصندوق"),

                new(
                    "Expense",
                    "مصروف",
                    "المصروفات",
                    "مدين: حساب المصروف ← دائن: الصندوق"),

                new(
                    "OtherIncome",
                    "إيراد آخر",
                    "الإيرادات",
                    "حسب الحساب المحدد في قاعدة الترحيل"),

                new(
                    "Deposit",
                    "إيداع بنكي",
                    "البنك",
                    "مدين: البنك ← دائن: الصندوق"),

                new(
                    "Withdrawal",
                    "سحب من البنك",
                    "البنك",
                    "مدين: الصندوق ← دائن: البنك")
            };

        public static PostingOperationItem? Find(string? operation)
        {
            if (string.IsNullOrWhiteSpace(operation))
                return null;

            return All.FirstOrDefault(
                x => string.Equals(
                    x.Code,
                    operation,
                    StringComparison.OrdinalIgnoreCase));
        }

        public static string GetArabicName(string? operation)
        {
            return Find(operation)?.Name
                   ?? operation
                   ?? "عملية غير محددة";
        }
    }

    public sealed class PostingOperationItem
    {
        public string Code { get; }

        public string Name { get; }

        public string Group { get; }

        public string HelpText { get; }

        public PostingOperationItem(
            string code,
            string name,
            string group,
            string helpText)
        {
            Code = code;
            Name = name;
            Group = group;
            HelpText = helpText;
        }
    }
}