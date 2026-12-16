
using System.ComponentModel.DataAnnotations;

public class RegisterUserViewModel
{
    [Key]
    public int Id { get; set; }
    [Required]
    public string UserName { get; set; }
    [DataType(DataType.Password)]
    [Required]
    public string Password { get; set; }
    [DataType(DataType.Password)]
    [Required]
    [Compare("Password")]
    public string ConfirmPassword { get; set; }
    
    public string FullName { get; set; }

  
    public string Role { get; set; }

   
    public DateTime CreatedAt { get; set; }
    // public string Address { get; set; }


}


