using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Data.Enums;

namespace SIS_Maarif.Data;

/// <summary>
/// Database context for the Student Information System.
/// Manages all entities and their relationships.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets for all entities
    public DbSet<AcademicYear> AcademicYears { get; set; }
    public DbSet<Semester> Semesters { get; set; }
    public DbSet<Stage> Stages { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<CourseMarkComponent> CourseMarkComponents { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<StudentMark> StudentMarks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure AcademicYear
        modelBuilder.Entity<AcademicYear>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
        });

        // Configure Semester
        modelBuilder.Entity<Semester>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);

            entity.HasOne(e => e.AcademicYear)
                .WithMany(a => a.Semesters)
                .HasForeignKey(e => e.AcademicYearId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.AcademicYearId, e.Name }).IsUnique();
        });

        // Configure Stage
        modelBuilder.Entity<Stage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.StageNumber).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
        });

        // Configure Course
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(20);

            entity.HasOne(e => e.Semester)
                .WithMany(s => s.Courses)
                .HasForeignKey(e => e.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Stage)
                .WithMany(s => s.Courses)
                .HasForeignKey(e => e.StageId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => new { e.SemesterId, e.StageId, e.Name });
        });

        // Configure CourseMarkComponent
        modelBuilder.Entity<CourseMarkComponent>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Course)
                .WithMany(c => c.MarkComponents)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Ensure a course can't have duplicate component types
            entity.HasIndex(e => new { e.CourseId, e.ComponentType }).IsUnique();

            entity.Property(e => e.MaxMarks)
                .HasColumnType("decimal(5,2)")
                .IsRequired();
        });

        // Configure Student
        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.StudentId).IsUnique();
            entity.Property(e => e.StudentId).IsRequired().HasMaxLength(20);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);

            entity.HasOne(e => e.Stage)
                .WithMany(s => s.Students)
                .HasForeignKey(e => e.StageId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.FullName);
        });

        // Configure Enrollment
        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Student)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Prevent duplicate enrollments
            entity.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();
        });

        // Configure StudentMark
        modelBuilder.Entity<StudentMark>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Enrollment)
                .WithMany(en => en.Marks)
                .HasForeignKey(e => e.EnrollmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Ensure a student can't have duplicate marks for the same component in an enrollment
            entity.HasIndex(e => new { e.EnrollmentId, e.ComponentType }).IsUnique();

            entity.Property(e => e.MarksObtained)
                .HasColumnType("decimal(5,2)")
                .IsRequired();
        });

        // Seed initial data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        // Seed Stages
        modelBuilder.Entity<Stage>().HasData(
            new Stage { Id = 1, Name = "First Year", StageNumber = 1, Description = "First year students" },
            new Stage { Id = 2, Name = "Second Year", StageNumber = 2, Description = "Second year students" },
            new Stage { Id = 3, Name = "Third Year", StageNumber = 3, Description = "Third year students" },
            new Stage { Id = 4, Name = "Fourth Year", StageNumber = 4, Description = "Fourth year students" }
        );

        // Seed Academic Year
        modelBuilder.Entity<AcademicYear>().HasData(
            new AcademicYear
            {
                Id = 1,
                Name = "2025-2026",
                StartDate = new DateTime(2025, 9, 1),
                EndDate = new DateTime(2026, 6, 30),
                IsActive = true
            }
        );

        // Seed Semesters
        modelBuilder.Entity<Semester>().HasData(
            new Semester
            {
                Id = 1,
                Name = "First Semester",
                AcademicYearId = 1,
                StartDate = new DateTime(2025, 9, 1),
                EndDate = new DateTime(2026, 1, 31),
                IsActive = true
            },
            new Semester
            {
                Id = 2,
                Name = "Second Semester",
                AcademicYearId = 1,
                StartDate = new DateTime(2026, 2, 1),
                EndDate = new DateTime(2026, 6, 30),
                IsActive = true
            }
        );
    }
}
