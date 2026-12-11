using System.Globalization;
using LoginSystem.Models;
using LoginSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AttendanceController : Controller
    {
        private readonly AppDbContext _context;
        public AttendanceController(AppDbContext context) => _context = context;

        private int? Uid => HttpContext.Session.GetInt32("uid");
        private string? Role => HttpContext.Session.GetString("role");

        // Returns null when allowed, otherwise a redirect
        private IActionResult? Guard(string requiredRole)
        {
            if (Uid == null) return RedirectToAction("Login", "Home");
            if (Role != requiredRole)
            {
                TempData["ErrorMessage"] = "You are not allowed to open that page.";
                return RedirectToAction("Index", "Dashboard");
            }
            return null;
        }

        private static DateOnly MonthStart(string? month)
        {
            if (DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100)
                return d;

            var now = AttendanceTime.ToLocal(DateTime.UtcNow);
            return new DateOnly(now.Year, now.Month, 1);
        }

        // Employee: own records only (user id always comes from the session)
        public async Task<IActionResult> Index(string? month)
        {
            if (Guard("Employee") is { } denied) return denied;
            int uid = Uid!.Value;
            var start = MonthStart(month);
            var end = start.AddMonths(1);

            var model = new AttendancePageViewModel
            {
                Month = start.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                OpenRecord = await _context.Attendances.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.UserId == uid && a.CheckOutUtc == null),
                Records = await _context.Attendances.AsNoTracking()
                    .Where(a => a.UserId == uid && a.WorkDate >= start && a.WorkDate < end)
                    .OrderByDescending(a => a.CheckInUtc)
                    .ToListAsync()
            };
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn()
        {
            if (Guard("Employee") is { } denied) return denied;
            int uid = Uid!.Value;
            const string already = "You are already checked in. Check out first.";

            if (await _context.Attendances.AnyAsync(a => a.UserId == uid && a.CheckOutUtc == null))
            {
                TempData["ErrorMessage"] = already;
                return RedirectToAction(nameof(Index));
            }

            var now = DateTime.UtcNow;   // server time, never from the browser
            _context.Attendances.Add(new Attendance
            {
                UserId = uid,
                CheckInUtc = now,
                WorkDate = DateOnly.FromDateTime(AttendanceTime.ToLocal(now))
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Checked in.";
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                TempData["ErrorMessage"] = already;   // double click or two tabs
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut()
        {
            if (Guard("Employee") is { } denied) return denied;
            int uid = Uid!.Value;
            DateTime? now = DateTime.UtcNow;

            int rows = await _context.Attendances
                .Where(a => a.UserId == uid && a.CheckOutUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.CheckOutUtc, now));

            if (rows == 0) TempData["ErrorMessage"] = "You have not checked in.";
            else TempData["SuccessMessage"] = "Checked out.";
            return RedirectToAction(nameof(Index));
        }

        // Admin: everyone
        public async Task<IActionResult> All(string? month, int? userId)
        {
            if (Guard("Admin") is { } denied) return denied;
            var start = MonthStart(month);
            var end = start.AddMonths(1);

            var query = _context.Attendances.AsNoTracking().Include(a => a.User)
                .Where(a => a.WorkDate >= start && a.WorkDate < end);
            if (userId != null) query = query.Where(a => a.UserId == userId);

            var model = new AttendancePageViewModel
            {
                Month = start.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                UserId = userId,
                Records = await query.OrderByDescending(a => a.CheckInUtc).ToListAsync(),
                Employees = await _context.Users.Where(u => u.Role == "Employee")
                    .OrderBy(u => u.Username)
                    .Select(u => new SelectListItem(u.Username, u.Id.ToString()))
                    .ToListAsync()
            };
            return View(model);
        }
    }
}