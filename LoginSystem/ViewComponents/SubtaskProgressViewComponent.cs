using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.ViewComponents
{
    public class SubtaskProgressViewComponent : ViewComponent
    {
        private readonly AppDbContext _db;
        public SubtaskProgressViewComponent(AppDbContext db) { _db = db; }

        public async Task<IViewComponentResult> InvokeAsync(int taskId)
        {
            var items = await _db.TaskSubtasks.AsNoTracking()
                .Where(s => s.TodoItemId == taskId)
                .ToListAsync();

            return View(new SubtaskPanelViewModel { TaskId = taskId, Items = items });
        }
    }
}