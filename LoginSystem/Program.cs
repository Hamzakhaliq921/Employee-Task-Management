using LoginSystem.Models;
using Microsoft.EntityFrameworkCore;
using LoginSystem.Services;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.


builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<ScreenshotService>();   // next to AddDbContext


// 2. Register session services and configure options
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20); // Default is 20 minutes
    options.Cookie.HttpOnly = true;                 // Prevents client-side script access
    options.Cookie.IsEssential = true;              // Bypasses GDPR consent checks if required
});

builder.Services.AddControllersWithViews();
builder.Services.AddSession();
builder.Services.AddScoped<LoginSystem.Services.ScreenshotService>();
// Database Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.Configure<EmailSettings>
(builder.Configuration.GetSection("Email"));
builder.Services.AddScoped<EmailService>();


var app = builder.Build();
// ONE-TIME: hash existing plain-text passwords (remove after first run)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    foreach (var u in db.Users.ToList())
    {
        if (!PasswordHelper.IsHashed(u.Password))
            u.Password = PasswordHelper.Hash(u, u.Password);
    }
    db.SaveChanges();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Login}/{id?}")
    .WithStaticAssets();


app.Run();
