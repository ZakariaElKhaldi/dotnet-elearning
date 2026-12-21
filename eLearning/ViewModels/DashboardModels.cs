using eLearning.Models;

namespace eLearning.ViewModels;

public record StudentCourse(CourseSummary Course, int CompletedLessons, int TotalLessons);

public record StudentDashboardViewModel(IReadOnlyList<StudentCourse> Courses, int CertificateCount);

public record TeacherCourse(CourseSummary Course, CourseStatus Status, int StudentCount);

public record TeacherDashboardViewModel(IReadOnlyList<TeacherCourse> Courses);

public record AdminDashboardViewModel(int UserCount, int CourseCount, int EnrollmentCount,
    IReadOnlyList<CourseSummary> PendingCourses);
