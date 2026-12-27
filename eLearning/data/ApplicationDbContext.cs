using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using eLearning.Models;

namespace eLearning.Data;

public class ApplicationDbContext : IdentityDbContext<User, IdentityRole<int>, int>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Upload> Uploads => Set<Upload>();
    public DbSet<StudyRecord> StudyRecords => Set<StudyRecord>();
    public DbSet<CoursePost> CoursePosts => Set<CoursePost>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Chapter> Chapters { get; set; }
    public DbSet<Lesson> Lessons { get; set; }
    public DbSet<LessonProgress> LessonProgress { get; set; }
    public DbSet<Quiz> Quizzes { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<Answer> Answers { get; set; }
    public DbSet<QuizAttempt> QuizAttempts { get; set; }
    public DbSet<StudentAnswer> StudentAnswers { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<Certificate> Certificates { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<User>().Property(u => u.WeeklyGoal).HasDefaultValue(3);
        builder.Entity<LessonProgress>().HasIndex(p => new { p.UserId, p.CompletedAt });
        builder.Entity<Notification>().HasIndex(n => new { n.UserId, n.Read, n.Id });
        builder.Entity<CoursePost>().HasIndex(p => new { p.CourseId, p.Id });
        builder.Entity<Course>().HasIndex(c => new { c.Status, c.CategoryId, c.Level });
        builder.Entity<QuizAttempt>().HasIndex(a => new { a.UserId, a.QuizId, a.IsPassed });

        builder.Entity<IdentityRole<int>>().HasData(
            new IdentityRole<int> { Id = 1, Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin" },
            new IdentityRole<int> { Id = 2, Name = "Teacher", NormalizedName = "TEACHER", ConcurrencyStamp = "teacher" },
            new IdentityRole<int> { Id = 3, Name = "Student", NormalizedName = "STUDENT", ConcurrencyStamp = "student" });

        builder.Entity<User>().Property(u => u.IsActive).HasDefaultValue(true);
        builder.Entity<User>().Property(u => u.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<Enrollment>().Property(e => e.EnrolledAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<Course>().Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<Course>().ToTable(t => t.HasCheckConstraint("CK_Course_Published",
            "\"Status\" <> 2 OR (\"TeacherId\" IS NOT NULL AND \"CategoryId\" IS NOT NULL)"));
        builder.Entity<Course>().HasOne(c => c.Teacher).WithMany()
            .HasForeignKey(c => c.TeacherId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<LessonProgress>().HasKey(p => new { p.UserId, p.LessonId });
        builder.Entity<Review>().HasIndex(r => new { r.UserId, r.CourseId }).IsUnique();
        builder.Entity<Review>().ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        builder.Entity<Certificate>().HasIndex(c => c.CertificateCode).IsUnique();
        builder.Entity<Certificate>().HasIndex(c => new { c.UserId, c.CourseId }).IsUnique();
        builder.Entity<Quiz>().ToTable(t => t.HasCheckConstraint("CK_Quiz_PassingScore", "\"PassingScore\" BETWEEN 0 AND 100"));
        builder.Entity<Answer>().HasIndex(a => a.QuestionId).IsUnique().HasFilter("\"IsCorrect\"");
        builder.Entity<StudentAnswer>().HasIndex(a => new { a.QuizAttemptId, a.QuestionId }).IsUnique();
        builder.Entity<StudentAnswer>().HasOne(a => a.Answer).WithMany()
            .HasForeignKey(a => new { a.AnswerId, a.QuestionId })
            .HasPrincipalKey(a => new { a.Id, a.QuestionId });
    }
}
