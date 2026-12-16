using System;

namespace Suppermaket.Data.Seeder
{
    public class DBSeeder
    {

        public static void Seed(ApplicationDbContext context)
        {
            if (!context.chartOfAccounts.Any())
            {
                var accounts = new List<ChartOfAccount>
                {
                   
                    // 🟢 الأصول
                    new ChartOfAccount { AccountID = 1000, Code = "1000", Name = "الأصول المتداولة", Type = "Asset", ParentID = null },
                    new ChartOfAccount { AccountID = 1100, Code = "1100", Name = "النقدية والبنوك", Type = "Asset", ParentID = 1000 },
                    new ChartOfAccount { AccountID = 1110, Code = "1110", Name = "الصندوق", Type = "Asset", ParentID = 1100 },
                    new ChartOfAccount { AccountID = 1120, Code = "1120", Name = "البنك", Type = "Asset", ParentID = 1100 },
                    new ChartOfAccount { AccountID = 1200, Code = "1200", Name = "الذمم المدينة", Type = "Asset", ParentID = 1000 },
                    new ChartOfAccount { AccountID = 1300, Code = "1300", Name = "المخزون", Type = "Asset", ParentID = 1000 },
                    new ChartOfAccount { AccountID = 1400, Code = "1400", Name = "المصروفات المدفوعة مقدماً", Type = "Asset", ParentID = 1000 },

                    new ChartOfAccount { AccountID = 2000, Code = "2000", Name = "الأصول غير المتداولة", Type = "Asset", ParentID = null },
                    new ChartOfAccount { AccountID = 2100, Code = "2100", Name = "المباني", Type = "Asset", ParentID = 2000 },
                    new ChartOfAccount { AccountID = 2200, Code = "2200", Name = "الآلات والمعدات", Type = "Asset", ParentID = 2000 },
                    new ChartOfAccount { AccountID = 2300, Code = "2300", Name = "الأثاث", Type = "Asset", ParentID = 2000 },
                    new ChartOfAccount { AccountID = 2400, Code = "2400", Name = "السيارات", Type = "Asset", ParentID = 2000 },
                    new ChartOfAccount { AccountID = 2500, Code = "2500", Name = "مجمع الإهلاك", Type = "Asset", ParentID = 2000 },

                    // 🔴 الخصوم
                    new ChartOfAccount { AccountID = 3000, Code = "3000", Name = "الخصوم المتداولة", Type = "Liability", ParentID = null },
                    new ChartOfAccount { AccountID = 3100, Code = "3100", Name = "الذمم الدائنة", Type = "Liability", ParentID = 3000 },
                    new ChartOfAccount { AccountID = 3200, Code = "3200", Name = "أوراق الدفع", Type = "Liability", ParentID = 3000 },
                    new ChartOfAccount { AccountID = 3300, Code = "3300", Name = "مصاريف مستحقة", Type = "Liability", ParentID = 3000 },

                    new ChartOfAccount { AccountID = 4000, Code = "4000", Name = "الخصوم طويلة الأجل", Type = "Liability", ParentID = null },
                    new ChartOfAccount { AccountID = 4100, Code = "4100", Name = "قروض طويلة الأجل", Type = "Liability", ParentID = 4000 },

                    // 🟡 حقوق الملكية
                    new ChartOfAccount { AccountID = 5000, Code = "5000", Name = "حقوق الملكية", Type = "Equity", ParentID = null },
                    new ChartOfAccount { AccountID = 5100, Code = "5100", Name = "رأس المال", Type = "Equity", ParentID = 5000 },
                    new ChartOfAccount { AccountID = 5200, Code = "5200", Name = "الأرباح المحتجزة", Type = "Equity", ParentID = 5000 },
                    new ChartOfAccount { AccountID = 5300, Code = "5300", Name = "المسحوبات الشخصية", Type = "Equity", ParentID = 5000 },

                    // 🔵 الإيرادات
                    new ChartOfAccount { AccountID = 6000, Code = "6000", Name = "الإيرادات", Type = "Revenue", ParentID = null },
                    new ChartOfAccount { AccountID = 6100, Code = "6100", Name = "إيرادات المبيعات", Type = "Revenue", ParentID = 6000 },
                    new ChartOfAccount { AccountID = 6200, Code = "6200", Name = "خصم مسموح به", Type = "Revenue", ParentID = 6000 },
                    new ChartOfAccount { AccountID = 6300, Code = "6300", Name = "مردودات المبيعات", Type = "Revenue", ParentID = 6000 },

                    // 🟣 المصروفات
                    new ChartOfAccount { AccountID = 7000, Code = "7000", Name = "تكلفة البضاعة المباعة", Type = "Expense", ParentID = null },
                    new ChartOfAccount { AccountID = 7100, Code = "7100", Name = "مصاريف التشغيل", Type = "Expense", ParentID = null },
                    new ChartOfAccount { AccountID = 7110, Code = "7110", Name = "إيجار", Type = "Expense", ParentID = 7100 },
                    new ChartOfAccount { AccountID = 7120, Code = "7120", Name = "رواتب وأجور", Type = "Expense", ParentID = 7100 },
                    new ChartOfAccount { AccountID = 7130, Code = "7130", Name = "كهرباء ومياه", Type = "Expense", ParentID = 7100 },
                    new ChartOfAccount { AccountID = 7140, Code = "7140", Name = "إعلانات وتسويق", Type = "Expense", ParentID = 7100 },
                    new ChartOfAccount { AccountID = 7150, Code = "7150", Name = "مصاريف صيانة", Type = "Expense", ParentID = 7100 },
                    new ChartOfAccount { AccountID = 7200, Code = "7200", Name = "مصاريف أخرى", Type = "Expense", ParentID = null },
                    new ChartOfAccount { AccountID = 7210, Code = "7210", Name = "مصاريف بنكية", Type = "Expense", ParentID = 7200 },
                    new ChartOfAccount { AccountID = 7220, Code = "7220", Name = "إهلاك", Type = "Expense", ParentID = 7200 },
                 //   داخل قسم الإيرادات:
                    new ChartOfAccount
                           {
                            AccountID = 6400,
                            Code = "6400",
                            Name = "أرباح فروقات الجرد",
                            Type = "Revenue",
                            ParentID = 6000
                                },

                              //وداخ المصروفات:

                              new ChartOfAccount
                               {
                                AccountID = 7230,
                                 Code = "7230",
                                 Name = "خسائر فروقات الجرد",
                                 Type = "Expense",
                                  ParentID = 7200
                                }


                };
            
                context.chartOfAccounts.AddRange(accounts);
                context.SaveChanges();
            }
        
if (!context.postingRules.Any())
                {
                    var postingRules = new List<PostingRule>
    {
        // 🟢 المبيعات
        // 1. مبيعات نقدية (كاش)
        new PostingRule
        {
            Operation = "CashSale",
            DebitAccountID = 1110,   // الصندوق
            CreditAccountID = 6100,  // إيرادات المبيعات
            Description = "تسجيل عملية بيع نقدي"
        },

        // 2. مبيعات آجلة (ذمم مدينة)
        new PostingRule
        {
            Operation = "CreditSale",
            DebitAccountID = 1200,   // الذمم المدينة
            CreditAccountID = 6100,  // إيرادات المبيعات
            Description = "تسجيل عملية بيع آجل"
        },

        // 🛒 المشتريات
        // 3. مشتريات نقدية (كاش)
        new PostingRule
        {
            Operation = "CashPurchase",
            DebitAccountID = 1300,   // المخزون
            CreditAccountID = 1110,  // الصندوق
            Description = "تسجيل عملية شراء نقدي"
        },

        // 4. مشتريات آجلة (على الحساب)
        new PostingRule
        {
            Operation = "CreditPurchase",
            DebitAccountID = 1300,   // المخزون
            CreditAccountID = 3100,  // الموردين (ذمم دائنة)
            Description = "تسجيل عملية شراء آجل"
        },

        // 🔁 مرتجع مبيعات
        new PostingRule
        {
            Operation = "SaleReturn",
            DebitAccountID = 6300,   // مردودات المبيعات
            CreditAccountID = 1200,  // الذمم المدينة
            Description = "تسجيل عملية مرتجع مبيعات"
        },

        // 🔁 مرتجع مشتريات
        new PostingRule
        {
            Operation = "PurchaseReturn",
            DebitAccountID = 3100,   // الموردين
            CreditAccountID = 1300,  // المخزون
            Description = "تسجيل عملية مرتجع مشتريات"
        },

        // 💵 قبض نقدي من عميل
        new PostingRule
        {
            Operation = "CashReceipt",
            DebitAccountID = 1110,   // الصندوق
            CreditAccountID = 1200,  // الذمم المدينة
            Description = "تسجيل قبض نقدي من عميل"
        },

        // 💸 دفع نقدي لمورد
        new PostingRule
        {
            Operation = "CashPayment",
            DebitAccountID = 3100,   // الموردين
            CreditAccountID = 1110,  // الصندوق
            Description = "تسجيل دفع نقدي لمورد"
        },

        // 🧾 مصروف تشغيل
        new PostingRule
        {
            Operation = "Expense",
            DebitAccountID = 7110,   // مصاريف التشغيل
            CreditAccountID = 1110,  // الصندوق
            Description = "تسجيل عملية مصروف تشغيل"
        },

        // 💰 إيراد آخر
        new PostingRule
        {
            Operation = "OtherIncome",
            DebitAccountID = 1110,   // الصندوق
            CreditAccountID = 6200,  // خصم مسموح به / إيرادات أخرى
            Description = "تسجيل عملية إيراد آخر"
        },

        // 🏦 إيداع نقدي في البنك
        new PostingRule
        {
            Operation = "Deposit",
            DebitAccountID = 1120,   // البنك
            CreditAccountID = 1110,  // الصندوق
            Description = "تسجيل إيداع نقدي في البنك"
        },

        // 🏧 سحب نقدي من البنك
        new PostingRule
        {
            Operation = "Withdrawal",
            DebitAccountID = 1110,   // الصندوق
            CreditAccountID = 1120,  // البنك
            Description = "تسجيل سحب نقدي من البنك"
        },
        // مرتجع مبيعات نقدية
new PostingRule
{
    Operation = "CashSaleReturn",
    DebitAccountID = 6300,
    CreditAccountID = 1110,
    Description = "مرتجع مبيعات نقدية"
},

// مرتجع مبيعات آجلة
new PostingRule
{
    Operation = "CreditSaleReturn",
    DebitAccountID = 6300,
    CreditAccountID = 1200,
    Description = "مرتجع مبيعات آجلة"
},

// مرتجع مشتريات نقدية
new PostingRule
{
    Operation = "CashPurchaseReturn",
    DebitAccountID = 1110,
    CreditAccountID = 1300,
    Description = "مرتجع مشتريات نقدية"
},

// مرتجع مشتريات آجلة
new PostingRule
{
    Operation = "CreditPurchaseReturn",
    DebitAccountID = 3100,
    CreditAccountID = 1300,
    Description = "مرتجع مشتريات آجلة"
}
    };

                    context.postingRules.AddRange(postingRules);
                    context.SaveChanges();
                }

            }

        }
}
