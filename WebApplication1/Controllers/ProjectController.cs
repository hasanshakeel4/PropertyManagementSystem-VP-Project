using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class ProjectController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProjectController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var Projects = _context.Projects.ToList();
            return View("List", Projects);  // ← change this
        }

        public IActionResult List()
        {
            var Projects = _context.Projects
                    //project.tolist
                .ToList();
            return View(Projects);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Project project)
        {
            if (ModelState.IsValid)
            {
                bool nameExists = _context.Projects
                    .Any(p => p.ProjectName.ToLower() == project.ProjectName.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("ProjectName", "A project with this name already exists.");
                    return View(project);
                }

                project.ProjectName = project.ProjectName.Trim();
                _context.Projects.Add(project);
                _context.SaveChanges();
                return RedirectToAction(nameof(List));
            }
            return View(project);
        }
        public IActionResult Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var project = _context.Projects.Find(id);  //
            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Project project)
        {
            if (id != project.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                bool nameExists = _context.Projects
                    .Any(p => p.Id != project.Id && p.ProjectName.ToLower() == project.ProjectName.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("ProjectName", "A project with this name already exists.");
                    return View(project);
                }

                project.ProjectName = project.ProjectName.Trim();

                try
                {
                    _context.Update(project);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!projectExists(project.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(List));
            }

            return View(project);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var project = _context.Projects
                .FirstOrDefault(c => c.Id == id);

            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var project = _context.Projects.Find(id);
            if (project == null)
                return RedirectToAction(nameof(List));

            var blockers = new List<string>();

            int subProjectCount = _context.SubProjects.Count(sp => sp.ProjectId == id);
            if (subProjectCount > 0) blockers.Add($"{subProjectCount} sub project(s)");

            int propertyCount = _context.Properties.Count(p => p.ProjectId == id);
            if (propertyCount > 0) blockers.Add($"{propertyCount} property/properties");

            int scheduleCount = _context.PaymentSchedules.Count(s => s.ProjectId == id);
            if (scheduleCount > 0) blockers.Add($"{scheduleCount} payment schedule(s)");

            int customerCount = _context.Customers.Count(c => c.Project == project.ProjectName);
            if (customerCount > 0) blockers.Add($"{customerCount} customer(s)");

            if (blockers.Count > 0)
            {
                TempData["ProjectError"] =
                    $"\"{project.ProjectName}\" can't be deleted because it is still used by " +
                    string.Join(", ", blockers) +
                    ". Remove or reassign those first, then delete the project.";
                return RedirectToAction(nameof(List));
            }

            try
            {
                _context.Projects.Remove(project);
                _context.SaveChanges();
                TempData["ProjectMessage"] = $"Project \"{project.ProjectName}\" was deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["ProjectError"] = $"\"{project.ProjectName}\" couldn't be deleted because other records still depend on it.";
            }

            return RedirectToAction(nameof(List));
        }

        private bool projectExists(int id)
        {
            return _context.Projects.Any(c => c.Id == id);
        }
    }
}
