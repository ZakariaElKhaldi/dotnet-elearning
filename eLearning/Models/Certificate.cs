namespace eLearning.Models;

public class Certificate
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public Guid CertificateCode { get; set; } = Guid.NewGuid();
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public string? FileUrl { get; set; }
}
