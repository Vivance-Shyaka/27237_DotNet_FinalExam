using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-1.1 register, FR-1.2 login / logout, FR-1.4 profile
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;

        public AccountController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- Register (FR-1.1) ----------
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            string email = model.Email.Trim().ToLower();

            // Duplicate check: one email = one account
            if (await _db.Users.AnyAsync(u => u.Email == email))
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            // A new user is always a Learner. The Administrator can change the role later (FR-8.2).
            Role learnerRole = await _db.Roles.FirstAsync(r => r.RoleName == "Learner");

            User user = new User
            {
                FullName = model.FullName.Trim(),
                Email = email,
                PasswordHash = Helpers.Hash(model.Password),
                RoleId = learnerRole.RoleId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Your account was created. You can now log in.";
            return RedirectToAction("Login");
        }

        // ---------- Login (FR-1.2) ----------
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            string email = model.Email.Trim().ToLower();
            User user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);

            // Same message for "no such email" and "wrong password" (does not help attackers)
            if (user == null || user.PasswordHash != Helpers.Hash(model.Password))
            {
                ModelState.AddModelError("", "Wrong email or password.");
                return View(model);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Your account is deactivated. Please contact the administrator.");
                return View(model);
            }

            await SignInUser(user);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        // ---------- Profile (FR-1.4) ----------
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            User user = await _db.Users.Include(u => u.Role).FirstAsync(u => u.UserId == User.GetUserId());
            ProfileViewModel model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                RoleName = user.Role.RoleName
            };
            return View(model);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            User user = await _db.Users.Include(u => u.Role).FirstAsync(u => u.UserId == User.GetUserId());
            model.Email = user.Email;
            model.RoleName = user.Role.RoleName;
            if (!ModelState.IsValid) return View(model);

            user.FullName = model.FullName.Trim();
            if (!string.IsNullOrEmpty(model.NewPassword))
                user.PasswordHash = Helpers.Hash(model.NewPassword);

            await _db.SaveChangesAsync();
            await SignInUser(user);   // refresh the cookie so the new name is shown

            TempData["Success"] = "Your profile was updated.";
            return RedirectToAction("Profile");
        }

        // Creates the login cookie. The cookie holds the id, name and role of the user.
        private async Task SignInUser(User user)
        {
            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role.RoleName)
            };
            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }
    }
}
