using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SIS_Maarif.Data.Enums;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents a mark component configuration for a specific course.
/// This allows each course to have its own custom mark breakdown.
/// Example: Course A might have Quiz(10) + Midterm(15) + Practical(25) + Final(50)
///          Course B might have Project(20) + Report(10) + Midterm(20) + Final(50)
/// </summary>
public class CourseMarkComponent
{
    public int Id { get; set; }

    [Display(Name = "Course")]
    public int CourseId { get; set; }

    [Required]
    [Display(Name = "Component Type")]
    public MarkComponentType ComponentType { get; set; }

    [Required]
    [Display(Name = "Maximum Marks")]
    [Range(0, 100)]
    [Column(TypeName = "decimal(5,2)")]
    public decimal MaxMarks { get; set; }

    [Display(Name = "Is Enabled")]
    public bool IsEnabled { get; set; } = true;

    [Display(Name = "Display Order")]
    public int DisplayOrder { get; set; }

    // Navigation properties
    public Course Course { get; set; } = null!;
}
