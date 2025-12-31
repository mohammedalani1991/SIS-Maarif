using OfficeOpenXml;
using OfficeOpenXml.Style;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Data.Enums;
using Microsoft.EntityFrameworkCore;
using System.Drawing;

namespace SIS_Maarif.Services;

/// <summary>
/// Service for exporting data to Excel files.
/// Generates course-specific templates and reports.
/// </summary>
public class ExcelExportService
{
    private readonly ApplicationDbContext _context;

    public ExcelExportService(ApplicationDbContext context)
    {
        _context = context;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    /// <summary>
    /// Generates a course-specific Excel template for mark import.
    /// The template includes only the enabled mark components for the course.
    /// </summary>
    public async Task<byte[]> GenerateMarkImportTemplateAsync(int courseId)
    {
        var course = await _context.Courses
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
            throw new InvalidOperationException("Course not found");

        var markComponents = course.MarkComponents.OrderBy(mc => mc.DisplayOrder).ToList();

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Marks");

        // Header row
        worksheet.Cells[1, 1].Value = "StudentID";
        int col = 2;
        foreach (var component in markComponents)
        {
            worksheet.Cells[1, col].Value = component.ComponentType.ToString();
            worksheet.Cells[2, col].Value = $"(Max: {component.MaxMarks})";
            col++;
        }

        // Style header
        using (var range = worksheet.Cells[1, 1, 1, col - 1])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        }

        // Add enrolled students
        int row = 3;
        foreach (var enrollment in course.Enrollments.Where(e => e.IsActive))
        {
            worksheet.Cells[row, 1].Value = enrollment.Student.StudentId;
            row++;
        }

        worksheet.Cells.AutoFitColumns();
        return package.GetAsByteArray();
    }

    /// <summary>
    /// Exports a course grade sheet with all students and their marks.
    /// </summary>
    public async Task<byte[]> ExportCourseGradeSheetAsync(int courseId)
    {
        var course = await _context.Courses
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .Include(c => c.Semester)
                .ThenInclude(s => s.AcademicYear)
            .Include(c => c.Stage)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Marks)
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
            throw new InvalidOperationException("Course not found");

        var markComponents = course.MarkComponents.OrderBy(mc => mc.DisplayOrder).ToList();

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Grade Sheet");

        // Title
        worksheet.Cells[1, 1].Value = "Course Grade Sheet";
        worksheet.Cells[1, 1, 1, 5].Merge = true;
        worksheet.Cells[1, 1].Style.Font.Size = 16;
        worksheet.Cells[1, 1].Style.Font.Bold = true;
        worksheet.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Course info
        worksheet.Cells[2, 1].Value = $"Course: {course.Name} ({course.Code})";
        worksheet.Cells[3, 1].Value = $"Academic Year: {course.Semester.AcademicYear.Name}";
        worksheet.Cells[4, 1].Value = $"Semester: {course.Semester.Name}";
        worksheet.Cells[5, 1].Value = $"Stage: {course.Stage.Name}";

        // Headers
        int headerRow = 7;
        worksheet.Cells[headerRow, 1].Value = "Student ID";
        worksheet.Cells[headerRow, 2].Value = "Student Name";
        int col = 3;

        foreach (var component in markComponents)
        {
            worksheet.Cells[headerRow, col].Value = component.ComponentType.ToString();
            worksheet.Cells[headerRow + 1, col].Value = $"/{component.MaxMarks}";
            col++;
        }

        worksheet.Cells[headerRow, col].Value = "Semester Work";
        worksheet.Cells[headerRow + 1, col].Value = "/50";
        col++;

        worksheet.Cells[headerRow, col].Value = "Total";
        worksheet.Cells[headerRow + 1, col].Value = "/100";

        // Style headers
        using (var range = worksheet.Cells[headerRow, 1, headerRow + 1, col])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.Border.BorderAround(ExcelBorderStyle.Thick);
        }

        // Data rows
        int dataRow = headerRow + 2;
        foreach (var enrollment in course.Enrollments.Where(e => e.IsActive).OrderBy(e => e.Student.StudentId))
        {
            worksheet.Cells[dataRow, 1].Value = enrollment.Student.StudentId;
            worksheet.Cells[dataRow, 2].Value = enrollment.Student.FullName;

            col = 3;
            decimal semesterWork = 0;
            decimal finalMark = 0;

            foreach (var component in markComponents)
            {
                var mark = enrollment.Marks.FirstOrDefault(m => m.ComponentType == component.ComponentType);
                if (mark != null)
                {
                    worksheet.Cells[dataRow, col].Value = mark.MarksObtained;

                    if (component.ComponentType == MarkComponentType.Final)
                        finalMark = mark.MarksObtained;
                    else
                        semesterWork += mark.MarksObtained;
                }
                else
                {
                    worksheet.Cells[dataRow, col].Value = "-";
                }
                col++;
            }

            worksheet.Cells[dataRow, col].Value = semesterWork;
            col++;
            worksheet.Cells[dataRow, col].Value = semesterWork + finalMark;

            dataRow++;
        }

        worksheet.Cells.AutoFitColumns();
        return package.GetAsByteArray();
    }

    /// <summary>
    /// Exports a student transcript with all courses and marks.
    /// </summary>
    public async Task<byte[]> ExportStudentTranscriptAsync(int studentId)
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
            throw new InvalidOperationException("Student not found");

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Transcript");

        // Title
        worksheet.Cells[1, 1].Value = "Student Transcript";
        worksheet.Cells[1, 1, 1, 6].Merge = true;
        worksheet.Cells[1, 1].Style.Font.Size = 16;
        worksheet.Cells[1, 1].Style.Font.Bold = true;
        worksheet.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Student info
        worksheet.Cells[3, 1].Value = "Student ID:";
        worksheet.Cells[3, 2].Value = student.StudentId;
        worksheet.Cells[4, 1].Value = "Full Name:";
        worksheet.Cells[4, 2].Value = student.FullName;
        worksheet.Cells[5, 1].Value = "Stage:";
        worksheet.Cells[5, 2].Value = student.Stage.Name;

        // Headers
        int headerRow = 7;
        worksheet.Cells[headerRow, 1].Value = "Course Code";
        worksheet.Cells[headerRow, 2].Value = "Course Name";
        worksheet.Cells[headerRow, 3].Value = "Academic Year";
        worksheet.Cells[headerRow, 4].Value = "Semester";
        worksheet.Cells[headerRow, 5].Value = "Semester Work";
        worksheet.Cells[headerRow, 6].Value = "Final Exam";
        worksheet.Cells[headerRow, 7].Value = "Total";

        using (var range = worksheet.Cells[headerRow, 1, headerRow, 7])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        }

        // Data rows
        int row = headerRow + 1;
        foreach (var enrollment in student.Enrollments.Where(e => e.IsActive).OrderBy(e => e.Course.Semester.StartDate))
        {
            worksheet.Cells[row, 1].Value = enrollment.Course.Code;
            worksheet.Cells[row, 2].Value = enrollment.Course.Name;
            worksheet.Cells[row, 3].Value = enrollment.Course.Semester.AcademicYear.Name;
            worksheet.Cells[row, 4].Value = enrollment.Course.Semester.Name;

            var semesterWorkMarks = enrollment.Marks.Where(m => m.ComponentType != MarkComponentType.Final).Sum(m => m.MarksObtained);
            var finalMark = enrollment.Marks.FirstOrDefault(m => m.ComponentType == MarkComponentType.Final)?.MarksObtained ?? 0;

            worksheet.Cells[row, 5].Value = semesterWorkMarks;
            worksheet.Cells[row, 6].Value = finalMark;
            worksheet.Cells[row, 7].Value = semesterWorkMarks + finalMark;

            row++;
        }

        worksheet.Cells.AutoFitColumns();
        return package.GetAsByteArray();
    }

    /// <summary>
    /// Generates an empty template for student import.
    /// </summary>
    public byte[] GenerateStudentImportTemplate()
    {
        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Students");

        // Headers
        worksheet.Cells[1, 1].Value = "StudentID";
        worksheet.Cells[1, 2].Value = "FullName";
        worksheet.Cells[1, 3].Value = "Email";
        worksheet.Cells[1, 4].Value = "PhoneNumber";
        worksheet.Cells[1, 5].Value = "StageNumber";

        // Example row
        worksheet.Cells[2, 1].Value = "12345";
        worksheet.Cells[2, 2].Value = "John Doe";
        worksheet.Cells[2, 3].Value = "john@example.com";
        worksheet.Cells[2, 4].Value = "07701234567";
        worksheet.Cells[2, 5].Value = "1";

        // Style header
        using (var range = worksheet.Cells[1, 1, 1, 5])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        }

        worksheet.Cells.AutoFitColumns();
        return package.GetAsByteArray();
    }

    /// <summary>
    /// Generates an empty template for enrollment import.
    /// </summary>
    public byte[] GenerateEnrollmentImportTemplate()
    {
        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Enrollments");

        // Headers
        worksheet.Cells[1, 1].Value = "StudentID";
        worksheet.Cells[1, 2].Value = "CourseCode";

        // Example row
        worksheet.Cells[2, 1].Value = "12345";
        worksheet.Cells[2, 2].Value = "CS101";

        // Style header
        using (var range = worksheet.Cells[1, 1, 1, 2])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        }

        worksheet.Cells.AutoFitColumns();
        return package.GetAsByteArray();
    }
}
