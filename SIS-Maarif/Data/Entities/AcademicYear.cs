using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents an academic year (e.g., 2025-2026).
/// Each academic year contains multiple semesters.
/// </summary>
public class AcademicYear
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Display(Name = "Academic Year")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Display(Name = "End Date")]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<Semester> Semesters { get; set; } = new List<Semester>();
}
