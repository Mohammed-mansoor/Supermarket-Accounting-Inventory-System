
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class UnitConversion
    {
    [Key]
    public int ConversionID { get; set; }

    [Required, Display(Name = "ProductName")]
    public int ProductID { get; set; }

    [ForeignKey("ProductID"), Display(Name = "ProductName")]
    public Product Product { get; set; }

    [Required, Display(Name = "FromUnitName")]
    public int FromUnitID { get; set; }

    [ForeignKey("FromUnitID"), Display(Name = "FromUnitName")]
    public Unit FromUnit { get; set; }

    [Required, Display(Name = "ToUnitName")]
    public int ToUnitID { get; set; }

    [ForeignKey("ToUnitID"), Display(Name = "ToUnitName")]
    public Unit ToUnit { get; set; }

    [Required, Display(Name = "Factor")]
    public decimal Factor { get; set; }
}