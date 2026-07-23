using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace WebApplication1.Controllers
{
    public class PaymentPlanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PaymentPlanController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(List));
        }

        public IActionResult List()
        {
            var schedules = _context.PaymentSchedules
                .Include(s => s.Project)
                .Include(s => s.SubProject)
                .OrderBy(s => s.Project!.ProjectName)
                .ThenBy(s => s.SubProject!.SubProjectName)
                .ThenBy(s => s.DueDate)
                .ToList();

            return View(schedules);
        }

        public IActionResult Create()
        {
            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(int projectId, int subProjectId, string size,
            decimal totalAmount, decimal downPayment, int numberOfInstallments,
            DateTime downPaymentDueDate, DateTime downPaymentValidDate, string planType)
        {
            bool planAlreadyExists = _context.PaymentSchedules
                .Any(s => s.ProjectId == projectId && s.SubProjectId == subProjectId && s.Size == size);

            if (planAlreadyExists)
            {
                ModelState.AddModelError("", "A payment plan already exists for this Project / Sub Project / Size combination. Edit or delete the existing schedules instead of creating a new plan.");
                ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
                return View();
            }

            if (totalAmount <= 0 || downPayment < 0 || downPayment > totalAmount
                || numberOfInstallments < 1 || numberOfInstallments > 6)
            {
                ModelState.AddModelError("", "Please enter valid amounts — down payment cannot exceed the total, and installments must be between 1 and 6.");
                ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
                return View();
            }

            int intervalMonths = planType switch
            {
                "Yearly" => 12,
                "Half Yearly" => 6,
                "Quarterly" => 3,
                _ => 3
            };

            var remaining = totalAmount - downPayment;
            var perInstallment = Math.Round(remaining / numberOfInstallments, 2);

            _context.PaymentSchedules.Add(new PaymentSchedule
            {
                ProjectId = projectId,
                SubProjectId = subProjectId,
                Size = size,
                ScheduleName = "Down Payment",
                Amount = downPayment,
                DueDate = downPaymentDueDate,
                ValidDate = downPaymentValidDate,
                PlanType = planType
            });

            for (int i = 1; i <= numberOfInstallments; i++)
            {
                decimal amount = (i == numberOfInstallments)
                    ? remaining - (perInstallment * (numberOfInstallments - 1))
                    : perInstallment;

                _context.PaymentSchedules.Add(new PaymentSchedule
                {
                    ProjectId = projectId,
                    SubProjectId = subProjectId,
                    Size = size,
                    ScheduleName = $"Installment {i}",
                    Amount = amount,
                    DueDate = downPaymentDueDate.AddMonths(i * intervalMonths),
                    ValidDate = downPaymentValidDate.AddMonths(i * intervalMonths),
                    PlanType = planType
                });
            }

            _context.SaveChanges();
            return RedirectToAction(nameof(List));
        }

        [HttpGet]
        public IActionResult CheckExists(int projectId, int subProjectId, string size)
        {
            bool exists = _context.PaymentSchedules
                .Any(s => s.ProjectId == projectId && s.SubProjectId == subProjectId && s.Size == size);

            return Json(exists);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null) return NotFound();

            var schedule = _context.PaymentSchedules.Find(id);
            if (schedule == null) return NotFound();

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.SubProjects = _context.SubProjects
                .Where(sp => sp.ProjectId == schedule.ProjectId)
                .OrderBy(sp => sp.SubProjectName)
                .ToList();

            return View(schedule);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveDuplicatePlans()
        {
            var scheduleIdsWithPayments = _context.Payments
                .Select(p => p.PaymentScheduleId)
                .Distinct()
                .ToHashSet();

            var toRemove = new List<PaymentSchedule>();

            var groups = _context.PaymentSchedules
                .ToList()
                .GroupBy(s => new { s.ProjectId, s.SubProjectId, s.Size, s.ScheduleName });

            foreach (var group in groups)
            {
                if (group.Count() <= 1) continue;

                var keeper = group
                    .OrderByDescending(s => scheduleIdsWithPayments.Contains(s.Id))
                    .ThenBy(s => s.Id)
                    .First();

                foreach (var s in group)
                {
                    if (s.Id == keeper.Id) continue;
                    if (scheduleIdsWithPayments.Contains(s.Id)) continue;
                    toRemove.Add(s);
                }
            }

            if (toRemove.Count > 0)
            {
                _context.PaymentSchedules.RemoveRange(toRemove);
                _context.SaveChanges();
            }

            TempData["PlanMessage"] = toRemove.Count > 0
                ? $"Removed {toRemove.Count} duplicate schedule row(s)."
                : "No duplicate payment plans were found.";

            return RedirectToAction(nameof(List));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, PaymentSchedule schedule)
        {
            if (id != schedule.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(schedule);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ScheduleExists(schedule.Id)) return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(List));
            }

            ViewBag.Projects = _context.Projects.OrderBy(p => p.ProjectName).ToList();
            ViewBag.SubProjects = _context.SubProjects
                .Where(sp => sp.ProjectId == schedule.ProjectId)
                .OrderBy(sp => sp.SubProjectName)
                .ToList();
            return View(schedule);
        }

        public IActionResult ExportExcel()
        {
            var schedules = _context.PaymentSchedules
                .Include(s => s.Project)
                .Include(s => s.SubProject)
                .OrderBy(s => s.Project!.ProjectName)
                .ThenBy(s => s.SubProject!.SubProjectName)
                .ThenBy(s => s.DueDate)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Payment Plans");
                string[] headers = { "Project", "Sub Project", "Size", "Schedule Name", "Amount", "Plan Type", "Due Date", "Valid Date" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }
                worksheet.Row(1).Style.Font.Bold = true;

                int row = 2;
                foreach (var s in schedules)
                {
                    worksheet.Cell(row, 1).Value = s.Project?.ProjectName;
                    worksheet.Cell(row, 2).Value = s.SubProject?.SubProjectName;
                    worksheet.Cell(row, 3).Value = s.Size;
                    worksheet.Cell(row, 4).Value = s.ScheduleName;
                    worksheet.Cell(row, 5).Value = s.Amount;
                    worksheet.Cell(row, 6).Value = s.PlanType;
                    worksheet.Cell(row, 7).Value = s.DueDate.ToString("dd MMM yyyy");
                    worksheet.Cell(row, 8).Value = s.ValidDate.ToString("dd MMM yyyy");
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "PaymentPlans.xlsx");
                }
            }
        }

        public IActionResult ExportPdf()
        {
            var schedules = _context.PaymentSchedules
                .Include(s => s.Project)
                .Include(s => s.SubProject)
                .OrderBy(s => s.Project!.ProjectName)
                .ThenBy(s => s.SubProject!.SubProjectName)
                .ThenBy(s => s.DueDate)
                .ToList();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(9));
                    page.Header().Text("Payment Plans Report").FontSize(16).Bold();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < 8; i++) columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] headers = { "Project", "Sub Project", "Size", "Schedule Name", "Amount", "Plan Type", "Due Date", "Valid Date" };
                            foreach (var h in headers)
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(h).Bold();
                            }
                        });

                        foreach (var s in schedules)
                        {
                            table.Cell().Padding(3).Text(s.Project?.ProjectName);
                            table.Cell().Padding(3).Text(s.SubProject?.SubProjectName ?? "-");
                            table.Cell().Padding(3).Text(s.Size);
                            table.Cell().Padding(3).Text(s.ScheduleName);
                            table.Cell().Padding(3).Text(s.Amount.ToString("N0"));
                            table.Cell().Padding(3).Text(s.PlanType);
                            table.Cell().Padding(3).Text(s.DueDate.ToString("dd MMM yyyy"));
                            table.Cell().Padding(3).Text(s.ValidDate.ToString("dd MMM yyyy"));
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
            return File(pdfBytes, "application/pdf", "PaymentPlans.pdf");
        }
        public IActionResult Delete(int? id)
        {
            if (id == null) return NotFound();

            var schedule = _context.PaymentSchedules
                .Include(s => s.Project)
                .Include(s => s.SubProject)
                .FirstOrDefault(s => s.Id == id);

            if (schedule == null) return NotFound();

            ViewBag.HasPayments = _context.Payments.Any(p => p.PaymentScheduleId == id);
            ViewBag.PaymentCount = _context.Payments.Count(p => p.PaymentScheduleId == id);

            return View(schedule);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var schedule = _context.PaymentSchedules.Find(id);
            if (schedule == null)
            {
                return RedirectToAction(nameof(List));
            }

            bool hasPayments = _context.Payments.Any(p => p.PaymentScheduleId == id);
            if (hasPayments)
            {
                TempData["DeleteError"] = "This schedule can't be deleted because one or more payments have already been recorded against it. Delete those payment records first if you really need to remove this schedule.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.PaymentSchedules.Remove(schedule);
            _context.SaveChanges();
            return RedirectToAction(nameof(List));
        }

        private bool ScheduleExists(int id)
        {
            return _context.PaymentSchedules.Any(s => s.Id == id);
        }
    }
}