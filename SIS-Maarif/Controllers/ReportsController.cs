using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Services;

namespace SIS_Maarif.Controllers;

public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ReportService _reportService;
    private readonly ExcelExportService _excelExportService;

    public ReportsController(ApplicationDbContext context, ReportService reportService, ExcelExportService excelExportService)
    {
        _context = context;
        _reportService = reportService;
        _excelExportService = excelExportService;
    }

    // GET: Reports
    public IActionResult Index()
    {
        return View();
    }

    // GET: Reports/StudentTranscript
    public async Task<IActionResult> StudentTranscript(int? studentId)
    {
        ViewBag.Students = new SelectList(
            await _context.Students.OrderBy(s => s.StudentId).ToListAsync(),
            "Id",
            "StudentId",
            studentId);

        if (!studentId.HasValue)
            return View();

        var transcriptData = await _reportService.GetStudentTranscriptDataAsync(studentId.Value);

        if (transcriptData == null)
        {
            TempData["ErrorMessage"] = "Student not found";
            return View();
        }

        return View(transcriptData);
    }

    // GET: Reports/ExportStudentTranscript
    public async Task<IActionResult> ExportStudentTranscript(int studentId)
    {
        try
        {
            var fileBytes = await _excelExportService.ExportStudentTranscriptAsync(studentId);
            var student = await _context.Students.FindAsync(studentId);
            var fileName = $"Transcript_{student?.StudentId}_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error exporting transcript: {ex.Message}";
            return RedirectToAction(nameof(StudentTranscript));
        }
    }

    // GET: Reports/StageStatistics
    public async Task<IActionResult> StageStatistics(int? stageId, int? semesterId)
    {
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", stageId);
        ViewBag.Semesters = new SelectList(
            await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(),
            "Id",
            "Name",
            semesterId);

        if (!stageId.HasValue)
            return View(new List<CourseStatistics>());

        var statistics = await _reportService.GetStageStatisticsAsync(stageId.Value, semesterId);

        return View(statistics);
    }

    // GET: Reports/CourseGradeSheet
    public async Task<IActionResult> CourseGradeSheet(int? courseId)
    {
        ViewBag.Courses = new SelectList(
            await _context.Courses
                .Include(c => c.Semester)
                .Include(c => c.Stage)
                .Where(c => c.IsActive)
                .ToListAsync(),
            "Id",
            "Name",
            courseId);

        if (!courseId.HasValue)
            return View();

        var course = await _context.Courses
            .Include(c => c.Semester)
                .ThenInclude(s => s.AcademicYear)
            .Include(c => c.Stage)
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Marks)
            .FirstOrDefaultAsync(c => c.Id == courseId.Value);

        if (course == null)
        {
            TempData["ErrorMessage"] = "Course not found";
            return View();
        }

        return View(course);
    }
}
