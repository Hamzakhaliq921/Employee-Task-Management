using System.Diagnostics;
using LoginSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoginSystem.Services;

namespace LoginSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext userdb;

        public HomeController(AppDbContext userdb)
        {
            this.userdb = userdb;
        }

        public IActionResult Login()

        {
            if (HttpContext.Session.GetString("uname")!=null)
            {
                return RedirectToAction("Index","Dashboard");
            }

            return View();
        }
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(User user)
        {
            var existingUser = await userdb.Users
                .FirstOrDefaultAsync(u => u.Username == user.Username);

            if (existingUser == null)
            {
                ModelState.AddModelError("Username", "Account is not registered. Please register first.");
                return View(user);
            }

            if (!PasswordHelper.Verify(existingUser, user.Password))
            {
                ModelState.AddModelError("Password", "Invalid password.");
                return View(user);
            }

            HttpContext.Session.SetString("uname", existingUser.Username);
            HttpContext.Session.SetInt32("uid", existingUser.Id);
            HttpContext.Session.SetString("role", existingUser.Role);

            var img = await userdb.UserProfiles
                .Where(p => p.UserId == existingUser.Id)
                .Select(p => p.ProfileImagePath)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(img))
                HttpContext.Session.SetString("uimg", img);

            return RedirectToAction("Index", "Dashboard");
        }
        public IActionResult Register()

        {
            if (HttpContext.Session.GetString("uname") != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User user, string confirmPassword)

        {
            var problems = PasswordPolicy.Check(user.Password);
            if (problems.Count > 0)
            {
                ModelState.AddModelError("Password", "Password needs: " + string.Join(", ", problems) + ".");
                return View(user);
            }
            if (HttpContext.Session.GetString("uname") != null)
            {
                return RedirectToAction("Index", "Dashboard");

            }
            if (string.IsNullOrEmpty(confirmPassword))
            {
                ModelState.AddModelError("ConfirmPassword", "Please confirm your password.");
            }
            else if (user.Password != confirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Password and Confirm Password do not match.");
            }
            if (!ModelState.IsValid)
            {
                return View(user);
            }
            var exist = await userdb.Users
         .FirstOrDefaultAsync(e => e.Username == user.Username);

            if (exist != null)
            {
                ModelState.AddModelError(nameof(user.Username), "Username already exists!");
                return View(user);
            }

            user.Role = "Employee";   // new: public registration can only create employees
            user.Password = PasswordHelper.Hash(user, user.Password);   // hash before saving

            await userdb.Users.AddAsync(user);
            await userdb.SaveChangesAsync();
            TempData["SuccessMessage"] = "Registration successful! Please log in.";

            return RedirectToAction("Login");
            }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
