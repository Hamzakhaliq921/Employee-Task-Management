using LoginSystem.Models;
using LoginSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    public class SubtasksController : Controller
    {
        private readonly AppDbContext _db;
        public SubtasksController(AppDbContext db) { _db = db; }

        private const int MaxSubtasksPerTask = 50;

        private string? Me => HttpContext.Session.GetString("uname");

        // Returns the task only if the logged-in user is the assignee.
        private async Task<TodoItem?> GetMyTaskAsync(int taskId)
        {
            var me = Me;
            if (string.IsNullOrEmpty(me)) return null;

            var task = await _db.TodoItems.FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null || string.IsNullOrEmpty(task.AssignedTo)) return null;

            return string.Equals(task.AssignedTo, me, StringComparison.OrdinalIgnoreCase)
                ? task : null;
        }

        private IActionResult Back(int taskId)
        {
            TempData["SubtaskTaskId"] = taskId.ToString();   // so the message shows only in this task's panel
            return Redirect(Url.Action("Index", "Dashboard") + "#subtasks-" + taskId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int taskId, string? title)
        {
            if (string.IsNullOrEmpty(Me)) return RedirectToAction("Login", "Home");

            var task = await GetMyTaskAsync(taskId);
            if (task == null) return Forbid();

            title = (title ?? "").Trim();
            if (title.Length == 0)
            {
                TempData["SubtaskError"] = "Subtask title is required.";
                return Back(taskId);
            }
            if (title.Length > 200)
            {
                TempData["SubtaskError"] = "Subtask title must be 200 characters or less.";
                return Back(taskId);
            }
            if (await _db.TaskSubtasks.CountAsync(s => s.TodoItemId == taskId) >= MaxSubtasksPerTask)
            {
                TempData["SubtaskError"] = $"A task can have at most {MaxSubtasksPerTask} subtasks.";
                return Back(taskId);
            }

            _db.TaskSubtasks.Add(new TaskSubtask { TodoItemId = taskId, Title = title });
            await _db.SaveChangesAsync();

            await SubtaskHelper.SyncTaskStatusAsync(_db, task); // new unfinished subtask reopens a done task
            return Back(taskId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            if (string.IsNullOrEmpty(Me)) return RedirectToAction("Login", "Home");

            var sub = await _db.TaskSubtasks.FirstOrDefaultAsync(s => s.Id == id);
            if (sub == null) return NotFound();

            var task = await GetMyTaskAsync(sub.TodoItemId);
            if (task == null) return Forbid();

            sub.IsDone = !sub.IsDone;
            sub.CompletedAt = sub.IsDone ? DateTime.UtcNow : null;
            await _db.SaveChangesAsync();

            var wasDone = task.IsDone;                                    // new: status before sync
            await SubtaskHelper.SyncTaskStatusAsync(_db, task);

            if (task.IsDone && !wasDone)                                  // new: task just got completed
            {
                _db.TaskComments.Add(new TaskComment
                {
                    TodoItemId = task.Id,
                    AuthorUsername = Me!,
                    AuthorRole = "Employee",
                    CommentType = TaskComment.Done,
                    Message = "All subtasks completed. Task marked as done automatically.",
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();

                TempData["SubtaskSuccess"] = "All subtasks completed. The task is now marked as done.";
            }

            return Back(task.Id);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (string.IsNullOrEmpty(Me)) return RedirectToAction("Login", "Home");

            var sub = await _db.TaskSubtasks.FirstOrDefaultAsync(s => s.Id == id);
            if (sub == null) return NotFound();

            var task = await GetMyTaskAsync(sub.TodoItemId);
            if (task == null) return Forbid();

            _db.TaskSubtasks.Remove(sub);
            await _db.SaveChangesAsync();

            await SubtaskHelper.SyncTaskStatusAsync(_db, task);
            return Back(task.Id);
        }
    }
}