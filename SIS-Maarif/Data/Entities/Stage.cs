using System.ComponentModel.DataAnnotations;

namespace SIS_Maarif.Data.Entities;

/// <summary>
/// Represents an academic stage/year (First/Second/Third/Fourth year).
/// Students belong to a stage, and courses are offered for specific stages.
/// </summary>
public class Stage
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Display(Name = "Stage Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Stage Number")]
    [Range(1, 6)]
    public int StageNumber { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    // Navigation properties
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
