using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly Db _db;

        public AccountController(Db db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            model.Email = model.Email?.Trim().ToLowerInvariant();
            model.FullName = model.FullName?.Trim();
            if (!ModelState.IsValid) return View(model);

            string email = model.Email;
            int existing = await _db.CountAsync("SELECT COUNT(*) FROM Users WHERE Email = @email", ("@email", email));
            if (existing > 0)
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            // New accounts are Learners; the administrator can change the role later
            await _db.ExecuteAsync(
                @"INSERT INTO Users (FullName, Email, PasswordHash, RoleId, IsActive)
                  VALUES (@name, @email, @hash, (SELECT RoleId FROM Roles WHERE RoleName = 'Learner'), 1)",
                ("@name", model.FullName.Trim()), ("@email", email), ("@hash", Helpers.Hash(model.Password)));

            TempData["Success"] = "Your account was created. You can now log in.";
            return RedirectToAction("Login");
        }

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
            User user = await _db.FirstAsync(Mappers.UserSql + "WHERE u.Email = @email", Mappers.User, ("@email", email));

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
            if (string.IsNullOrWhiteSpace(user.RoleName))
            {
                ModelState.AddModelError("", "Your account does not have a valid role. Please contact the administrator.");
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

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            User user = await _db.FirstAsync(Mappers.UserSql + "WHERE u.UserId = @id", Mappers.User, ("@id", User.GetUserId()));
            if (user == null) return NotFound();
            return View(new ProfileViewModel { FullName = user.FullName, Email = user.Email, RoleName = user.RoleName });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            User user = await _db.FirstAsync(Mappers.UserSql + "WHERE u.UserId = @id", Mappers.User, ("@id", User.GetUserId()));
            if (user == null) return NotFound();
            model.Email = user.Email;
            model.RoleName = user.RoleName;
            model.FullName = model.FullName?.Trim();
            if (!ModelState.IsValid) return View(model);

            user.FullName = model.FullName.Trim();
            if (!string.IsNullOrEmpty(model.NewPassword))
                user.PasswordHash = Helpers.Hash(model.NewPassword);

            await _db.ExecuteAsync("UPDATE Users SET FullName = @name, PasswordHash = @hash WHERE UserId = @id",
                ("@name", user.FullName), ("@hash", user.PasswordHash), ("@id", user.UserId));
            await SignInUser(user);

            TempData["Success"] = "Your profile was updated.";
            return RedirectToAction("Profile");
        }

        private async Task SignInUser(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.RoleName)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }
    }
}
