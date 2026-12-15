using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.ViewComponents
{
    public class SubtaskPanelViewComponent : ViewComponent
    {
        private readonly AppDbContext _db;
        public SubtaskPanelViewComponent(AppDbContext db) { _db = db; }

        public async Task<IViewComponentResult> InvokeAsync(int taskId)
        {
            var task = await _db.TodoItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) return Content("");

            var me = HttpContext.Session.GetString("uname");
            var items = await _db.TaskSubtasks.AsNoTracking()
                .Where(s => s.TodoItemId == taskId)
                .OrderBy(s => s.Id)
                .ToListAsync();

            return View(new SubtaskPanelViewModel
            {
                TaskId = taskId,
                TaskIsDone = task.IsDone,
                CanEdit = !string.IsNullOrEmpty(me) && !string.IsNullOrEmpty(task.AssignedTo)
                          && string.Equals(task.AssignedTo, me, StringComparison.OrdinalIgnoreCase),
                Items = items
            });
        }
    }
}