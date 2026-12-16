
using System.Collections;
using System.ComponentModel.DataAnnotations;

public class Supplier
    {
   [Key]
    public int SupplierID { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    [Required, Display(Name = "Phone")]
    public string Phone { get; set; }

    [Required, Display(Name = "Address")]
    public string Address { get; set; }

   // public ICollection<Purchase> Purchases { get; set; }
}

