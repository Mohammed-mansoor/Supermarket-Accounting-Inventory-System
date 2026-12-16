
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Xml.Linq;

public class Capital//تمثل راس المال لصاحب الشركه
    {
    [Key]
    public int CapitalID { get; set; }

    [Required, Display(Name = "OwnerName")]
    public string OwnerName { get; set; }

    [Required, Display(Name = "Amount")]
    public decimal Amount { get; set; }

    [Required, Display(Name = "Type")]
    public string Type { get; set; }

    [Required, Display(Name = "Date")]
    public DateTime Date { get; set; } = DateTime.Now;
    [Required(ErrorMessage = "الحساب مطلوب")]
    [Range(1, int.MaxValue, ErrorMessage = "الرجاء اختيار حساب صحيح")]
    [Display(Name = "الحساب")]
    public int AccountID { get; set; }
    [ForeignKey("AccountID")]
    [Display(Name = "الحساب")]
    public ChartOfAccount? Account { get; set; }
    [Display(Name = "RefNo")]
  //اضافات جديده
  //اضافات جديده
    public string? RefNo { get; set; } 
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
  public bool IsDeleted { get; set; } = false;

   

}
