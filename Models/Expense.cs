using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

public class Expense
{
    [Key]
    public int ExpenseID { get; set; }

    // طول الحروف 
    [StringLength(100)]
    public string? ExpenseNo { get; set; }

    public DateTime Date { get; set; } = DateTime.Now;

    [Required]
    public string ExpenseType { get; set; }

    [Required]
    public decimal Amount { get; set; }

    public string Description { get; set; }

    public string UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public ApplicationUser User { get; set; }
}