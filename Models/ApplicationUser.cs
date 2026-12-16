
using Microsoft.AspNetCore.Identity;
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

public class ApplicationUser:IdentityUser
    {


    [Required, Display(Name = "FullName")]
    public string FullName { get; set; }

    [Required, Display(Name = "Role")]
    public string Role { get; set; }

    [Required, Display(Name = "CreatedAt")]
    public DateTime CreatedAt { get; set; }

    public ICollection<CashSession> CashSessions { get; set; }
    public ICollection<StockMovement> StockMovements { get; set; }
    public ICollection<Payment> Payments { get; set; }
    public ICollection<JournalEntry> JournalEntries { get; set; }
}



