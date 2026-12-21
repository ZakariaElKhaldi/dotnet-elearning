using Microsoft.EntityFrameworkCore;

namespace eLearning.Models;

[PrimaryKey(nameof(UserId), nameof(CourseId))]
public class Enrollment
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public EnrollmentStatus Status { get; set; }
}
