using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Enums;

namespace SIS_Maarif.Services;

/// <summary>
/// Service for generating statistical reports and analytics.
/// </summary>
public class ReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Gets statistics for all courses in a specific stage.
    /// </summary>
    public async Task<List<CourseStatistics>> GetStageStatisticsAsync(int stageId, int? semesterId = null)
    {
        var query = _context.Courses
            .Where(c => c.StageId == stageId && c.IsActive);

        if (semesterId.HasValue)
            query = query.Where(c => c.SemesterId == semesterId.Value);

        var courses = await query
            .Include(c => c.Semester)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Marks)
            .ToListAsync();

        var statistics = new List<CourseStatistics>();

        foreach (var course in courses)
        {
            var enrolledStudents = course.Enrollments.Count(e => e.IsActive);
            var studentTotals = new List<decimal>();

            foreach (var enrollment in course.Enrollments.Where(e => e.IsActive))
            {
                var semesterWork = enrollment.Marks
                    .Where(m => m.ComponentType != MarkComponentType.Final)
                    .Sum(m => m.MarksObtained);

                var finalMark = enrollment.Marks
                    .FirstOrDefault(m => m.ComponentType == MarkComponentType.Final)?.MarksObtained ?? 0;

                var total = semesterWork + finalMark;
                if (total > 0) // Only count if student has any marks
                    studentTotals.Add(total);
            }

            statistics.Add(new CourseStatistics
            {
                CourseId = course.Id,
                CourseCode = course.Code,
                CourseName = course.Name,
                SemesterName = course.Semester.Name,
                EnrolledStudents = enrolledStudents,
                StudentsWithMarks = studentTotals.Count,
                AverageMark = studentTotals.Any() ? studentTotals.Average() : 0,
                MinMark = studentTotals.Any() ? studentTotals.Min() : 0,
                MaxMark = studentTotals.Any() ? studentTotals.Max() : 0,
                PassCount = studentTotals.Count(m => m >= 50),
                FailCount = studentTotals.Count(m => m < 50)
            });
        }

        return statistics.OrderBy(s => s.SemesterName).ThenBy(s => s.CourseName).ToList();
    }

    /// <summary>
    /// Gets detailed marks breakdown for a student.
    /// </summary>
    public async Task<StudentTranscriptData?> GetStudentTranscriptDataAsync(int studentId)
    {
        var student = await _context.Students
            .Include(s => s.Stage)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
                    .ThenInclude(c => c.Semester)
                        .ThenInclude(s => s.AcademicYear)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Marks)
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student == null)
            return null;

        var courses = new List<CourseMarksData>();

        foreach (var enrollment in student.Enrollments.Where(e => e.IsActive))
        {
            var semesterWork = enrollment.Marks
                .Where(m => m.ComponentType != MarkComponentType.Final)
                .Sum(m => m.MarksObtained);

            var finalMark = enrollment.Marks
                .FirstOrDefault(m => m.ComponentType == MarkComponentType.Final)?.MarksObtained ?? 0;

            courses.Add(new CourseMarksData
            {
                CourseCode = enrollment.Course.Code,
                CourseName = enrollment.Course.Name,
                AcademicYear = enrollment.Course.Semester.AcademicYear.Name,
                Semester = enrollment.Course.Semester.Name,
                SemesterWork = semesterWork,
                FinalExam = finalMark,
                Total = semesterWork + finalMark
            });
        }

        return new StudentTranscriptData
        {
            StudentId = student.StudentId,
            FullName = student.FullName,
            Stage = student.Stage.Name,
            Email = student.Email,
            Courses = courses.OrderBy(c => c.AcademicYear).ThenBy(c => c.Semester).ToList()
        };
    }
}

public class CourseStatistics
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public int EnrolledStudents { get; set; }
    public int StudentsWithMarks { get; set; }
    public decimal AverageMark { get; set; }
    public decimal MinMark { get; set; }
    public decimal MaxMark { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public decimal PassRate => EnrolledStudents > 0 ? (decimal)PassCount / StudentsWithMarks * 100 : 0;
}

public class StudentTranscriptData
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<CourseMarksData> Courses { get; set; } = new();
    public decimal OverallAverage => Courses.Any() ? Courses.Average(c => c.Total) : 0;
}

public class CourseMarksData
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public decimal SemesterWork { get; set; }
    public decimal FinalExam { get; set; }
    public decimal Total { get; set; }
}
