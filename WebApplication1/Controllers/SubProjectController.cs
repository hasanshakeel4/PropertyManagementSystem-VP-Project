using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class SubProjectController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubProjectController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(List));
        }

        public IActionResult List()
        {
            var subProjects = _context.SubProjects
                .Include(sp => sp.Project)
                .OrderBy(sp => sp.Project.ProjectName)
                .ThenBy(sp => sp.SubProjectName)
                .ToList();
            return View(subProjects);
        }

        public IActionResult Create()
        {
            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(SubProject subProject)
        {
            if (ModelState.IsValid)
            {
                bool nameExists = _context.SubProjects
                    .Any(sp => sp.ProjectId == subProject.ProjectId
                            && sp.SubProjectName.ToLower() == subProject.SubProjectName.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("SubProjectName", "A sub project with this name already exists under the selected project.");
                    ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
                    return View(subProject);
                }

                subProject.SubProjectName = subProject.SubProjectName.Trim();
                _context.SubProjects.Add(subProject);
                _context.SaveChanges();
                return RedirectToAction(nameof(List));
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            return View(subProject);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var subProject = _context.SubProjects.Find(id);
            if (subProject == null)
            {
                return NotFound();
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            return View(subProject);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, SubProject subProject)
        {
            if (id != subProject.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                bool nameExists = _context.SubProjects
                    .Any(sp => sp.Id != subProject.Id
                            && sp.ProjectId == subProject.ProjectId
                            && sp.SubProjectName.ToLower() == subProject.SubProjectName.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("SubProjectName", "A sub project with this name already exists under the selected project.");
                    ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
                    return View(subProject);
                }

                subProject.SubProjectName = subProject.SubProjectName.Trim();

                try
                {
                    _context.Update(subProject);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SubProjectExists(subProject.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(List));
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            return View(subProject);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var subProject = _context.SubProjects
                .Include(sp => sp.Project)
                .FirstOrDefault(sp => sp.Id == id);

            if (subProject == null)
            {
                return NotFound();
            }

            return View(subProject);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var subProject = _context.SubProjects.Find(id);
            if (subProject == null)
                return RedirectToAction(nameof(List));

            var blockers = new List<string>();

            int scheduleCount = _context.PaymentSchedules.Count(s => s.SubProjectId == id);
            if (scheduleCount > 0) blockers.Add($"{scheduleCount} payment schedule(s)");

            int customerCount = _context.Customers.Count(c => c.SubProject == subProject.SubProjectName);
            if (customerCount > 0) blockers.Add($"{customerCount} customer(s)");

            if (blockers.Count > 0)
            {
                TempData["SubProjectError"] =
                    $"\"{subProject.SubProjectName}\" can't be deleted because it is still used by " +
                    string.Join(", ", blockers) +
                    ". Remove or reassign those first, then delete the sub project.";
                return RedirectToAction(nameof(List));
            }

            try
            {
                // Detach from properties that point at it so they aren't orphaned.
                var linkedProperties = _context.Properties.Where(p => p.SubProjectId == id).ToList();
                foreach (var property in linkedProperties)
                    property.SubProjectId = null;

                _context.SubProjects.Remove(subProject);
                _context.SaveChanges();
                TempData["SubProjectMessage"] = $"Sub project \"{subProject.SubProjectName}\" was deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["SubProjectError"] = $"\"{subProject.SubProjectName}\" couldn't be deleted because other records still depend on it.";
            }

            return RedirectToAction(nameof(List));
        }

        // AJAX endpoint: returns sub-projects for a given project, used by the Customer form
        [HttpGet]
        public JsonResult GetByProject(int projectId)
        {
            var subProjects = _context.SubProjects
                .Where(sp => sp.ProjectId == projectId)
                .OrderBy(sp => sp.SubProjectName)
                .Select(sp => new { sp.Id, sp.SubProjectName })
                .ToList();

            return Json(subProjects);
        }

        private bool SubProjectExists(int id)
        {
            return _context.SubProjects.Any(sp => sp.Id == id);
        }
    }
}