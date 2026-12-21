
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace KrikbuzzLive.API.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
