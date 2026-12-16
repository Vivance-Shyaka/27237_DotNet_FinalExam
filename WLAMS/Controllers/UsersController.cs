using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class UsersController : Controller
    {
        private readonly Db _db;

        public UsersController(Db db)
        {
            _db = db;
        }

        private async Task LoadRoles(int? selected = null)
        {
            var roles = await _db.ListAsync("SELECT RoleId, RoleName FROM Roles ORDER BY RoleId", Mappers.Role);
            ViewBag.Roles = new SelectList(roles, "RoleId", "RoleName", selected);
        }

        private Task<User> Find(int id)
        {
            return _db.FirstAsync(Mappers.UserSql + "WHERE u.UserId = @id", Mappers.User, ("@id", id));
        }

        private async Task<bool> RoleExists(int roleId)
        {
            return await _db.CountAsync("SELECT COUNT(*) FROM Roles WHERE RoleId = @roleId", ("@roleId", roleId)) > 0;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _db.ListAsync(Mappers.UserSql + "ORDER BY u.FullName", Mappers.User);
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
            model.FullName = model.FullName?.Trim();
            model.Email = model.Email?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(model.Password))
                ModelState.AddModelError("Password", "Password is required");

            string email = model.Email ?? "";
            if (ModelState.IsValid)
            {
                int existing = await _db.CountAsync("SELECT COUNT(*) FROM Users WHERE Email = @email", ("@email", email));
                if (existing > 0) ModelState.AddModelError("Email", "This email is already registered.");
                if (!await RoleExists(model.RoleId)) ModelState.AddModelError("RoleId", "Please select a valid role.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRoles(model.RoleId);
                return View(model);
            }

            await _db.ExecuteAsync(
                @"INSERT INTO Users (FullName, Email, PasswordHash, RoleId, IsActive)
                  VALUES (@name, @email, @hash, @roleId, @active)",
                ("@name", model.FullName.Trim()), ("@email", email), ("@hash", Helpers.Hash(model.Password)),
                ("@roleId", model.RoleId), ("@active", model.IsActive ? 1 : 0));

            TempData["Success"] = "User created.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            User user = await Find(id);
            if (user == null) return NotFound();

            await LoadRoles(user.RoleId);
            return View(new UserFormViewModel
            {
                UserId = user.UserId, FullName = user.FullName, Email = user.Email,
                RoleId = user.RoleId, IsActive = user.IsActive
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, UserFormViewModel model)
        {
            if (id != model.UserId) return NotFound();
            User user = await Find(id);
            if (user == null) return NotFound();

            model.FullName = model.FullName?.Trim();
            model.Email = model.Email?.Trim().ToLowerInvariant();
            string email = model.Email ?? "";
            if (ModelState.IsValid)
            {
                int existing = await _db.CountAsync(
                    "SELECT COUNT(*) FROM Users WHERE Email = @email AND UserId <> @id", ("@email", email), ("@id", id));
                if (existing > 0) ModelState.AddModelError("Email", "This email is already used by another user.");
                if (!await RoleExists(model.RoleId)) ModelState.AddModelError("RoleId", "Please select a valid role.");
            }

            // The administrator cannot remove his own access
            if (ModelState.IsValid && id == User.GetUserId())
            {
                if (user.RoleName != "Administrator" || model.RoleId != user.RoleId || !model.IsActive)
                    ModelState.AddModelError("", "You cannot change your own role or deactivate your own account.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRoles(model.RoleId);
                return View(model);
            }

            string hash = string.IsNullOrEmpty(model.Password) ? user.PasswordHash : Helpers.Hash(model.Password);
            await _db.ExecuteAsync(
                @"UPDATE Users SET FullName = @name, Email = @email, PasswordHash = @hash, RoleId = @roleId, IsActive = @active
                  WHERE UserId = @id",
                ("@name", model.FullName.Trim()), ("@email", email), ("@hash", hash),
                ("@roleId", model.RoleId), ("@active", model.IsActive ? 1 : 0), ("@id", id));

            TempData["Success"] = "User updated.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id)
        {
            if (id == User.GetUserId())
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction("Index");
            }

            if (await Find(id) == null)
            {
                TempData["Error"] = "The selected user could not be found.";
                return RedirectToAction("Index");
            }

            await _db.ExecuteAsync("UPDATE Users SET IsActive = 1 - IsActive WHERE UserId = @id", ("@id", id));
            TempData["Success"] = "User status changed.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            User user = await Find(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id == User.GetUserId())
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction("Index");
            }

            int related = await _db.CountAsync(
                @"SELECT (SELECT COUNT(*) FROM Courses WHERE InstructorId = @id)
                       + (SELECT COUNT(*) FROM Enrollments WHERE LearnerId = @id)
                       + (SELECT COUNT(*) FROM Attempts WHERE LearnerId = @id) AS Total", ("@id", id));
            if (related > 0)
            {
                TempData["Error"] = "This user has courses, enrolments or quiz attempts and cannot be deleted. Deactivate the account instead.";
                return RedirectToAction("Index");
            }

            await _db.ExecuteAsync("DELETE FROM Users WHERE UserId = @id", ("@id", id));
            TempData["Success"] = "User deleted.";
            return RedirectToAction("Index");
        }
    }
}
