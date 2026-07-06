using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult List()
        {
            var customers = _context.Customers
                .OrderBy(c => c.Id)
                .ToList();

            var allottedCustomerIds = _context.Allotments
                .Select(a => a.CustomerId)
                .ToHashSet();

            ViewBag.AllottedCustomerIds = allottedCustomerIds;

            return View(customers);
        }

        public IActionResult Create()
        {
            ViewBag.Projects = _context.Projects.ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Create(Customer customer)
        {
            if (ModelState.IsValid)
            {
                _context.Customers.Add(customer);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.Projects = _context.Projects.ToList();
            return View(customer);
        }


        //
        public IActionResult Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _context.Customers.Find(id);  //
            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.Projects = _context.Projects.ToList();
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Customer customer)
        {
            if (id != customer.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(customer);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomerExists(customer.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(List));
            }
            ViewBag.Projects = _context.Projects.ToList();

            return View(customer);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _context.Customers
                .FirstOrDefault(c => c.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var customer = _context.Customers.Find(id);
            if (customer != null)
            {
                _context.Customers.Remove(customer);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(List));
        }

        private bool CustomerExists(int id)
        {
            return _context.Customers.Any(c => c.Id == id);
        }

        // Returns the Allotments tab content (HTML fragment) for a given customer
        [HttpGet]
        public IActionResult AllotmentTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var existingAllotment = _context.Allotments
                .Include(a => a.Property)
                .ThenInclude(p => p!.Project)
                .Include(a => a.Property)
                .ThenInclude(p => p!.SubProject)
                .FirstOrDefault(a => a.CustomerId == customerId);

            if (existingAllotment != null)
            {
                ViewBag.ExistingAllotment = existingAllotment;
                return PartialView("_AllotmentAlreadyAllotted", existingAllotment);
            }

            var project = _context.Projects
                .FirstOrDefault(p => p.ProjectName.ToLower() == customer.Project.ToLower());

            var subProject = project != null
                ? _context.SubProjects.FirstOrDefault(sp =>
                    sp.ProjectId == project.Id &&
                    sp.SubProjectName.ToLower() == customer.SubProject.ToLower())
                : null;

            var matchingProperties = _context.Properties
                .Include(p => p.Project)
                .Include(p => p.SubProject)
                .Where(p => p.Status == "Vacant")
                .Where(p => project != null && p.ProjectId == project.Id)
                .Where(p => subProject == null || p.SubProjectId == subProject.Id)
                .Where(p => p.Size.ToLower() == customer.Size.ToLower())
                .ToList();

            ViewBag.Customer = customer;
            ViewBag.ProjectFound = project != null;
            return PartialView("_AllotmentMatches", matchingProperties);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Allot(int customerId, int propertyId)
        {
            bool alreadyAllotted = _context.Allotments.Any(a => a.CustomerId == customerId);
            if (!alreadyAllotted)
            {
                var property = _context.Properties.Find(propertyId);
                if (property != null && property.Status == "Vacant")
                {
                    _context.Allotments.Add(new Allotment
                    {
                        CustomerId = customerId,
                        PropertyId = propertyId,
                        AllotmentDate = DateTime.Now
                    });

                    property.Status = "Allotted";
                    _context.Properties.Update(property);
                    _context.SaveChanges();
                }
            }

            return RedirectToAction(nameof(AllotmentTab), new { customerId });
        }
    }
}
