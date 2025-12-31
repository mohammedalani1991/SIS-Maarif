using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Services;

namespace SIS_Maarif.Controllers;

public class StudentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ExcelImportService _excelImportService;
    private readonly ExcelExportService _excelExportService;

    public StudentsController(ApplicationDbContext context, ExcelImportService excelImportService, ExcelExportService excelExportService)
    {
        _context = context;
        _excelImportService = excelImportService;
        _excelExportService = excelExportService;
    }

    // GET: Students
    public async Task<IActionResult> Index(int? stageId, string searchTerm)
    {
        var query = _context.Students.Include(s => s.Stage).AsQueryable();

        if (stageId.HasValue)
            query = query.Where(s => s.StageId == stageId.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(s =>
                s.StudentId.Contains(searchTerm) ||
                s.FullName.Contains(searchTerm) ||
                (s.Email != null && s.Email.Contains(searchTerm)));
        }

        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", stageId);
        ViewBag.SearchTerm = searchTerm;

        return View(await query.OrderBy(s => s.StudentId).ToListAsync());
    }

    // GET: Students/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var student = await _context.Students
            .Include(s => s.Stage)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (student == null) return NotFound();

        return View(student);
    }

    // GET: Students/Create
    public async Task<IActionResult> Create()
    {
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name");
        return View();
    }

    // POST: Students/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("StudentId,FullName,Email,PhoneNumber,DateOfBirth,StageId,Notes")] Student student)
    {
        // Remove navigation property validation errors
        ModelState.Remove("Stage");

        if (ModelState.IsValid)
        {
            student.EnrollmentDate = DateTime.Now;
            student.IsActive = true;
            _context.Add(student);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", student.StageId);
        return View(student);
    }

    // GET: Students/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var student = await _context.Students.FindAsync(id);
        if (student == null) return NotFound();

        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", student.StageId);
        return View(student);
    }

    // POST: Students/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,StudentId,FullName,Email,PhoneNumber,DateOfBirth,StageId,EnrollmentDate,IsActive,Notes")] Student student)
    {
        if (id != student.Id) return NotFound();

        // Remove navigation property validation errors
        ModelState.Remove("Stage");

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(student);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!StudentExists(student.Id))
                    return NotFound();
                else
                    throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", student.StageId);
        return View(student);
    }

    // GET: Students/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var student = await _context.Students
            .Include(s => s.Stage)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (student == null) return NotFound();

        return View(student);
    }

    // POST: Students/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student != null)
        {
            _context.Students.Remove(student);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Students/Import
    public IActionResult Import()
    {
        return View();
    }

    // POST: Students/Import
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
            var result = await _excelImportService.ImportStudentsAsync(stream);

            TempData["SuccessMessage"] = $"Import completed: {result.SuccessCount} students imported successfully";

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

    // GET: Students/DownloadTemplate
    public IActionResult DownloadTemplate()
    {
        var fileBytes = _excelExportService.GenerateStudentImportTemplate();
        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "StudentImportTemplate.xlsx");
    }

    private bool StudentExists(int id)
    {
        return _context.Students.Any(e => e.Id == id);
    }
}
