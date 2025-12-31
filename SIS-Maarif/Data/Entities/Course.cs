using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents a course offered in a specific semester for a specific stage.
/// Each course has a dynamic mark configuration.
/// </summary>
public class Course
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    [Display(Name = "Course Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    [Display(Name = "Course Code")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Semester")]
    public int SemesterId { get; set; }

    [Display(Name = "Stage")]
    public int StageId { get; set; }

    [Display(Name = "Credit Hours")]
    [Range(1, 6)]
    public int CreditHours { get; set; } = 3;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public Semester Semester { get; set; } = null!;
    public Stage Stage { get; set; } = null!;
    public ICollection<CourseMarkComponent> MarkComponents { get; set; } = new List<CourseMarkComponent>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
