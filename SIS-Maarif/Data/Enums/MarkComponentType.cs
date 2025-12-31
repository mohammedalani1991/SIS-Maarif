using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Enums;

/// <summary>
/// Represents the different types of mark components that can be configured for a course.
/// Each course can enable different combinations of these components.
/// </summary>
public enum MarkComponentType
{
    [Display(Name = "Quiz")]
    Quiz = 1,

    [Display(Name = "Project")]
    Project = 2,

    [Display(Name = "Report")]
    Report = 3,

    [Display(Name = "Practical")]
    Practical = 4,

    [Display(Name = "Midterm Exam")]
    Midterm = 5,

    [Display(Name = "Final Exam")]
    Final = 6
}
