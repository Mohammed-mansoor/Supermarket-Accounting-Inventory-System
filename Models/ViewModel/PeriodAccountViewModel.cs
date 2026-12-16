//تربط الحسابات بفتره معينه
using System;
using System.Collections.Generic;

public class PeriodAccountViewModel
{
    public int PeriodID { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // عرض اسم الفترة بشكل جميل
    public string PeriodName => $"{StartDate:yyyy-MM-dd} إلى {EndDate:yyyy-MM-dd}";

    // كل الحسابات المتاحة
    public List<ChartOfAccount> Accounts { get; set; } = new List<ChartOfAccount>();

    // الحسابات المختارة للفترة
    public List<int> SelectedAccountIDs { get; set; } = new List<int>();
}

