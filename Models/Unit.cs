using System.Collections;
using System.ComponentModel.DataAnnotations;

public class Unit
{
    [Key]
    public int UnitID { get; set; }

    [Required, Display(Name = "Code")]
    public string Code { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    public ICollection<Product> Products { get; set; }
    public ICollection<UnitConversion> UnitConversionsFrom { get; set; }
    public ICollection<UnitConversion> UnitConversionsTo { get; set; }
}