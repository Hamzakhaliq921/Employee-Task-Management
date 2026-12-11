using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers
{
    public class ProfileController : Controller
    {
        private readonly AppDbContext db;
        private readonly IWebHostEnvironment env;

        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB

        public ProfileController(AppDbContext db, IWebHostEnvironment env)
        {
            this.db = db;
            this.env = env;
        }

        private int? CurrentUserId() => HttpContext.Session.GetInt32("uid");

        public async Task<IActionResult> Index()
        {
            var uid = CurrentUserId();
            if (uid == null) return RedirectToAction("Login", "Home");

            var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == uid)
                          ?? new UserProfile { UserId = uid.Value };
            return View(profile);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
           [Bind("FullName,Phone,DateOfBirth,Address,City,Country,Education,Institution,Bio")] UserProfile input,
           IFormFile? photo)
        {
            var uid = CurrentUserId();
            if (uid == null) return RedirectToAction("Login", "Home");

            var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == uid);

            // validate the image first
            string? ext = null;
            if (photo != null && photo.Length > 0)
            {
                ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
                if (!AllowedExt.Contains(ext))
                    ModelState.AddModelError("photo", "Only JPG, PNG or WEBP images are allowed.");
                else if (photo.Length > MaxImageBytes)
                    ModelState.AddModelError("photo", "Image must be 2 MB or smaller.");
            }
            if (!ModelState.IsValid)
            {
                input.UserId = uid.Value;
                input.ProfileImagePath = profile?.ProfileImagePath;
                return View(input);
            }

            if (profile == null)
            {
                profile = new UserProfile { UserId = uid.Value };
                db.UserProfiles.Add(profile);
            }

            profile.FullName = input.FullName;
            profile.Phone = input.Phone;
            profile.DateOfBirth = input.DateOfBirth;
            profile.Address = input.Address;
            profile.City = input.City;
            profile.Country = input.Country;
            profile.Education = input.Education;
            profile.Institution = input.Institution;
            profile.Bio = input.Bio;

            if (photo != null && photo.Length > 0 && ext != null)
            {
                var folder = Path.Combine(env.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(folder);

                var fileName = $"{Guid.NewGuid()}{ext}";
                using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
                {
                    await photo.CopyToAsync(stream);
                }

                // delete the old photo
                if (!string.IsNullOrEmpty(profile.ProfileImagePath))
                {
                    var oldFile = Path.Combine(env.WebRootPath,
                        profile.ProfileImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(oldFile)) System.IO.File.Delete(oldFile);
                }

                profile.ProfileImagePath = $"/uploads/profiles/{fileName}";
            }

            await db.SaveChangesAsync();

            // refresh the navbar avatar
            if (!string.IsNullOrEmpty(profile.ProfileImagePath))
                HttpContext.Session.SetString("uimg", profile.ProfileImagePath);

            TempData["SuccessMessage"] = "Profile saved.";
            return RedirectToAction("Index");
        }
    }
}