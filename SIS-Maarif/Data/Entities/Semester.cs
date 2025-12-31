using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents a semester within an academic year (First/Second).
/// Each semester contains multiple courses.
/// </summary>
public class Semester
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Display(Name = "Semester Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Academic Year")]
    public int AcademicYearId { get; set; }

    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Display(Name = "End Date")]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public AcademicYear AcademicYear { get; set; } = null!;
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
