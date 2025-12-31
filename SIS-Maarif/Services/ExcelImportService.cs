using OfficeOpenXml;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace SIS_Maarif.Services;

/// <summary>
/// Service for importing data from Excel files.
/// Handles student enrollment and marks import with validation.
/// </summary>
public class ExcelImportService
{
    private readonly ApplicationDbContext _context;

    public ExcelImportService(ApplicationDbContext context)
    {
        _context = context;
        // Set EPPlus license context
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    /// <summary>
    /// Imports student enrollments from an Excel file.
    /// Expected columns: StudentID, CourseCode
    /// </summary>
    public async Task<(int SuccessCount, int ErrorCount, List<string> Errors)> ImportEnrollmentsAsync(Stream fileStream)
    {
        var errors = new List<string>();
        int successCount = 0;
        int errorCount = 0;

        using var package = new ExcelPackage(fileStream);
        var worksheet = package.Workbook.Worksheets[0];
        int rowCount = worksheet.Dimension?.Rows ?? 0;

        for (int row = 2; row <= rowCount; row++)
        {
            try
            {
                var studentId = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                var courseCode = worksheet.Cells[row, 2].Value?.ToString()?.Trim();

                if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(courseCode))
                {
                    errors.Add($"Row {row}: Missing StudentID or CourseCode");
                    errorCount++;
                    continue;
                }

                var student = await _context.Students.FirstOrDefaultAsync(s => s.StudentId == studentId);
                if (student == null)
                {
                    errors.Add($"Row {row}: Student {studentId} not found");
                    errorCount++;
                    continue;
                }

                var course = await _context.Courses.FirstOrDefaultAsync(c => c.Code == courseCode);
                if (course == null)
                {
                    errors.Add($"Row {row}: Course {courseCode} not found");
                    errorCount++;
                    continue;
                }

                // Check if enrollment already exists
                var existingEnrollment = await _context.Enrollments
                    .AnyAsync(e => e.StudentId == student.Id && e.CourseId == course.Id);

                if (existingEnrollment)
                {
                    errors.Add($"Row {row}: Student {studentId} already enrolled in {courseCode}");
                    errorCount++;
                    continue;
                }

                var enrollment = new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = course.Id,
                    EnrollmentDate = DateTime.Now,
                    IsActive = true
                };

                _context.Enrollments.Add(enrollment);
                successCount++;
            }
            catch (Exception ex)
            {
                errors.Add($"Row {row}: {ex.Message}");
                errorCount++;
            }
        }

        await _context.SaveChangesAsync();
        return (successCount, errorCount, errors);
    }

    /// <summary>
    /// Imports student marks for a specific course from an Excel file.
    /// The columns are dynamic based on the course's mark components.
    /// Expected columns: StudentID, then one column per enabled mark component
    /// </summary>
    public async Task<(int SuccessCount, int ErrorCount, List<string> Errors)> ImportMarksAsync(int courseId, Stream fileStream)
    {
        var errors = new List<string>();
        int successCount = 0;
        int errorCount = 0;

        // Get course with mark components
        var course = await _context.Courses
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            errors.Add("Course not found");
            return (0, 1, errors);
        }

        var markComponents = course.MarkComponents.OrderBy(mc => mc.DisplayOrder).ToList();

        using var package = new ExcelPackage(fileStream);
        var worksheet = package.Workbook.Worksheets[0];
        int rowCount = worksheet.Dimension?.Rows ?? 0;

        // Validate header row
        for (int i = 0; i < markComponents.Count; i++)
        {
            var expectedHeader = markComponents[i].ComponentType.ToString();
            var actualHeader = worksheet.Cells[1, i + 2].Value?.ToString();
            if (actualHeader != expectedHeader)
            {
                errors.Add($"Column {i + 2} header mismatch. Expected '{expectedHeader}' but found '{actualHeader}'");
                return (0, 1, errors);
            }
        }

        for (int row = 2; row <= rowCount; row++)
        {
            try
            {
                var studentId = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                if (string.IsNullOrEmpty(studentId))
                {
                    errors.Add($"Row {row}: Missing StudentID");
                    errorCount++;
                    continue;
                }

                var student = await _context.Students.FirstOrDefaultAsync(s => s.StudentId == studentId);
                if (student == null)
                {
                    errors.Add($"Row {row}: Student {studentId} not found");
                    errorCount++;
                    continue;
                }

                var enrollment = await _context.Enrollments
                    .Include(e => e.Marks)
                    .FirstOrDefaultAsync(e => e.StudentId == student.Id && e.CourseId == courseId);

                if (enrollment == null)
                {
                    errors.Add($"Row {row}: Student {studentId} is not enrolled in this course");
                    errorCount++;
                    continue;
                }

                // Import marks for each component
                for (int i = 0; i < markComponents.Count; i++)
                {
                    var component = markComponents[i];
                    var cellValue = worksheet.Cells[row, i + 2].Value?.ToString();

                    if (string.IsNullOrEmpty(cellValue))
                        continue;

                    if (!decimal.TryParse(cellValue, out decimal marksObtained))
                    {
                        errors.Add($"Row {row}, Column {component.ComponentType}: Invalid number '{cellValue}'");
                        errorCount++;
                        continue;
                    }

                    if (marksObtained < 0 || marksObtained > component.MaxMarks)
                    {
                        errors.Add($"Row {row}, Column {component.ComponentType}: Marks {marksObtained} exceeds maximum {component.MaxMarks}");
                        errorCount++;
                        continue;
                    }

                    // Check if mark already exists
                    var existingMark = enrollment.Marks.FirstOrDefault(m => m.ComponentType == component.ComponentType);
                    if (existingMark != null)
                    {
                        existingMark.MarksObtained = marksObtained;
                        existingMark.EntryDate = DateTime.Now;
                    }
                    else
                    {
                        var mark = new StudentMark
                        {
                            EnrollmentId = enrollment.Id,
                            ComponentType = component.ComponentType,
                            MarksObtained = marksObtained,
                            EntryDate = DateTime.Now
                        };
                        _context.StudentMarks.Add(mark);
                    }
                }

                successCount++;
            }
            catch (Exception ex)
            {
                errors.Add($"Row {row}: {ex.Message}");
                errorCount++;
            }
        }

        await _context.SaveChangesAsync();
        return (successCount, errorCount, errors);
    }

    /// <summary>
    /// Imports students from an Excel file.
    /// Expected columns: StudentID, FullName, Email, PhoneNumber, StageNumber
    /// </summary>
    public async Task<(int SuccessCount, int ErrorCount, List<string> Errors)> ImportStudentsAsync(Stream fileStream)
    {
        var errors = new List<string>();
        int successCount = 0;
        int errorCount = 0;

        using var package = new ExcelPackage(fileStream);
        var worksheet = package.Workbook.Worksheets[0];
        int rowCount = worksheet.Dimension?.Rows ?? 0;

        for (int row = 2; row <= rowCount; row++)
        {
            try
            {
                var studentId = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                var fullName = worksheet.Cells[row, 2].Value?.ToString()?.Trim();
                var email = worksheet.Cells[row, 3].Value?.ToString()?.Trim();
                var phoneNumber = worksheet.Cells[row, 4].Value?.ToString()?.Trim();
                var stageNumberStr = worksheet.Cells[row, 5].Value?.ToString()?.Trim();

                if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(stageNumberStr))
                {
                    errors.Add($"Row {row}: Missing required fields (StudentID, FullName, or StageNumber)");
                    errorCount++;
                    continue;
                }

                if (!int.TryParse(stageNumberStr, out int stageNumber))
                {
                    errors.Add($"Row {row}: Invalid stage number '{stageNumberStr}'");
                    errorCount++;
                    continue;
                }

                var stage = await _context.Stages.FirstOrDefaultAsync(s => s.StageNumber == stageNumber);
                if (stage == null)
                {
                    errors.Add($"Row {row}: Stage {stageNumber} not found");
                    errorCount++;
                    continue;
                }

                // Check if student already exists
                var existingStudent = await _context.Students.FirstOrDefaultAsync(s => s.StudentId == studentId);
                if (existingStudent != null)
                {
                    errors.Add($"Row {row}: Student {studentId} already exists");
                    errorCount++;
                    continue;
                }

                var student = new Student
                {
                    StudentId = studentId,
                    FullName = fullName,
                    Email = email,
                    PhoneNumber = phoneNumber,
                    StageId = stage.Id,
                    EnrollmentDate = DateTime.Now,
                    IsActive = true
                };

                _context.Students.Add(student);
                successCount++;
            }
            catch (Exception ex)
            {
                errors.Add($"Row {row}: {ex.Message}");
                errorCount++;
            }
        }

        await _context.SaveChangesAsync();
        return (successCount, errorCount, errors);
    }
}
