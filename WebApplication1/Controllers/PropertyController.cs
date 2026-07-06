using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class PropertyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PropertyController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(List));
        }

        public IActionResult List()
        {
            var properties = _context.Properties
                .Include(p => p.Project)
                .Include(p => p.SubProject)
                .OrderByDescending(p => p.CreatedAt)
                .ToList();
            return View(properties);
        }

        public IActionResult Create()
        {
            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.Dealers = _context.Dealers
                .OrderBy(d => d.Name == "Bahria Town" ? 0 : 1)
                .ThenBy(d => d.Name)
                .ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Property property)
        {
            if (ModelState.IsValid)
            {
                _context.Properties.Add(property);
                _context.SaveChanges();
                return RedirectToAction(nameof(List));
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.Dealers = _context.Dealers
                .OrderBy(d => d.Name == "Bahria Town" ? 0 : 1)
                .ThenBy(d => d.Name)
                .ToList();
            return View(property);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var property = _context.Properties.Find(id);
            if (property == null)
            {
                return NotFound();
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.Dealers = _context.Dealers
                .OrderBy(d => d.Name == "Bahria Town" ? 0 : 1)
                .ThenBy(d => d.Name)
                .ToList();
            return View(property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Property property)
        {
            if (id != property.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(property);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PropertyExists(property.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(List));
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.Dealers = _context.Dealers
                .OrderBy(d => d.Name == "Bahria Town" ? 0 : 1)
                .ThenBy(d => d.Name)
                .ToList();
            return View(property);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var property = _context.Properties
                .Include(p => p.Project)
                .FirstOrDefault(p => p.Id == id);

            if (property == null)
            {
                return NotFound();
            }

            return View(property);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var property = _context.Properties.Find(id);
            if (property != null)
            {
                _context.Properties.Remove(property);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(List));
        }

        private bool PropertyExists(int id)
        {
            return _context.Properties.Any(p => p.Id == id);
        }
    }
}