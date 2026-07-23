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

        public IActionResult ExportExcel()
        {
            var properties = _context.Properties
                .Include(p => p.Project)
                .Include(p => p.SubProject)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Properties");
                string[] headers = { "Plot No", "Project", "Sub Project", "Street", "Block", "Plot Type", "Property Type", "Size", "Status", "Dealer" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }
                worksheet.Row(1).Style.Font.Bold = true;

                int row = 2;
                foreach (var p in properties)
                {
                    worksheet.Cell(row, 1).Value = p.PlotNumber;
                    worksheet.Cell(row, 2).Value = p.Project?.ProjectName;
                    worksheet.Cell(row, 3).Value = p.SubProject?.SubProjectName;
                    worksheet.Cell(row, 4).Value = p.Street;
                    worksheet.Cell(row, 5).Value = p.Block;
                    worksheet.Cell(row, 6).Value = p.PlotType;
                    worksheet.Cell(row, 7).Value = p.PropertyType;
                    worksheet.Cell(row, 8).Value = p.Size;
                    worksheet.Cell(row, 9).Value = p.Status;
                    worksheet.Cell(row, 10).Value = p.Dealer;
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "Properties.xlsx");
                }
            }
        }

        public IActionResult ExportPdf()
        {
            var properties = _context.Properties
                .Include(p => p.Project)
                .Include(p => p.SubProject)
                .ToList();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(8));
                    page.Header().Text("Properties Report").FontSize(16).Bold();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < 10; i++) columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            string[] headers = { "Plot No", "Project", "Sub Project", "Street", "Block", "Plot Type", "Property Type", "Size", "Status", "Dealer" };
                            foreach (var h in headers)
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(3).Text(h).Bold();
                            }
                        });

                        foreach (var p in properties)
                        {
                            table.Cell().Padding(2).Text(p.PlotNumber);
                            table.Cell().Padding(2).Text(p.Project?.ProjectName);
                            table.Cell().Padding(2).Text(p.SubProject?.SubProjectName ?? "-");
                            table.Cell().Padding(2).Text(p.Street);
                            table.Cell().Padding(2).Text(p.Block);
                            table.Cell().Padding(2).Text(p.PlotType);
                            table.Cell().Padding(2).Text(p.PropertyType);
                            table.Cell().Padding(2).Text(p.Size);
                            table.Cell().Padding(2).Text(p.Status);
                            table.Cell().Padding(2).Text(p.Dealer);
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
            return File(pdfBytes, "application/pdf", "Properties.pdf");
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