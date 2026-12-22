using Microsoft.AspNetCore.Identity;

namespace BookingPlatform.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
