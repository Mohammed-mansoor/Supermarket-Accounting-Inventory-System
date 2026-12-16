using System;
using System.Collections.Generic;
using System.Linq;

public class AccountDashboardViewModel
{
    public int AccountID { get; set; }
    public string AccountName { get; set; }
    public string AccountType { get; set; }
    public List<JournalDetailViewModel> JournalDetails { get; set; } = new();

    public decimal TotalDebit => JournalDetails.Sum(j => j.Debit);
    public decimal TotalCredit => JournalDetails.Sum(j => j.Credit);
    public decimal NetProfitLoss => TotalCredit - TotalDebit;
}

public class JournalDetailViewModel
{
    public DateTime Date { get; set; }
    public string Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string RefNo { get; set; }
}