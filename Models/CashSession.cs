using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

public class CashSession
{
    [Key]
    public int SessionID { get; set; }

    [Required]
    public string UserID { get; set; }

    [ForeignKey("UserID")]
    public ApplicationUser User { get; set; }

    [Required]
    public DateTime OpenTime { get; set; }

    public DateTime? CloseTime { get; set; }

    [Required]
    public decimal OpeningBalance { get; set; }

    [Required]
    public decimal ClosingBalance { get; set; }

    [Required]
    public decimal Difference { get; set; }

    // 🟢 العلاقة مع العمليات
    public ICollection<CashSessionTransaction> CashSessionTransactions { get; set; }
}
