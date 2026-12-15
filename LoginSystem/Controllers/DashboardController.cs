using LoginSystem.Models;
using LoginSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    public class DashboardController : Controller
    {
        private readonly AppDbContext db;
        private readonly EmailService _email;

        public DashboardController(AppDbContext db, EmailService email)
        {
            this.db = db;
            _email = email;
        }

        private string? CurrentUser() =>
            HttpContext.Session.GetString("uname");

        private bool IsAdmin() =>
            HttpContext.Session.GetString("role") == "Admin";

        // Load employees for the assignment dropdown
        private async Task LoadAssigneesAsync(string? selected = null)
        {
            var names = await db.Users
                .Where(u => u.Role != "Admin")
                .OrderBy(u => u.Username)
                .Select(u => u.Username)
                .ToListAsync();

            ViewBag.Assignees = new SelectList(names, selected);
        }

        // Check that the assigned username is a real employee
        private async Task<bool> AssigneeExistsAsync(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return true;

            return await db.Users.AnyAsync(
                u => u.Username == name && u.Role != "Admin");
        }

        // Login and Admin permission check
        private IActionResult? Guard(bool adminOnly = false)
        {
            if (string.IsNullOrEmpty(CurrentUser()))
                return RedirectToAction("Login", "Home");

            if (adminOnly && !IsAdmin())
            {
                TempData["ErrorMessage"] = "Only admin can do that.";
                return RedirectToAction("Index");
            }

            return null;
        }

        // ---------- Everyone ----------

        public async Task<IActionResult> Index()
        {
            var g = Guard();
            if (g != null) return g;

            ViewBag.uname = CurrentUser();
            ViewBag.IsAdmin = IsAdmin();

            var items = await db.TodoItems
                .OrderBy(x => x.IsDone)
                .ThenByDescending(x => x.CreatedAt)
                .ToListAsync();

            // Load comment summaries
            ViewBag.CommentInfo =
                await TaskCommentQueries.GetSummariesAsync(
                    db,
                    CurrentUser(),
                    IsAdmin()
                );

            return View(items);
        }

        public async Task<IActionResult> Details(int? id)
        {
            var g = Guard();
            if (g != null) return g;

            if (id == null) return NotFound();

            var item = await db.TodoItems
                .FirstOrDefaultAsync(x => x.Id == id);

            if (item == null) return NotFound();

            ViewBag.IsAdmin = IsAdmin();

            return View(item);
        }

        // Only the assigned employee can mark a task done.
        // Reopening is handled through the Comments feature.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDone(int id, bool done)
        {
            var g = Guard();
            if (g != null) return g;

            var item = await db.TodoItems.FindAsync(id);
            if (item == null) return NotFound();

            if (done)
            {
                var isAssignee =
                    !string.IsNullOrEmpty(item.AssignedTo) &&
                    string.Equals(
                        item.AssignedTo,
                        CurrentUser(),
                        StringComparison.OrdinalIgnoreCase
                    );

                if (!isAssignee)
                {
                    TempData["ErrorMessage"] =
                        "Only the person assigned to this task can mark it done.";

                    return RedirectToAction("Index");
                }

                // new: block manual "Mark done" while subtasks are unfinished
                var totalSubtasks = await db.TaskSubtasks
                    .CountAsync(s => s.TodoItemId == item.Id);                       // new

                var doneSubtasks = await db.TaskSubtasks
                    .CountAsync(s => s.TodoItemId == item.Id && s.IsDone);           // new

                if (totalSubtasks > 0 && doneSubtasks < totalSubtasks)
                {
                    TempData["ErrorMessage"] =
                        $"Complete all subtasks first ({doneSubtasks}/{totalSubtasks} done).";

                    return RedirectToAction("Index");   // was: Details
                }
            }
            else
            {
                TempData["ErrorMessage"] =
                    "To reopen a task, use the form on its Details page and explain the problem.";

                return RedirectToAction(nameof(Details), new { id });
            }

            item.IsDone = done;

            if (done)
            {
                db.TaskComments.Add(new TaskComment
                {
                    TodoItemId = item.Id,
                    AuthorUsername = CurrentUser()!,
                    AuthorRole = "Employee",
                    CommentType = TaskComment.Done,
                    Message = "Marked this task as done.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Home");
        }

        // ---------- Admin Only ----------

        // CREATE GET
        public async Task<IActionResult> Create()
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            await LoadAssigneesAsync();

            return View();
        }

        // CREATE POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Title,Notes,AssignedTo")] TodoItem item,
            string? deadlineInput)
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            if (!await AssigneeExistsAsync(item.AssignedTo))
            {
                ModelState.AddModelError(
                    "AssignedTo",
                    "Select a valid employee.");
            }

            // Validate the deadline
            if (!DeadlineHelper.TryRead(
                deadlineInput,
                null,
                out var deadline,
                out var deadlineError))
            {
                ModelState.AddModelError(
                    "deadlineInput",
                    deadlineError);
            }

            if (!ModelState.IsValid)
            {
                await LoadAssigneesAsync(item.AssignedTo);

                // Preserve the entered deadline if validation fails
                ViewData["DeadlineInput"] = deadlineInput;

                return View(item);
            }

            item.AssignedTo =
                string.IsNullOrWhiteSpace(item.AssignedTo)
                    ? null
                    : item.AssignedTo;

            item.OwnerUsername = CurrentUser();
            item.CreatedAt = DateTime.UtcNow;
            item.IsDone = false;

            // Save deadline
            item.DeadlineUtc = deadline;

            db.TodoItems.Add(item);

            await db.SaveChangesAsync();

            // Send task assignment email
            var emailWarning = await _email.NotifyAssigneeAsync(
                item.Id,
                CurrentUser());

            if (emailWarning != null)
                TempData["ErrorMessage"] = emailWarning;

            return RedirectToAction("Index");
        }

        // EDIT GET
        public async Task<IActionResult> Edit(int? id)
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            if (id == null) return NotFound();

            var item = await db.TodoItems.FindAsync(id);

            if (item == null) return NotFound();

            if (item.IsDone)
            {
                TempData["ErrorMessage"] =
                    "A completed task can't be edited. Reopen it first.";

                return RedirectToAction(nameof(Details), new { id });
            }

            await LoadAssigneesAsync(item.AssignedTo);

            // Display existing deadline in the input
            ViewData["DeadlineInput"] =
                DeadlineHelper.ToInput(item.DeadlineUtc);

            return View(item);
        }

        // EDIT POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            TodoItem input,
            string? deadlineInput)
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            if (id != input.Id) return NotFound();

            // Load the existing database task
            var item = await db.TodoItems.FindAsync(id);

            if (item == null) return NotFound();

            if (item.IsDone)
            {
                TempData["ErrorMessage"] =
                    "A completed task can't be edited. Reopen it first.";

                return RedirectToAction(nameof(Details), new { id });
            }

            // Validate deadline using the existing deadline as fallback
            if (!DeadlineHelper.TryRead(
                deadlineInput,
                item.DeadlineUtc,
                out var deadline,
                out var deadlineError))
            {
                ModelState.AddModelError(
                    "deadlineInput",
                    deadlineError);
            }

            if (!await AssigneeExistsAsync(input.AssignedTo))
            {
                ModelState.AddModelError(
                    "AssignedTo",
                    "Select a valid employee.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAssigneesAsync(input.AssignedTo);

                // Preserve entered deadline
                ViewData["DeadlineInput"] = deadlineInput;

                return View(input);
            }

            // Update existing task
            item.Title = input.Title;
            item.Notes = input.Notes;

            item.AssignedTo =
                string.IsNullOrWhiteSpace(input.AssignedTo)
                    ? null
                    : input.AssignedTo;

            item.IsDone = input.IsDone;

            // Save updated deadline
            item.DeadlineUtc = deadline;

            await db.SaveChangesAsync();

            // Send task assignment email
            var emailWarning = await _email.NotifyAssigneeAsync(
                item.Id,
                CurrentUser());

            if (emailWarning != null)
                TempData["ErrorMessage"] = emailWarning;

            return RedirectToAction("Index");
        }

        // DELETE GET
        public async Task<IActionResult> Delete(int? id)
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            if (id == null) return NotFound();

            var item = await db.TodoItems
                .FirstOrDefaultAsync(x => x.Id == id);

            if (item == null) return NotFound();

            return View(item);
        }

        // DELETE POST
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var g = Guard(adminOnly: true);
            if (g != null) return g;

            var item = await db.TodoItems.FindAsync(id);

            if (item != null)
            {
                db.TodoItems.Remove(item);
                await db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}
