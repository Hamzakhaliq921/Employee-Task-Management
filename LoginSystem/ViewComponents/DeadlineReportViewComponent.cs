using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.ViewComponents
{
    public class DeadlineReportViewComponent : ViewComponent
    {
        private readonly AppDbContext _context;
        public DeadlineReportViewComponent(AppDbContext context) => _context = context;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (HttpContext.Session.GetString("role") != "Admin") return Content("");
            var tasks = await _context.TodoItems.AsNoTracking()
                .OrderBy(t => t.DeadlineUtc).ToListAsync();
            return View(tasks);
        }
    }
}