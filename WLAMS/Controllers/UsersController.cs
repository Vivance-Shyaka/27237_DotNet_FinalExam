using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-8.1 add / edit / deactivate / delete users, FR-8.2 assign roles
    [Authorize(Roles = "Administrator")]
    public class UsersController : Controller
    {
        private readonly AppDbContext _db;

        public UsersController(AppDbContext db)
        {
            _db = db;
        }

        private async Task LoadRoles(int? selected = null)
        {
            List<Role> roles = await _db.Roles.OrderBy(r => r.RoleId).ToListAsync();
            ViewBag.Roles = new SelectList(roles, "RoleId", "RoleName", selected);
        }

        public async Task<IActionResult> Index()
        {
            List<User> users = await _db.Users.Include(u => u.Role).OrderBy(u => u.FullName).ToListAsync();
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadRoles();
            return View(new UserFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            // On create the password is required
            if (string.IsNullOrEmpty(model.Password))
                ModelState.AddModelError("Password", "Password is required");

            string email = (model.Email ?? "").Trim().ToLower();
            if (ModelState.IsValid && await _db.Users.AnyAsync(u => u.Email == email))
                ModelState.AddModelError("Email", "This email is already registered.");

            if (!ModelState.IsValid)
            {
                await LoadRoles(model.RoleId);
                return View(model);
            }

            User user = new User
            {
                FullName = model.FullName.Trim(),
                Email = email,
                PasswordHash = Helpers.Hash(model.Password),
                RoleId = model.RoleId,
                IsActive = model.IsActive,
                CreatedAt = DateTime.Now
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            TempData["Success"] = "User created.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            User user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            await LoadRoles(user.RoleId);
            return View(new UserFormViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                RoleId = user.RoleId,
                IsActive = user.IsActive
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, UserFormViewModel model)
        {
            if (id != model.UserId) return NotFound();

            string email = (model.Email ?? "").Trim().ToLower();
            if (ModelState.IsValid && await _db.Users.AnyAsync(u => u.Email == email && u.UserId != id))
                ModelState.AddModelError("Email", "This email is already used by another user.");

            User user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            // The administrator must not remove his own admin rights or deactivate himself
            if (ModelState.IsValid && user.UserId == User.GetUserId())
            {
                Role adminRole = await _db.Roles.FirstAsync(r => r.RoleName == "Administrator");
                if (model.RoleId != adminRole.RoleId || !model.IsActive)
                    ModelState.AddModelError("", "You cannot change your own role or deactivate your own account.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRoles(model.RoleId);
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Email = email;
            user.RoleId = model.RoleId;
            user.IsActive = model.IsActive;
            if (!string.IsNullOrEmpty(model.Password))
                user.PasswordHash = Helpers.Hash(model.Password);

            await _db.SaveChangesAsync();
            TempData["Success"] = "User updated.";
            return RedirectToAction("Index");
        }

        // Activate / deactivate with one click
        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id)
        {
            User user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.UserId == User.GetUserId())
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction("Index");
            }

            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = user.IsActive ? "User activated." : "User deactivated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            User user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            User user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.UserId == User.GetUserId())
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction("Index");
            }

            // A user who owns courses, enrolments or attempts cannot be deleted: deactivate him instead
            bool hasData = await _db.Courses.AnyAsync(c => c.InstructorId == id)
                        || await _db.Enrollments.AnyAsync(e => e.LearnerId == id)
                        || await _db.Attempts.AnyAsync(a => a.LearnerId == id);
            if (hasData)
            {
                TempData["Error"] = "This user has courses, enrolments or quiz attempts, so he cannot be deleted. Deactivate the account instead.";
                return RedirectToAction("Index");
            }

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            TempData["Success"] = "User deleted.";
            return RedirectToAction("Index");
        }
    }
}
