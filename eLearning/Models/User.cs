using Microsoft.AspNetCore.Identity;

namespace eLearning.Models;

public class User : IdentityUser<int>
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? ProfilePicture { get; set; }
    public string? Bio { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int WeeklyGoal { get; set; } = 3;
    public bool IsActive { get; set; } = true;
}
