using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    public class ReportsController : Controller
    {
        private readonly AppDbContext db;

        public ReportsController(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<IActionResult> Index()
        {
            // must be logged in
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("uname")))
                return RedirectToAction("Login", "Home");

            // admin only (checked on the server, not just hidden in the menu)
            if (HttpContext.Session.GetString("role") != "Admin")
            {
                TempData["ErrorMessage"] = "Only admin can view reports.";
                return RedirectToAction("Index", "Dashboard");
            }

            // all employees, so people with zero tasks still appear
            var employees = await db.Users
                .Where(u => u.Role != "Admin")
                .Select(u => u.Username)
                .ToListAsync();

            // task counts grouped by the assigned person
            var stats = await db.TodoItems
                .Where(t => t.AssignedTo != null)
                .GroupBy(t => t.AssignedTo!)
                .Select(g => new
                {
                    Name = g.Key,
                    Total = g.Count(),
                    Done = g.Count(t => t.IsDone)
                })
                .ToListAsync();

            var rows = employees
                .Select(name =>
                {
                    var s = stats.FirstOrDefault(x =>
                        string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
                    return new EmployeeReportRow
                    {
                        Username = name,
                        Total = s?.Total ?? 0,
                        Completed = s?.Done ?? 0
                    };
                })
                .OrderByDescending(r => r.Completed)
                .ThenBy(r => r.Username)
                .ToList();

            ViewBag.UnassignedCount = await db.TodoItems.CountAsync(t => t.AssignedTo == null);

            return View(rows);
        }
    }
}