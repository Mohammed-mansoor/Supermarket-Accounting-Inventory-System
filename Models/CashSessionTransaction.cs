using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class CashSessionTransaction
{
    [Key]
    public int TransactionID { get; set; }

    [Required]
    public int SessionID { get; set; }

    [ForeignKey("SessionID")]
    public CashSession Session { get; set; }

    [Required]
    public string UserID { get; set; }

    [ForeignKey("UserID")]
    public ApplicationUser User { get; set; }

    [Required]
    public DateTime Date { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    public string OperationType { get; set; } // مثل: Sale, Purchase, Payment, Refund, etc.

    [StringLength(100)]
    public string Reference { get; set; } // مثل: SAL-101, PUR-202

    [Required]
    public decimal Amount { get; set; }

    [Required]
    public bool IsIncoming { get; set; } // true = مبلغ دخل الصندوق، false = خرج من الصندوق

    [StringLength(255)]
    public string Notes { get; set; }
}
