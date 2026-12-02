using System.Text.Json.Serialization;

namespace UniversitySystem.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    [JsonIgnore]
    public ICollection<Teacher> Teachers { get; set; } = new List<Teacher>();
}

public class Teacher
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string AcademicDegree { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
    [JsonIgnore]
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Student
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string GroupCode { get; set; } = string.Empty;
    public string? Email { get; set; }
    public StudentCard? StudentCard { get; set; }
    [JsonIgnore]
    public ICollection<StudentCourse> StudentCourses { get; set; } = new List<StudentCourse>();
}

public class StudentCard
{
    public int StudentId { get; set; }
    [JsonIgnore]
    public Student? Student { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
}

public class Course
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
    [JsonIgnore]
    public ICollection<StudentCourse> StudentCourses { get; set; } = new List<StudentCourse>();
}

public class StudentCourse
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public int? Grade { get; set; }
}

public class GradeAuditLog
{
    public int LogId { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public int? OldGrade { get; set; }
    public int? NewGrade { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class StudentAnalyticsView
{
    public int StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string GroupCode { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? CardNumber { get; set; }
    public long CoursesCount { get; set; }
    public decimal AvgGrade { get; set; }
    public long EarnedCredits { get; set; }
    public long DebtsCount { get; set; }
    public string ScholarshipStatus { get; set; } = string.Empty;
}