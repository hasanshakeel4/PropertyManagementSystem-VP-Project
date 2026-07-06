using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class DealerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DealerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(List));
        }

        public IActionResult List()
        {
            var dealers = _context.Dealers
                .OrderBy(d => d.Name)
                .ToList();
            return View(dealers);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Dealer dealer)
        {
            if (ModelState.IsValid)
            {
                bool nameExists = _context.Dealers
                    .Any(d => d.Name.ToLower() == dealer.Name.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("Name", "A dealer with this name already exists.");
                    return View(dealer);
                }

                dealer.Name = dealer.Name.Trim();
                _context.Dealers.Add(dealer);
                _context.SaveChanges();
                return RedirectToAction(nameof(List));
            }
            return View(dealer);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null) return NotFound();

            var dealer = _context.Dealers.Find(id);
            if (dealer == null) return NotFound();

            return View(dealer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Dealer dealer)
        {
            if (id != dealer.Id) return NotFound();

            if (ModelState.IsValid)
            {
                bool nameExists = _context.Dealers
                    .Any(d => d.Id != dealer.Id && d.Name.ToLower() == dealer.Name.Trim().ToLower());

                if (nameExists)
                {
                    ModelState.AddModelError("Name", "A dealer with this name already exists.");
                    return View(dealer);
                }

                dealer.Name = dealer.Name.Trim();

                try
                {
                    _context.Update(dealer);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DealerExists(dealer.Id)) return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(List));
            }
            return View(dealer);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null) return NotFound();

            var dealer = _context.Dealers.FirstOrDefault(d => d.Id == id);
            if (dealer == null) return NotFound();

            return View(dealer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var dealer = _context.Dealers.Find(id);
            if (dealer != null)
            {
                _context.Dealers.Remove(dealer);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(List));
        }

        private bool DealerExists(int id)
        {
            return _context.Dealers.Any(d => d.Id == id);
        }
    }
}