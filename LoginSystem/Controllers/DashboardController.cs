using LoginSystem.Models;
using LoginSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;   //new added: needed for SelectList (the assignee dropdown)
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    public class DashboardController : Controller
    {
        private readonly AppDbContext db;

        public DashboardController(AppDbContext db)
        {
            this.db = db;
        }

        private string? CurrentUser() => HttpContext.Session.GetString("uname");
        private bool IsAdmin() => HttpContext.Session.GetString("role") == "Admin";

        //new added: fills the "Assigned to" dropdown with all non-admin users
        private async Task LoadAssigneesAsync(string? selected = null)   //new added: selected = name to pre-select (used in Edit)
        {   //new added
            var names = await db.Users   //new added: query the Users table
                .Where(u => u.Role != "Admin")   //new added: only employees can receive tasks
                .OrderBy(u => u.Username)   //new added: alphabetical list
                .Select(u => u.Username)   //new added: we only need the names
                .ToListAsync();   //new added: run the query

            ViewBag.Assignees = new SelectList(names, selected);   //new added: pass the dropdown items to the view
        }   //new added

        //new added: server-side check that the assigned name is a real employee (stops form tampering)
        private async Task<bool> AssigneeExistsAsync(string? name)   //new added
        {   //new added
            if (string.IsNullOrWhiteSpace(name)) return true;   //new added: empty means "Unassigned", which is allowed
            return await db.Users.AnyAsync(u => u.Username == name && u.Role != "Admin");   //new added: name must exist and not be admin
        }   //new added

        // Returns a redirect if the user isn't allowed, otherwise null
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

        // ---------- everyone ----------

        public async Task<IActionResult> Index()
        {
            var g = Guard(); if (g != null) return g;

            ViewBag.uname = CurrentUser();
            ViewBag.IsAdmin = IsAdmin();

            var items = await db.TodoItems
                .OrderBy(x => x.IsDone)
                .ThenByDescending(x => x.CreatedAt)
                .ToListAsync();
            // NEW: Load comment summaries
            ViewBag.CommentInfo = await TaskCommentQueries.GetSummariesAsync(
                    db,
                    CurrentUser(),
                    IsAdmin()
                );

            return View(items);
        }

        public async Task<IActionResult> Details(int? id)
        {
            var g = Guard(); if (g != null) return g;
            if (id == null) return NotFound();

            var item = await db.TodoItems.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return NotFound();

            ViewBag.IsAdmin = IsAdmin();
            return View(item);
        }

        // Only the assigned person can mark done. Only admin can reopen.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDone(int id, bool done)
        {
            var g = Guard(); if (g != null) return g;

            var item = await db.TodoItems.FindAsync(id);   //new added: load the task first, because the rule depends on its AssignedTo
            if (item == null) return NotFound();   //new added: moved up so we check the task before the rules

            if (done)   //new added: someone is trying to mark the task as done
            {   //new added
                var isAssignee = !string.IsNullOrEmpty(item.AssignedTo) &&   //new added: task must be assigned to somebody
                    string.Equals(item.AssignedTo, CurrentUser(), StringComparison.OrdinalIgnoreCase);   //new added: and that somebody must be the logged-in user

                if (!isAssignee)   //new added: everyone else is blocked, even if they type the URL manually
                {   //new added
                    TempData["ErrorMessage"] = "Only the person assigned to this task can mark it done.";   //new added: message shown on dashboard
                    return RedirectToAction("Index");   //new added: go back without saving
                }   //new added
            }   //new added
            else
            {
                TempData["ErrorMessage"] = "To reopen a task, use the form on its Details page and explain the problem.";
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

        // ---------- admin only ----------

        public async Task<IActionResult> Create()   //new added: changed from IActionResult to async Task so we can load the dropdown
        {
            var g = Guard(adminOnly: true); if (g != null) return g;
            await LoadAssigneesAsync();   //new added: fill the "Assigned to" dropdown
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Notes,AssignedTo")] TodoItem item)   //new added: AssignedTo added to Bind so the form value is accepted
        {
            var g = Guard(adminOnly: true); if (g != null) return g;

            if (!await AssigneeExistsAsync(item.AssignedTo))   //new added: reject a name that is not a real employee
                ModelState.AddModelError("AssignedTo", "Select a valid employee.");   //new added: error shown under the dropdown

            if (!ModelState.IsValid)
            {
                await LoadAssigneesAsync(item.AssignedTo);   //new added: reload dropdown, otherwise the view crashes on error
                return View(item);
            }

            item.AssignedTo = string.IsNullOrWhiteSpace(item.AssignedTo) ? null : item.AssignedTo;   //new added: save empty selection as NULL
            item.OwnerUsername = CurrentUser();   // who created it (admin)
            item.CreatedAt = DateTime.UtcNow;
            item.IsDone = false;

            db.TodoItems.Add(item);
            await db.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var g = Guard(adminOnly: true); if (g != null) return g;
            if (id == null) return NotFound();

            var item = await db.TodoItems.FindAsync(id);
            if (item == null) return NotFound();

            if (item.IsDone)
            {
                TempData["ErrorMessage"] = "A completed task can't be edited. Reopen it first.";
                return RedirectToAction(nameof(Details), new { id });
            }


            await LoadAssigneesAsync(item.AssignedTo);   //new added: fill dropdown and pre-select the current assignee
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TodoItem input)
        {
            var g = Guard(adminOnly: true); if (g != null) return g;
            if (id != input.Id) return NotFound();

            var item = await db.TodoItems.FindAsync(id);
            if (item == null) return NotFound();

            if (item.IsDone)
            {
                TempData["ErrorMessage"] = "A completed task can't be edited. Reopen it first.";
                return RedirectToAction(nameof(Details), new { id });
            }


            if (!await AssigneeExistsAsync(input.AssignedTo))   //new added: reject a name that is not a real employee
                ModelState.AddModelError("AssignedTo", "Select a valid employee.");   //new added: error shown under the dropdown

            if (!ModelState.IsValid)
            {
                await LoadAssigneesAsync(input.AssignedTo);   //new added: reload dropdown when validation fails
                return View(input);
            }

            item.Title = input.Title;
            item.Notes = input.Notes;
            item.AssignedTo = string.IsNullOrWhiteSpace(input.AssignedTo) ? null : input.AssignedTo;   //new added: save the new assignee (or NULL for unassigned)
            item.IsDone = input.IsDone;
            await db.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var g = Guard(adminOnly: true); if (g != null) return g;
            if (id == null) return NotFound();

            var item = await db.TodoItems.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return NotFound();

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var g = Guard(adminOnly: true); if (g != null) return g;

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