using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Data.Enums;
using SIS_Maarif.Services;

namespace SIS_Maarif.Controllers;

public class MarksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ExcelImportService _excelImportService;
    private readonly ExcelExportService _excelExportService;

    public MarksController(ApplicationDbContext context, ExcelImportService excelImportService, ExcelExportService excelExportService)
    {
        _context = context;
        _excelImportService = excelImportService;
        _excelExportService = excelExportService;
    }

    // GET: Marks
    public async Task<IActionResult> Index(int? courseId)
    {
        ViewBag.Courses = new SelectList(
            await _context.Courses
                .Include(c => c.Semester)
                .Include(c => c.Stage)
                .ToListAsync(),
            "Id",
            "Name",
            courseId);

        if (!courseId.HasValue)
            return View(new List<Enrollment>());

        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
                .ThenInclude(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .Include(e => e.Marks)
            .Where(e => e.CourseId == courseId.Value && e.IsActive)
            .OrderBy(e => e.Student.StudentId)
            .ToListAsync();

        ViewBag.SelectedCourseId = courseId.Value;

        if (enrollments.Any())
        {
            var markComponents = enrollments.First().Course.MarkComponents
                .OrderBy(mc => mc.DisplayOrder)
                .ToList();
            ViewBag.MarkComponents = markComponents;
        }

        return View(enrollments);
    }

    // GET: Marks/Edit
    public async Task<IActionResult> Edit(int courseId)
    {
        var course = await _context.Courses
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null) return NotFound();

        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Marks)
            .Where(e => e.CourseId == courseId && e.IsActive)
            .OrderBy(e => e.Student.StudentId)
            .ToListAsync();

        ViewBag.Course = course;
        ViewBag.MarkComponents = course.MarkComponents.OrderBy(mc => mc.DisplayOrder).ToList();

        return View(enrollments);
    }

    // POST: Marks/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int courseId, Dictionary<string, string> marks)
    {
        var course = await _context.Courses
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null) return NotFound();

        var enrollments = await _context.Enrollments
            .Include(e => e.Marks)
            .Where(e => e.CourseId == courseId && e.IsActive)
            .ToListAsync();

        try
        {
            foreach (var kvp in marks)
            {
                // Key format: "enrollmentId_componentType"
                var parts = kvp.Key.Split('_');
                if (parts.Length != 2) continue;

                if (!int.TryParse(parts[0], out int enrollmentId)) continue;
                if (!Enum.TryParse<MarkComponentType>(parts[1], out var componentType)) continue;

                var enrollment = enrollments.FirstOrDefault(e => e.Id == enrollmentId);
                if (enrollment == null) continue;

                var component = course.MarkComponents.FirstOrDefault(mc => mc.ComponentType == componentType);
                if (component == null) continue;

                if (string.IsNullOrWhiteSpace(kvp.Value))
                {
                    // Remove mark if exists
                    var existingMark = enrollment.Marks.FirstOrDefault(m => m.ComponentType == componentType);
                    if (existingMark != null)
                        _context.StudentMarks.Remove(existingMark);
                    continue;
                }

                if (!decimal.TryParse(kvp.Value, out decimal marksObtained))
                {
                    ModelState.AddModelError("", $"Invalid mark value: {kvp.Value}");
                    continue;
                }

                if (marksObtained < 0 || marksObtained > component.MaxMarks)
                {
                    ModelState.AddModelError("", $"Mark {marksObtained} exceeds maximum {component.MaxMarks} for {componentType}");
                    continue;
                }

                var mark = enrollment.Marks.FirstOrDefault(m => m.ComponentType == componentType);
                if (mark != null)
                {
                    mark.MarksObtained = marksObtained;
                    mark.EntryDate = DateTime.Now;
                }
                else
                {
                    _context.StudentMarks.Add(new StudentMark
                    {
                        EnrollmentId = enrollmentId,
                        ComponentType = componentType,
                        MarksObtained = marksObtained,
                        EntryDate = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Marks saved successfully!";
            return RedirectToAction(nameof(Index), new { courseId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error saving marks: {ex.Message}");
            ViewBag.Course = course;
            ViewBag.MarkComponents = course.MarkComponents.OrderBy(mc => mc.DisplayOrder).ToList();

            var reloadedEnrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Marks)
                .Where(e => e.CourseId == courseId && e.IsActive)
                .OrderBy(e => e.Student.StudentId)
                .ToListAsync();

            return View(reloadedEnrollments);
        }
    }

    // GET: Marks/Import
    public async Task<IActionResult> Import(int? courseId)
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

        return View();
    }

    // POST: Marks/Import
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(int courseId, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "Please select a file to upload");
            ViewBag.Courses = new SelectList(
                await _context.Courses.Include(c => c.Semester).ToListAsync(),
                "Id",
                "Name",
                courseId);
            return View();
        }

        try
        {
            using var stream = file.OpenReadStream();
            var result = await _excelImportService.ImportMarksAsync(courseId, stream);

            TempData["SuccessMessage"] = $"Import completed: {result.SuccessCount} student marks imported successfully";

            if (result.ErrorCount > 0)
            {
                TempData["ErrorMessage"] = $"{result.ErrorCount} errors occurred:<br/>" +
                    string.Join("<br/>", result.Errors.Take(10));
            }

            return RedirectToAction(nameof(Index), new { courseId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error importing file: {ex.Message}");
            ViewBag.Courses = new SelectList(
                await _context.Courses.Include(c => c.Semester).ToListAsync(),
                "Id",
                "Name",
                courseId);
            return View();
        }
    }

    // GET: Marks/DownloadTemplate
    public async Task<IActionResult> DownloadTemplate(int courseId)
    {
        try
        {
            var fileBytes = await _excelExportService.GenerateMarkImportTemplateAsync(courseId);
            var course = await _context.Courses.FindAsync(courseId);
            var fileName = $"{course?.Code}_MarksTemplate.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error generating template: {ex.Message}";
            return RedirectToAction(nameof(Import));
        }
    }

    // GET: Marks/ExportGradeSheet
    public async Task<IActionResult> ExportGradeSheet(int courseId)
    {
        try
        {
            var fileBytes = await _excelExportService.ExportCourseGradeSheetAsync(courseId);
            var course = await _context.Courses.FindAsync(courseId);
            var fileName = $"{course?.Code}_GradeSheet_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error exporting grade sheet: {ex.Message}";
            return RedirectToAction(nameof(Index), new { courseId });
        }
    }
}
