using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIS_Maarif.Data;
using SIS_Maarif.Data.Entities;
using SIS_Maarif.Data.Enums;

namespace SIS_Maarif.Controllers;

public class CoursesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CoursesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Courses
    public async Task<IActionResult> Index(int? semesterId, int? stageId)
    {
        var query = _context.Courses
            .Include(c => c.Semester)
                .ThenInclude(s => s.AcademicYear)
            .Include(c => c.Stage)
            .AsQueryable();

        if (semesterId.HasValue)
            query = query.Where(c => c.SemesterId == semesterId.Value);

        if (stageId.HasValue)
            query = query.Where(c => c.StageId == stageId.Value);

        ViewBag.Semesters = new SelectList(await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(), "Id", "Name", semesterId);
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", stageId);

        return View(await query.OrderBy(c => c.Name).ToListAsync());
    }

    // GET: Courses/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses
            .Include(c => c.Semester)
                .ThenInclude(s => s.AcademicYear)
            .Include(c => c.Stage)
            .Include(c => c.MarkComponents.Where(mc => mc.IsEnabled))
            .FirstOrDefaultAsync(m => m.Id == id);

        if (course == null) return NotFound();

        return View(course);
    }

    // GET: Courses/Create
    public async Task<IActionResult> Create()
    {
        ViewBag.Semesters = new SelectList(
            await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(),
            "Id",
            "Name");
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name");
        return View();
    }

    // POST: Courses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Code,SemesterId,StageId,CreditHours,Description")] Course course)
    {
        // Remove navigation property validation errors
        ModelState.Remove("Stage");
        ModelState.Remove("Semester");

        if (ModelState.IsValid)
        {
            course.IsActive = true;
            _context.Add(course);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ConfigureMarks), new { id = course.Id });
        }

        ViewBag.Semesters = new SelectList(
            await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(),
            "Id",
            "Name",
            course.SemesterId);
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", course.StageId);
        return View(course);
    }

    // GET: Courses/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses.FindAsync(id);
        if (course == null) return NotFound();

        ViewBag.Semesters = new SelectList(
            await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(),
            "Id",
            "Name",
            course.SemesterId);
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", course.StageId);
        return View(course);
    }

    // POST: Courses/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Code,SemesterId,StageId,CreditHours,Description,IsActive")] Course course)
    {
        if (id != course.Id) return NotFound();

        // Remove navigation property validation errors
        ModelState.Remove("Stage");
        ModelState.Remove("Semester");

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(course);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseExists(course.Id))
                    return NotFound();
                else
                    throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Semesters = new SelectList(
            await _context.Semesters.Include(s => s.AcademicYear).ToListAsync(),
            "Id",
            "Name",
            course.SemesterId);
        ViewBag.Stages = new SelectList(await _context.Stages.ToListAsync(), "Id", "Name", course.StageId);
        return View(course);
    }

    // GET: Courses/ConfigureMarks/5
    public async Task<IActionResult> ConfigureMarks(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses
            .Include(c => c.MarkComponents)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();

        // Ensure all component types exist (except Final which is always required)
        var allComponentTypes = Enum.GetValues<MarkComponentType>()
            .Where(t => t != MarkComponentType.Final)
            .ToList();

        foreach (var componentType in allComponentTypes)
        {
            if (!course.MarkComponents.Any(mc => mc.ComponentType == componentType))
            {
                course.MarkComponents.Add(new CourseMarkComponent
                {
                    CourseId = course.Id,
                    ComponentType = componentType,
                    MaxMarks = 0,
                    IsEnabled = false,
                    DisplayOrder = (int)componentType
                });
            }
        }

        // Ensure Final exam component exists and is enabled
        if (!course.MarkComponents.Any(mc => mc.ComponentType == MarkComponentType.Final))
        {
            course.MarkComponents.Add(new CourseMarkComponent
            {
                CourseId = course.Id,
                ComponentType = MarkComponentType.Final,
                MaxMarks = 50,
                IsEnabled = true,
                DisplayOrder = 99
            });
        }

        await _context.SaveChangesAsync();

        return View(course);
    }

    // POST: Courses/ConfigureMarks/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfigureMarks(int id, List<CourseMarkComponent> markComponents)
    {
        var course = await _context.Courses
            .Include(c => c.MarkComponents)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();

        // Validate: Semester work components (all except Final) must sum to 50
        var semesterWorkTotal = markComponents
            .Where(mc => mc.ComponentType != MarkComponentType.Final && mc.IsEnabled)
            .Sum(mc => mc.MaxMarks);

        var finalComponent = markComponents.FirstOrDefault(mc => mc.ComponentType == MarkComponentType.Final);

        if (semesterWorkTotal != 50)
        {
            ModelState.AddModelError("", $"Semester work components must total 50 marks. Current total: {semesterWorkTotal}");
        }

        if (finalComponent == null || finalComponent.MaxMarks != 50)
        {
            ModelState.AddModelError("", "Final exam must be 50 marks");
        }

        // Remove navigation property validation errors for each mark component
        for (int i = 0; i < markComponents.Count; i++)
        {
            ModelState.Remove($"markComponents[{i}].Course");
        }

        if (!ModelState.IsValid)
        {
            return View(course);
        }

        // Update components
        foreach (var component in markComponents)
        {
            var existingComponent = course.MarkComponents.FirstOrDefault(mc => mc.ComponentType == component.ComponentType);
            if (existingComponent != null)
            {
                existingComponent.MaxMarks = component.MaxMarks;
                existingComponent.IsEnabled = component.IsEnabled;
                existingComponent.DisplayOrder = component.DisplayOrder;
            }
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Mark components configured successfully!";
        return RedirectToAction(nameof(Details), new { id = course.Id });
    }

    // GET: Courses/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses
            .Include(c => c.Semester)
                .ThenInclude(s => s.AcademicYear)
            .Include(c => c.Stage)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (course == null) return NotFound();

        return View(course);
    }

    // POST: Courses/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course != null)
        {
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CourseExists(int id)
    {
        return _context.Courses.Any(e => e.Id == id);
    }
}
