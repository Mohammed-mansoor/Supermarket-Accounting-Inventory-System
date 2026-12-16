
using System.Collections;
using System.ComponentModel.DataAnnotations;

public class Customer
{
    [Key]
    public int CustomerID { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    [Required, Display(Name = "Phone")]
    public string Phone { get; set; }

    [Required, Display(Name = "Address")]
    public string Address { get; set; }

    [Required, Display(Name = "IsActive")]
    public bool IsActive { get; set; }

  //  public ICollection<Sale> Sales { get; set; }
}