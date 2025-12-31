using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SIS_Maarif.Data.Enums;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents a student's marks for a specific component in an enrolled course.
/// The mark components are dynamic based on the course configuration.
/// </summary>
public class StudentMark
{
    public int Id { get; set; }

    [Display(Name = "Enrollment")]
    public int EnrollmentId { get; set; }

    [Required]
    [Display(Name = "Component Type")]
    public MarkComponentType ComponentType { get; set; }

    [Required]
    [Display(Name = "Marks Obtained")]
    [Range(0, 100)]
    [Column(TypeName = "decimal(5,2)")]
    public decimal MarksObtained { get; set; }

    [Display(Name = "Entry Date")]
    public DateTime EntryDate { get; set; } = DateTime.Now;

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Navigation properties
    public Enrollment Enrollment { get; set; } = null!;
}
