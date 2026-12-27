using eLearning.Data;
using eLearning.Models;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

// Optional preview content. The editorial account has no password, external login or privileged role.
public static class SampleCourses
{
    public static async Task CreateAsync(ApplicationDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(921, 0)");
        if (await db.Courses.AnyAsync()) return;
        var editor = new User
        {
            FirstName = "Field", LastName = "Notes", UserName = "field-notes-editor",
            NormalizedUserName = "FIELD-NOTES-EDITOR", SecurityStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = true, LockoutEnd = DateTimeOffset.MaxValue
        };
        async Task Add(string category, string title, string summary, string image, string first, string text,
            string second, string exercise, string prompt, string correct, string distractor)
        {
            var subject = await db.Categories.FirstOrDefaultAsync(c => c.Name == category)
                ?? new Category { Name = category };
            var course = new Course
            {
                Title = title, Description = summary, Teacher = editor, Category = subject,
                ThumbnailUrl = "/images/" + image + ".svg", Status = CourseStatus.Published
            };
            var chapter = new Chapter { Title = "In the field", Course = course, OrderIndex = 1 };
            db.Lessons.AddRange(
                new Lesson { Title = first, Content = text, DurationMinutes = 2, Chapter = chapter, OrderIndex = 1 },
                new Lesson { Title = second, Content = exercise, DurationMinutes = 3, Chapter = chapter, OrderIndex = 2 });
            var quiz = new Quiz { Title = "Check your understanding", PassingScore = 100, Chapter = chapter };
            var question = new Question { Text = prompt, Quiz = quiz, OrderIndex = 1 };
            db.Answers.AddRange(new Answer { Question = question, Text = distractor },
                new Answer { Question = question, Text = correct, IsCorrect = true });
            await db.SaveChangesAsync();
        }

        await Add("Geography", "Reading the landscape", "Use contour lines to compare climbs and choose a gentler route.",
            "contours", "Trace a contour",
            "A contour joins points at the same elevation. On a map with a 20 m interval, each step from one line to the next uphill adds 20 m. Starting at 100 m, the next three uphill lines are 120, 140 and 160 m.",
            "Compare two routes",
            "Sketch four parallel lines close together. Draw another four twice as far apart. Imagine walking straight across each set. Both walks gain the same height, but the second spreads the climb over twice the distance. Which would feel gentler?",
            "Two routes gain 60 m. Which has the gentler average slope?", "The longer route", "The shorter route");
        await Add("Astronomy", "Navigating the night sky", "Learn how the Big Dipper points to Polaris in the Northern Hemisphere.",
            "stars", "Find the pointer stars",
            "Find the Big Dipper’s four-star bowl and curved handle. On the edge opposite the handle, draw a line from the bottom star through the top star. Extend that line roughly five times the distance between them to find Polaris.",
            "Observe the rotation",
            "Face north from a location with a clear view. Sketch Polaris and two surrounding stars against a fixed landmark. Repeat an hour later. The other stars appear to rotate around the north celestial pole, very close to Polaris.",
            "Which direction are you facing when looking at Polaris?", "North", "South");
        await Add("Math", "Plan a day hike", "Turn distance, pace and rest stops into a practical time estimate.",
            "watch", "Calculate moving time",
            "Divide distance by average speed using matching units. Walking 9 km at 3 km per hour takes 3 hours. For uneven terrain, estimate the uphill and downhill sections separately and add them.",
            "Allow for breaks",
            "A 4 km ascent at 2 km per hour takes two hours. A 4 km descent at 4 km per hour adds one. Two 15-minute breaks bring the estimate to three and a half hours. Leave extra time for weather and route changes.",
            "At 3 km/h, how long does 6 km plus a 15-minute break take?", "2 hours 15 minutes", "1 hour 45 minutes");
        await transaction.CommitAsync();
    }
}
