using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Services;

namespace SIS_Maarif.Controllers;

public class EnrollmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ExcelImportService _excelImportService;
    private readonly ExcelExportService _excelExportService;

    public EnrollmentsController(ApplicationDbContext context, ExcelImportService excelImportService, ExcelExportService excelExportService)
    {
        _context = context;
        _excelImportService = excelImportService;
        _excelExportService = excelExportService;
    }

    // GET: Enrollments
    public async Task<IActionResult> Index(int? courseId, int? studentId)
    {
        var query = _context.Enrollments
            .Include(e => e.Student)
                .ThenInclude(s => s.Stage)
            .Include(e => e.Course)
                .ThenInclude(c => c.Semester)
            .AsQueryable();

        if (courseId.HasValue)
            query = query.Where(e => e.CourseId == courseId.Value);

        if (studentId.HasValue)
            query = query.Where(e => e.StudentId == studentId.Value);

        ViewBag.Courses = new SelectList(
            await _context.Courses.Include(c => c.Semester).ToListAsync(),
            "Id",
            "Name",
            courseId);
        ViewBag.Students = new SelectList(
            await _context.Students.ToListAsync(),
            "Id",
            "StudentId",
            studentId);

        return View(await query.OrderByDescending(e => e.EnrollmentDate).ToListAsync());
    }

    // GET: Enrollments/Create
    public async Task<IActionResult> Create(int? courseId, int? studentId)
    {
        ViewBag.Courses = new SelectList(
            await _context.Courses.Include(c => c.Semester).ToListAsync(),
            "Id",
            "Name",
            courseId);
        ViewBag.Students = new SelectList(
            await _context.Students.ToListAsync(),
            "Id",
            "StudentId",
            studentId);

        var enrollment = new Enrollment();
        if (courseId.HasValue)
            enrollment.CourseId = courseId.Value;
        if (studentId.HasValue)
            enrollment.StudentId = studentId.Value;

        return View(enrollment);
    }

    // POST: Enrollments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("StudentId,CourseId,Notes")] Enrollment enrollment)
    {
        // Remove navigation property validation errors
        ModelState.Remove("Student");
        ModelState.Remove("Course");

        // Check if enrollment already exists
        var existingEnrollment = await _context.Enrollments
            .AnyAsync(e => e.StudentId == enrollment.StudentId && e.CourseId == enrollment.CourseId);

        if (existingEnrollment)
        {
            ModelState.AddModelError("", "This student is already enrolled in this course");
        }

        if (ModelState.IsValid)
        {
            enrollment.EnrollmentDate = DateTime.Now;
            enrollment.IsActive = true;
            _context.Add(enrollment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Courses = new SelectList(
            await _context.Courses.Include(c => c.Semester).ToListAsync(),
            "Id",
            "Name",
            enrollment.CourseId);
        ViewBag.Students = new SelectList(
            await _context.Students.ToListAsync(),
            "Id",
            "StudentId",
            enrollment.StudentId);

        return View(enrollment);
    }

    // GET: Enrollments/BulkEnroll
    public async Task<IActionResult> BulkEnroll()
    {
        ViewBag.Courses = new SelectList(
            await _context.Courses.Include(c => c.Semester).ToListAsync(),
            "Id",
            "Name");
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name");

        return View();
    }

    // POST: Enrollments/BulkEnroll
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkEnroll(int courseId, int stageId)
    {
        var course = await _context.Courses.FindAsync(courseId);
        if (course == null)
        {
            TempData["ErrorMessage"] = "Course not found";
            return RedirectToAction(nameof(Index));
        }

        var students = await _context.Students
            .Where(s => s.StageId == stageId && s.IsActive)
            .ToListAsync();

        int enrolledCount = 0;
        int skippedCount = 0;

        foreach (var student in students)
        {
            var existingEnrollment = await _context.Enrollments
                .AnyAsync(e => e.StudentId == student.Id && e.CourseId == courseId);

            if (!existingEnrollment)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = courseId,
                    EnrollmentDate = DateTime.Now,
                    IsActive = true
                });
                enrolledCount++;
            }
            else
            {
                skippedCount++;
            }
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Bulk enrollment completed: {enrolledCount} students enrolled, {skippedCount} skipped (already enrolled)";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    // GET: Enrollments/Import
    public IActionResult Import()
    {
        return View();
    }

    // POST: Enrollments/Import
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "Please select a file to upload");
            return View();
        }

        try
        {
            using var stream = file.OpenReadStream();
            var result = await _excelImportService.ImportEnrollmentsAsync(stream);

            TempData["SuccessMessage"] = $"Import completed: {result.SuccessCount} enrollments imported successfully";

            if (result.ErrorCount > 0)
            {
                TempData["ErrorMessage"] = $"{result.ErrorCount} errors occurred:<br/>" +
                    string.Join("<br/>", result.Errors.Take(10));
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error importing file: {ex.Message}");
            return View();
        }
    }

    // GET: Enrollments/DownloadTemplate
    public IActionResult DownloadTemplate()
    {
        var fileBytes = _excelExportService.GenerateEnrollmentImportTemplate();
        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "EnrollmentImportTemplate.xlsx");
    }

    // POST: Enrollments/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var enrollment = await _context.Enrollments.FindAsync(id);
        if (enrollment != null)
        {
            _context.Enrollments.Remove(enrollment);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
