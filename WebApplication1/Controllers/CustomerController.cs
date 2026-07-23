using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using Microsoft.AspNetCore.Identity;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace WebApplication1.Controllers
{


    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public CustomerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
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
                customer.BtNo = GenerateBtNo(customer.Project, customer.SubProject);
                _context.Customers.Add(customer);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.Projects = _context.Projects.ToList();
            return View(customer);
        }

        [HttpGet]
        public IActionResult RegenerateAllBtNumbers()
        {
            var groups = _context.Customers
                .OrderBy(c => c.CreatedAt)
                .GroupBy(c => new { c.Project, c.SubProject });

            foreach (var group in groups)
            {
                int seq = 1;
                var prefix = $"BT-{GenerateAbbreviation(group.Key.Project)}-{GenerateAbbreviation(group.Key.SubProject)}-";

                foreach (var cust in group)
                {
                    cust.BtNo = prefix + seq.ToString("D4");
                    seq++;
                }
            }

            _context.SaveChanges();
            return Content("All BT numbers regenerated successfully.");
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = _context.Customers.Find(id);
            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.Projects = _context.Projects.ToList();

            ViewBag.StaffNames = _userManager.Users
    .Where(u => u.FullName != null && u.FullName != "")
    .Select(u => u.FullName)
    .Distinct()
    .OrderBy(n => n)
    .ToList();

            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.CurrentUserName = currentUser?.FullName ?? "";
            // Workflow gating state for the top-bar (Payment -> NDC -> Allotment -> Possession)
            ViewBag.PaymentComplete = IsPaymentComplete(customer);
            ViewBag.NdcApplied = IsNdcApplied(customer.Id);
            ViewBag.Allotted = IsAllotted(customer.Id);
            ViewBag.Possessed = IsPossessed(customer.Id);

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

            var existingBtNo = _context.Customers
                .Where(c => c.Id == id)
                .Select(c => c.BtNo)
                .FirstOrDefault();

            if (existingBtNo == null)
            {
                return NotFound();
            }

            customer.BtNo = existingBtNo;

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

        public IActionResult ExportExcel()
        {
            var customers = _context.Customers.ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Customers");
                string[] headers = { "BT No", "Name", "Email", "Phone", "CNIC", "Project", "Sub Project", "Size" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }
                worksheet.Row(1).Style.Font.Bold = true;

                int row = 2;
                foreach (var c in customers)
                {
                    worksheet.Cell(row, 1).Value = c.BtNo;
                    worksheet.Cell(row, 2).Value = c.Name;
                    worksheet.Cell(row, 3).Value = c.Email;
                    worksheet.Cell(row, 4).Value = c.PhoneNumber;
                    worksheet.Cell(row, 5).Value = c.CNIC;
                    worksheet.Cell(row, 6).Value = c.Project;
                    worksheet.Cell(row, 7).Value = c.SubProject;
                    worksheet.Cell(row, 8).Value = c.Size;
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "Customers.xlsx");
                }
            }
        }

        public IActionResult ExportPdf()
        {
            var customers = _context.Customers.ToList();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(9));
                    page.Header().Text("Customers Report").FontSize(16).Bold();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] headers = { "BT No", "Name", "Email", "Phone", "CNIC", "Project", "Sub Project", "Size" };
                            foreach (var h in headers)
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(h).Bold();
                            }
                        });

                        foreach (var c in customers)
                        {
                            table.Cell().Padding(3).Text(c.BtNo);
                            table.Cell().Padding(3).Text(c.Name);
                            table.Cell().Padding(3).Text(c.Email);
                            table.Cell().Padding(3).Text(c.PhoneNumber);
                            table.Cell().Padding(3).Text(c.CNIC);
                            table.Cell().Padding(3).Text(c.Project);
                            table.Cell().Padding(3).Text(c.SubProject);
                            table.Cell().Padding(3).Text(c.Size);
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Generated on ");
                        x.Span(DateTime.Now.ToString("dd MMM yyyy hh:mm tt"));
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", "Customers.pdf");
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
            if (customer == null)
            {
                return RedirectToAction(nameof(List));
            }

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                // 1. Payments (FK: Restrict) must go first.
                var payments = _context.Payments.Where(p => p.CustomerId == id).ToList();
                if (payments.Count > 0)
                    _context.Payments.RemoveRange(payments);

                // 2. NDCs
                var ndcs = _context.Ndcs.Where(n => n.CustomerId == id).ToList();
                if (ndcs.Count > 0)
                    _context.Ndcs.RemoveRange(ndcs);

                // 3. Allotments + Possessions, and release the held properties.
                var allotments = _context.Allotments.Where(a => a.CustomerId == id).ToList();
                if (allotments.Count > 0)
                {
                    var allotmentIds = allotments.Select(a => a.Id).ToList();

                    var possessions = _context.Possessions
                        .Where(p => allotmentIds.Contains(p.AllotmentId)).ToList();
                    if (possessions.Count > 0)
                        _context.Possessions.RemoveRange(possessions);

                    var propertyIds = allotments.Select(a => a.PropertyId).ToList();
                    var properties = _context.Properties
                        .Where(pr => propertyIds.Contains(pr.Id)).ToList();
                    foreach (var property in properties)
                        property.Status = "Vacant";

                    _context.Allotments.RemoveRange(allotments);
                }

                _context.Customers.Remove(customer);
                _context.SaveChanges();
                transaction.Commit();

                TempData["CustomerMessage"] = $"Customer \"{customer.Name}\" and all related records were deleted.";
            }
            catch (DbUpdateException)
            {
                transaction.Rollback();
                TempData["CustomerError"] = "This customer couldn't be deleted because of linked records. Please try again, or remove the linked payments/allotments first.";
            }

            return RedirectToAction(nameof(List));
        }

        private string GenerateAbbreviation(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            var words = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Concat(words.Select(w => char.ToUpper(w[0])));
        }

        private string GenerateBtNo(string project, string subProject)
        {
            var projectAbbrev = GenerateAbbreviation(project);
            var subProjectAbbrev = GenerateAbbreviation(subProject);
            var prefix = $"BT-{projectAbbrev}-{subProjectAbbrev}-";

            var maxNumber = _context.Customers
                .Where(c => c.BtNo != null && c.BtNo.StartsWith(prefix))
                .Select(c => c.BtNo)
                .ToList()
                .Select(bt =>
                {
                    var suffix = bt.Substring(prefix.Length);
                    return int.TryParse(suffix, out int n) ? n : 0;
                })
                .DefaultIfEmpty(0)
                .Max();

            return prefix + (maxNumber + 1).ToString("D4");
        }

        private bool CustomerExists(int id)
        {
            return _context.Customers.Any(c => c.Id == id);
        }

        // ---- Workflow sequence helpers -------------------------------------
        // The customer lifecycle must proceed in order:
        //   Payment cleared  ->  NDC applied  ->  Property allotted  ->  Possession given
        // Each of these helpers reports whether a given stage is complete so
        // that both the tab actions and the top-bar can gate the next stage.

        // True only when a payment plan exists for this customer's
        // project / sub project / size AND every scheduled installment is paid.
        private bool IsPaymentComplete(Customer customer)
        {
            var project = _context.Projects
                .FirstOrDefault(p => p.ProjectName == customer.Project);

            var subProject = _context.SubProjects
                .FirstOrDefault(sp => sp.SubProjectName == customer.SubProject);

            if (project == null || subProject == null)
            {
                return false;
            }

            var scheduleIds = _context.PaymentSchedules
                .Where(s => s.ProjectId == project.Id
                         && s.SubProjectId == subProject.Id
                         && s.Size == customer.Size)
                .Select(s => s.Id)
                .ToList();

            // No plan set up yet => there are still (undefined) dues, so NDC is blocked.
            if (scheduleIds.Count == 0)
            {
                return false;
            }

            var paidScheduleIds = _context.Payments
                .Where(p => p.CustomerId == customer.Id)
                .Select(p => p.PaymentScheduleId)
                .ToHashSet();

            return scheduleIds.All(id => paidScheduleIds.Contains(id));
        }

        private bool IsNdcApplied(int customerId)
        {
            return _context.Ndcs.Any(n => n.CustomerId == customerId);
        }

        private bool IsAllotted(int customerId)
        {
            return _context.Allotments.Any(a => a.CustomerId == customerId);
        }

        private bool IsPossessed(int customerId)
        {
            var allotmentIds = _context.Allotments
                .Where(a => a.CustomerId == customerId)
                .Select(a => a.Id)
                .ToList();

            return allotmentIds.Count > 0
                && _context.Possessions.Any(p => allotmentIds.Contains(p.AllotmentId));
        }

        // Lightweight JSON endpoint used by the workspace top-bar to refresh the
        // lock state after an action (payment / NDC / allotment / possession)
        // without a full page reload.
        [HttpGet]
        public IActionResult Progress(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            return Json(new
            {
                paymentComplete = IsPaymentComplete(customer),
                ndcApplied = IsNdcApplied(customerId),
                allotted = IsAllotted(customerId),
                possessed = IsPossessed(customerId)
            });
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

            // Sequence gate: an NDC must be applied before any property can be allotted.
            if (!IsNdcApplied(customerId))
            {
                return PartialView("_AllotmentNdcRequired", customer);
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
        public IActionResult Allot(int customerId, int propertyId, string appliedBy, string relation, IFormFile? attachment)
        {
            if (!IsNdcApplied(customerId))
            {
                return RedirectToAction(nameof(AllotmentTab), new { customerId });
            }

            bool alreadyAllotted = _context.Allotments.Any(a => a.CustomerId == customerId);
            if (!alreadyAllotted)
            {
                var property = _context.Properties.Find(propertyId);
                if (property != null && property.Status == "Vacant")
                {
                    string? attachmentPath = null;
                    if (attachment != null && attachment.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "allotments");
                        Directory.CreateDirectory(uploadsFolder);

                        var fileName = $"{customerId}_{DateTime.Now.Ticks}{Path.GetExtension(attachment.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            attachment.CopyTo(stream);
                        }

                        attachmentPath = "/uploads/allotments/" + fileName;
                    }

                    _context.Allotments.Add(new Allotment
                    {
                        CustomerId = customerId,
                        PropertyId = propertyId,
                        AllotmentDate = DateTime.Now,
                        AppliedBy = appliedBy,
                        Relation = relation,
                        AttachmentPath = attachmentPath
                    });

                    property.Status = "Allotted";
                    _context.Properties.Update(property);
                    _context.SaveChanges();
                }
            }

            return RedirectToAction(nameof(AllotmentTab), new { customerId });
        }

        [HttpGet]
        public IActionResult PaymentInfoTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var project = _context.Projects
                .FirstOrDefault(p => p.ProjectName == customer.Project);

            var subProject = _context.SubProjects
                .FirstOrDefault(sp => sp.SubProjectName == customer.SubProject);

            if (project == null || subProject == null)
            {
                return PartialView("_PaymentInfoNotAllotted");
            }

            var paidScheduleIds = _context.Payments
    .Where(p => p.CustomerId == customerId)
    .Select(p => p.PaymentScheduleId)
    .ToList();
            var paidSet = paidScheduleIds.ToHashSet();

            // Collapse duplicate plans: keep ONE row per schedule name for this combo,
            // preferring any row that already has a payment recorded against it.
            var schedules = _context.PaymentSchedules
                .Where(s => s.ProjectId == project.Id
                         && s.SubProjectId == subProject.Id
                         && s.Size == customer.Size)
                .ToList()
                .GroupBy(s => s.ScheduleName)
                .Select(g => g
                    .OrderByDescending(s => paidSet.Contains(s.Id))
                    .ThenBy(s => s.Id)
                    .First())
                .OrderBy(s => s.DueDate)
                .ToList();

            ViewBag.CustomerId = customerId;
            ViewBag.ProjectName = project.ProjectName;
            ViewBag.SubProjectName = subProject.SubProjectName;
            ViewBag.Size = customer.Size;
            ViewBag.PaidScheduleIds = paidScheduleIds;
            return PartialView("_PaymentInfoSchedules", schedules);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordPayment(int customerId, int paymentScheduleId, decimal amountPaid, DateTime paymentDate,
    string bankName, string transactionId, string paidBy)
        {
            bool alreadyPaid = _context.Payments
                .Any(p => p.CustomerId == customerId && p.PaymentScheduleId == paymentScheduleId);
            if (!alreadyPaid)
            {
                _context.Payments.Add(new Payment
                {
                    CustomerId = customerId,
                    PaymentScheduleId = paymentScheduleId,
                    AmountPaid = amountPaid,
                    PaymentDate = paymentDate,
                    BankName = bankName,
                    TransactionId = transactionId,
                    PaidBy = paidBy,
                    
                });
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(PaymentInfoTab), new { customerId });
        }

        public IActionResult PossessionTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var allotment = _context.Allotments
                .Include(a => a.Property)
                .ThenInclude(p => p!.Project)
                .Include(a => a.Property)
                .ThenInclude(p => p!.SubProject)
                .FirstOrDefault(a => a.CustomerId == customerId);

            if (allotment == null)
            {
                return PartialView("_PossessionNotAllotted");
            }

            var possession = _context.Possessions
                .Include(pos => pos.Allotment)
                .ThenInclude(a => a!.Property)
                .ThenInclude(p => p!.Project)
                .FirstOrDefault(pos => pos.AllotmentId == allotment.Id);

            if (possession != null)
            {
                return PartialView("_PossessionGranted", possession);
            }

            return PartialView("_PossessionPending", allotment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GivePossession(int allotmentId)
        {
            var allotment = _context.Allotments.Find(allotmentId);
            if (allotment != null)
            {
                bool alreadyGiven = _context.Possessions.Any(p => p.AllotmentId == allotmentId);
                if (!alreadyGiven)
                {
                    _context.Possessions.Add(new Possession
                    {
                        AllotmentId = allotmentId,
                        PossessionDate = DateTime.Now
                    });

                    var property = _context.Properties.Find(allotment.PropertyId);
                    if (property != null)
                    {
                        property.Status = "Possession";
                        _context.Properties.Update(property);
                    }

                    _context.SaveChanges();
                }
            }

            return RedirectToAction(nameof(PossessionTab), new { customerId = allotment?.CustomerId });
        }

        // Full-page NDC report/form, reached from the "Apply NDC" action in the customers list
        [HttpGet]
        public IActionResult NdcForm(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.ExistingNdc = _context.Ndcs.FirstOrDefault(n => n.CustomerId == customerId);
            ViewBag.PaymentComplete = IsPaymentComplete(customer);
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApplyNdc(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            // Sequence gate: block NDC unless all scheduled payments are cleared.
            if (!IsPaymentComplete(customer))
            {
                TempData["NdcError"] = "All scheduled payments must be cleared before an NDC can be applied.";
                return RedirectToAction(nameof(NdcForm), new { customerId });
            }

            bool alreadyApplied = _context.Ndcs.Any(n => n.CustomerId == customerId);
            if (!alreadyApplied)
            {
                _context.Ndcs.Add(new Ndc
                {
                    CustomerId = customerId,
                    NdcNo = GenerateNdcNo(),
                    IssuedDate = DateTime.Now
                });
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(Edit), new { id = customerId, tab = "ndc" });
        }

        // Returns the NDC tab content (HTML fragment) for a given customer
        [HttpGet]
        public IActionResult NdcTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var ndc = _context.Ndcs
                .Include(n => n.Customer)
                .FirstOrDefault(n => n.CustomerId == customerId);

            if (ndc != null)
            {
                return PartialView("_NdcApplied", ndc);
            }

            ViewBag.CustomerId = customerId;

            if (!IsPaymentComplete(customer))
            {
                var html = @"
        <div class='p-1'>
            <div class='alert alert-warning border-0' style='border-radius: 10px;'>
                <strong>Payment required.</strong> All scheduled payments must be cleared before an NDC can be applied for this customer.
                If no payment plan has been set up yet, add one in the Payment Plan module first.
            </div>
            <button type='button' class='btn btn-primary btn-sm workspace-goto' data-goto='paymentinfo' style='border-radius: 8px;'>
                Go to Payment Info
            </button>
        </div>";

                return Content(html, "text/html");
            }

            return PartialView("_NdcNotApplied");
        }

        [HttpGet]
        public IActionResult PrintNdc(int customerId)
        {
            var ndc = _context.Ndcs
                .Include(n => n.Customer)
                .FirstOrDefault(n => n.CustomerId == customerId);

            if (ndc == null)
            {
                return NotFound();
            }

            return View(ndc);
        }

        [HttpGet]
        public IActionResult TransferTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            if (!IsAllotted(customerId))
            {
                return PartialView("_TransferNotAllotted");
            }

            var transferPlans = _context.TransferPaymentPlans
                .OrderBy(p => p.TransferType)
                .ToList();

            var pastTransfers = _context.Transfers
                .Where(t => t.CustomerId == customerId)
                .OrderByDescending(t => t.TransferDate)
                .ToList();

            ViewBag.Customer = customer;
            ViewBag.TransferPlans = transferPlans;

            return PartialView("_TransferTab", pastTransfers);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordTransfer(int customerId, int transferPaymentPlanId, string btNo,
            string newOwnerName, string newOwnerCNIC, string newOwnerAddress, IFormFile? newOwnerPhoto)
        {
            var customer = _context.Customers.Find(customerId);
            var plan = _context.TransferPaymentPlans.Find(transferPaymentPlanId);

            if (customer == null || plan == null)
            {
                return NotFound();
            }

            if (!IsAllotted(customerId))
            {
                return BadRequest("This customer must be allotted a property before a transfer can be recorded.");
            }

            if (string.IsNullOrWhiteSpace(btNo) || string.IsNullOrWhiteSpace(newOwnerName)
                || string.IsNullOrWhiteSpace(newOwnerCNIC) || string.IsNullOrWhiteSpace(newOwnerAddress))
            {
                return BadRequest("Please fill in all required fields.");
            }

            string? photoPath = null;
            if (newOwnerPhoto != null && newOwnerPhoto.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "transfers");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{customerId}_{DateTime.Now.Ticks}{Path.GetExtension(newOwnerPhoto.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    newOwnerPhoto.CopyTo(stream);
                }

                photoPath = "/uploads/transfers/" + fileName;
            }

            _context.Transfers.Add(new Transfer
            {
                CustomerId = customerId,
                TransferPaymentPlanId = transferPaymentPlanId,
                TransferType = plan.TransferType,
                Fee = plan.Fee,
                BtNo = btNo,
                NewOwnerName = newOwnerName,
                NewOwnerCNIC = newOwnerCNIC,
                NewOwnerAddress = newOwnerAddress,
                NewOwnerPhotoPath = photoPath,
                TransferDate = DateTime.Now
            });

            _context.SaveChanges();

            return RedirectToAction(nameof(TransferTab), new { customerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordTransferPayment(int transferId, DateTime paymentDate, string bankName,
            string transactionId, string paidBy)
        {
            var transfer = _context.Transfers.Find(transferId);
            if (transfer == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(bankName) || string.IsNullOrWhiteSpace(paidBy))
            {
                return BadRequest("Please fill in all required fields.");
            }

            transfer.IsPaid = true;
            transfer.PaymentDate = paymentDate;
            transfer.BankName = bankName;
            transfer.TransactionId = transactionId;
            transfer.PaidBy = paidBy;

            _context.SaveChanges();

            return RedirectToAction(nameof(TransferTab), new { customerId = transfer.CustomerId });
        }

        [HttpGet]
        public IActionResult HistoryTab(int customerId)
        {
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var entries = new List<HistoryEntry>();

            var payments = _context.Payments
                .Where(p => p.CustomerId == customerId)
                .ToList();
            foreach (var p in payments)
            {
                entries.Add(new HistoryEntry
                {
                    Date = p.PaymentDate,
                    EventType = "Payment",
                    Description = $"{customer.Name} (CNIC {customer.CNIC}) paid PKR {p.AmountPaid:N0} " +
                        $"for property in {customer.Project} - {customer.SubProject}, size {customer.Size}, " +
                        $"via {p.BankName}" +
                        (string.IsNullOrWhiteSpace(p.TransactionId) ? "" : $" (Txn: {p.TransactionId})") +
                        $". Recorded by {p.PaidBy}."
                });
            }

            var ndcs = _context.Ndcs
                .Where(n => n.CustomerId == customerId)
                .ToList();
            foreach (var n in ndcs)
            {
                entries.Add(new HistoryEntry
                {
                    Date = n.IssuedDate,
                    EventType = "NDC",
                    Description = $"{customer.Name} (CNIC {customer.CNIC}) was issued NDC {n.NdcNo} " +
                        $"for property in {customer.Project} - {customer.SubProject}, size {customer.Size}."
                });
            }

            var allotments = _context.Allotments
                .Include(a => a.Property)
                .Where(a => a.CustomerId == customerId)
                .ToList();
            foreach (var a in allotments)
            {
                var plot = a.Property != null ? $"Plot {a.Property.PlotNumber}, Block {a.Property.Block}" : "a property";
                entries.Add(new HistoryEntry
                {
                    Date = a.AllotmentDate,
                    EventType = "Allotment",
                    Description = $"{customer.Name} (CNIC {customer.CNIC}) was allotted {plot} " +
                        $"in {customer.Project} - {customer.SubProject}, size {customer.Size}. " +
                        $"Applied by {a.AppliedBy} ({a.Relation})."
                });
            }

            var allotmentIds = allotments.Select(a => a.Id).ToList();
            var possessions = _context.Possessions
                .Where(p => allotmentIds.Contains(p.AllotmentId))
                .ToList();
            foreach (var p in possessions)
            {
                entries.Add(new HistoryEntry
                {
                    Date = p.PossessionDate,
                    EventType = "Possession",
                    Description = $"{customer.Name} (CNIC {customer.CNIC}) was given possession of the property " +
                        $"in {customer.Project} - {customer.SubProject}, size {customer.Size}."
                });
            }

            var transfers = _context.Transfers
                .Where(t => t.CustomerId == customerId)
                .ToList();
            foreach (var t in transfers)
            {
                if (!t.IsPaid)
                {
                    entries.Add(new HistoryEntry
                    {
                        Date = t.TransferDate,
                        EventType = "Transfer Applied",
                        Description = $"{customer.Name} (CNIC {customer.CNIC}), holding BT No {t.BtNo}, " +
                            $"property in {customer.Project} - {customer.SubProject} of size {customer.Size}, " +
                            $"transferred this property to {t.NewOwnerName}, holding CNIC {t.NewOwnerCNIC}, " +
                            $"via {t.TransferType}."
                    });
                }
                else
                {
                    entries.Add(new HistoryEntry
                    {
                        Date = t.PaymentDate ?? t.TransferDate,
                        EventType = "Transfer Payment",
                        Description = $"{customer.Name} (CNIC {customer.CNIC}) paid the transfer fee of PKR {t.Fee:N0} " +
                            $"for transferring the property (BT No {t.BtNo}) to {t.NewOwnerName} (CNIC {t.NewOwnerCNIC}) " +
                            $"via {t.TransferType}, paid via {t.BankName}" +
                            (string.IsNullOrWhiteSpace(t.TransactionId) ? "" : $" (Txn: {t.TransactionId})") +
                            $". Recorded by {t.PaidBy}."
                    });
                }
            }

            var sorted = entries.OrderByDescending(e => e.Date).ToList();

            return PartialView("_HistoryTab", sorted);
        }

        private string GenerateNdcNo()
        {
            var maxNumber = _context.Ndcs
                .Select(n => n.NdcNo)
                .ToList()
                .Select(no =>
                {
                    var suffix = no != null && no.StartsWith("NDC-") ? no.Substring(4) : no;
                    return int.TryParse(suffix, out int n) ? n : 0;
                })
                .DefaultIfEmpty(0)
                .Max();

            return "NDC-" + (maxNumber + 1).ToString("D4");
        }
    }
}