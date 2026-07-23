using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class TransferPlanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TransferPlanController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(List));
        }

        public IActionResult List()
        {
            var plans = _context.TransferPaymentPlans
                .OrderBy(p => p.TransferType)
                .ToList();

            return View(plans);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(TransferPaymentPlan plan)
        {
            bool alreadyExists = _context.TransferPaymentPlans
                .Any(p => p.TransferType.ToLower() == plan.TransferType.ToLower());

            if (alreadyExists)
            {
                ModelState.AddModelError("", "A transfer type with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                _context.TransferPaymentPlans.Add(plan);
                _context.SaveChanges();
                return RedirectToAction(nameof(List));
            }

            return View(plan);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null) return NotFound();

            var plan = _context.TransferPaymentPlans.Find(id);
            if (plan == null) return NotFound();

            return View(plan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, TransferPaymentPlan plan)
        {
            if (id != plan.Id) return NotFound();

            bool alreadyExists = _context.TransferPaymentPlans
                .Any(p => p.Id != id && p.TransferType.ToLower() == plan.TransferType.ToLower());

            if (alreadyExists)
            {
                ModelState.AddModelError("", "A transfer type with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(plan);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PlanExists(plan.Id)) return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(List));
            }

            return View(plan);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null) return NotFound();

            var plan = _context.TransferPaymentPlans.Find(id);
            if (plan == null) return NotFound();

            ViewBag.HasTransfers = _context.Transfers.Any(t => t.TransferPaymentPlanId == id);

            return View(plan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var plan = _context.TransferPaymentPlans.Find(id);
            if (plan == null)
            {
                return RedirectToAction(nameof(List));
            }

            bool hasTransfers = _context.Transfers.Any(t => t.TransferPaymentPlanId == id);
            if (hasTransfers)
            {
                TempData["PlanMessage"] = "This transfer type can't be deleted because one or more transfers already reference it.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.TransferPaymentPlans.Remove(plan);
            _context.SaveChanges();
            return RedirectToAction(nameof(List));
        }

        private bool PlanExists(int id)
        {
            return _context.TransferPaymentPlans.Any(p => p.Id == id);
        }
    }
}