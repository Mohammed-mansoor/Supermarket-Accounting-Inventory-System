using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Category
{
    [Key]
    public int CategoryID { get; set; }

    [Required, Display(Name = "Name")]
    public string Name { get; set; }

    [Display(Name = "ParentName")]
    public int? ParentID { get; set; }

    [ForeignKey("ParentID"), Display(Name = "ParentName")]
    public Category Parent { get; set; }

    public ICollection<Category> Children { get; set; }
    public ICollection<Product> Products { get; set; }
}