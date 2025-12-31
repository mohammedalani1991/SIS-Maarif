using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents a student's enrollment in a specific course.
/// This is a many-to-many relationship between Students and Courses.
/// Not all students in a stage take all courses - enrollment is manual.
/// </summary>
public class Enrollment
{
    public int Id { get; set; }

    [Display(Name = "Student")]
    public int StudentId { get; set; }

    [Display(Name = "Course")]
    public int CourseId { get; set; }

    [Display(Name = "Enrollment Date")]
    [DataType(DataType.Date)]
    public DateTime EnrollmentDate { get; set; } = DateTime.Now;

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Navigation properties
    public Student Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ICollection<StudentMark> Marks { get; set; } = new List<StudentMark>();
}
