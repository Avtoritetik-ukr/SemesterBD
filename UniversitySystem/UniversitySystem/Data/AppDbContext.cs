using Microsoft.EntityFrameworkCore;
using UniversitySystem.Models;

namespace UniversitySystem.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentCard> StudentCards => Set<StudentCard>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<StudentCourse> StudentCourses => Set<StudentCourse>();
    public DbSet<GradeAuditLog> GradeAuditLogs => Set<GradeAuditLog>();
    public DbSet<User> Users => Set<User>();
    public DbSet<StudentAnalyticsView> StudentAnalytics => Set<StudentAnalyticsView>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<Teacher>(e =>
        {
            e.ToTable("teachers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            e.Property(x => x.AcademicDegree).HasColumnName("academic_degree").HasMaxLength(100).IsRequired();
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.HasOne(x => x.Department).WithMany(d => d.Teachers).HasForeignKey(x => x.DepartmentId);
        });

        modelBuilder.Entity<Student>(e =>
        {
            e.ToTable("students");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            e.Property(x => x.GroupCode).HasColumnName("group_code").HasMaxLength(20).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(100);
        });

        modelBuilder.Entity<StudentCard>(e =>
        {
            e.ToTable("student_cards");
            e.HasKey(x => x.StudentId);
            e.Property(x => x.StudentId).HasColumnName("student_id");
            e.Property(x => x.CardNumber).HasColumnName("card_number").HasMaxLength(50).IsRequired();
            e.Property(x => x.IssueDate).HasColumnName("issue_date");
            e.HasOne(x => x.Student).WithOne(s => s.StudentCard).HasForeignKey<StudentCard>(x => x.StudentId);
        });

        modelBuilder.Entity<Course>(e =>
        {
            e.ToTable("courses");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
            e.Property(x => x.Credits).HasColumnName("credits");
            e.Property(x => x.TeacherId).HasColumnName("teacher_id");
            e.HasOne(x => x.Teacher).WithMany(t => t.Courses).HasForeignKey(x => x.TeacherId);
        });

        modelBuilder.Entity<StudentCourse>(e =>
        {
            e.ToTable("student_courses");
            e.HasKey(x => new { x.StudentId, x.CourseId });
            e.Property(x => x.StudentId).HasColumnName("student_id");
            e.Property(x => x.CourseId).HasColumnName("course_id");
            e.Property(x => x.EnrollmentDate).HasColumnName("enrollment_date");
            e.Property(x => x.Grade).HasColumnName("grade");
            e.HasOne(x => x.Student).WithMany(s => s.StudentCourses).HasForeignKey(x => x.StudentId);
            e.HasOne(x => x.Course).WithMany(c => c.StudentCourses).HasForeignKey(x => x.CourseId);
        });

        modelBuilder.Entity<GradeAuditLog>(e =>
        {
            e.ToTable("grade_audit_logs");
            e.HasKey(x => x.LogId);
            e.Property(x => x.LogId).HasColumnName("log_id");
            e.Property(x => x.StudentId).HasColumnName("student_id");
            e.Property(x => x.CourseId).HasColumnName("course_id");
            e.Property(x => x.OldGrade).HasColumnName("old_grade");
            e.Property(x => x.NewGrade).HasColumnName("new_grade");
            e.Property(x => x.ChangedAt).HasColumnName("changed_at");
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.Role).HasColumnName("role").HasMaxLength(20).IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<StudentAnalyticsView>(e =>
        {
            e.ToView("v_student_analytics");
            e.HasKey(x => x.StudentId);
            e.Property(x => x.StudentId).HasColumnName("student_id");
            e.Property(x => x.FullName).HasColumnName("full_name");
            e.Property(x => x.GroupCode).HasColumnName("group_code");
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.CardNumber).HasColumnName("card_number");
            e.Property(x => x.CoursesCount).HasColumnName("courses_count");
            e.Property(x => x.AvgGrade).HasColumnName("avg_grade");
            e.Property(x => x.EarnedCredits).HasColumnName("earned_credits");
            e.Property(x => x.DebtsCount).HasColumnName("debts_count");
            e.Property(x => x.ScholarshipStatus).HasColumnName("scholarship_status");
        });
    }
}