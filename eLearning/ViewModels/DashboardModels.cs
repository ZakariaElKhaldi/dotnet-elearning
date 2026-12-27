using eLearning.Models;

namespace eLearning.ViewModels;

public record StudentCourse(Course Course, int Finished, int Total, Guid? Certificate, int Minutes);
public record Dashboard(string FirstName, List<StudentCourse> Courses, int Goal, DateTime Today,
    HashSet<DateTime> Activity, int Streak, string Tab, List<Course> Suggestions, HashSet<int> Saved);
public record TeacherCourse(Course Course, int Students, int Completions);
public record RosterEntry(string Name, int Lessons, int Quizzes, DateTime? Completed);
public record StudioCourse(Outline Outline, List<RosterEntry> Students, bool CanEdit,
    Dictionary<int, List<QuestionPreview>> QuizPreviews, decimal? MeanScore);
public record QuestionPreview(string Text, List<Answer> Options);
public record Member(int Id, string Name, string Email, List<string> Roles, bool Suspended);
public record AdminDashboard(int UserCount, int EnrollmentCount, List<Course> Courses,
    List<Category> Categories, List<Member> Members, string? Search, int MemberPage, int MemberCount,
    int CoursePage, int CourseCount, string? Filter, CourseStatus? Status, int Published, int Completed);
public record Discussion(Course Course, bool Staff, List<CoursePost> Posts, bool Single);
