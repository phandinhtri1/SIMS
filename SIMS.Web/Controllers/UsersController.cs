using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Domain.Entities;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class UsersController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index(string? searchTerm, string? role, string? status)
    {
        var allUsers = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();
        var userDtos = new List<UserAccountDto>();

        foreach (var user in allUsers)
        {
            var roles = (await _userManager.GetRolesAsync(user)).ToList();
            var isLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
            var effectiveActive = user.IsActive && !isLockedOut;

            userDtos.Add(new UserAccountDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                IsActive = effectiveActive,
                EmailConfirmed = user.EmailConfirmed,
                CreatedAt = user.CreatedAt,
                Roles = roles
            });
        }

        var vm = new UserManagementIndexDto
        {
            TotalUsers = userDtos.Count,
            ActiveUsers = userDtos.Count(u => u.IsActive),
            AdminCount = userDtos.Count(u => u.Roles.Contains("Administrator")),
            FacultyCount = userDtos.Count(u => u.Roles.Contains("Faculty")),
            StudentCount = userDtos.Count(u => u.Roles.Contains("Student"))
        };

        IEnumerable<UserAccountDto> filtered = userDtos;

        if (!string.IsNullOrWhiteSpace(role))
        {
            filtered = filtered.Where(u => u.Roles.Contains(role, StringComparer.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                filtered = filtered.Where(u => u.IsActive);
            else if (status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
                filtered = filtered.Where(u => !u.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            filtered = filtered.Where(u =>
                u.FullName.ToLowerInvariant().Contains(term) ||
                u.Email.ToLowerInvariant().Contains(term) ||
                u.UserName.ToLowerInvariant().Contains(term));
        }

        vm.Users = filtered.OrderBy(u => u.PrimaryRole).ThenBy(u => u.Email).ToList();

        await PopulateRolesAsync(role);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedRole = role;
        ViewBag.SelectedStatus = status;
        ViewBag.CurrentUserId = CurrentUserId;

        return View(vm);
    }

    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var isLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        var dto = new UserAccountDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive && !isLockedOut,
            EmailConfirmed = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            Roles = roles
        };

        ViewBag.CurrentUserId = CurrentUserId;
        return View(dto);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateRolesAsync("Administrator");
        return View(new CreateUserDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserDto model)
    {
        var normalizedEmail = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedEmail))
        {
            var existing = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existing != null)
            {
                ModelState.AddModelError(nameof(model.Email), $"An account with email '{normalizedEmail}' already exists.");
            }
        }

        if (!await _roleManager.RoleExistsAsync(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Selected role does not exist.");
        }

        if (ModelState.IsValid)
        {
            var user = new AppUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                PhoneNumber = model.PhoneNumber?.Trim(),
                EmailConfirmed = true,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (createResult.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, model.Role);

                if (!model.IsActive)
                {
                    await _userManager.SetLockoutEnabledAsync(user, true);
                    await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                }

                TempData["SuccessMessage"] = $"User account '{user.Email}' ({model.Role}) created successfully!";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        await PopulateRolesAsync(model.Role);
        return View(model);
    }

    public async Task<IActionResult> Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);
        var currentRole = roles.FirstOrDefault() ?? "Student";
        var isLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        var model = new EditUserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = currentRole,
            IsActive = user.IsActive && !isLockedOut,
            EmailConfirmed = user.EmailConfirmed
        };

        await PopulateRolesAsync(currentRole);
        ViewBag.IsSelf = user.Id == CurrentUserId;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, EditUserDto model)
    {
        if (id != model.Id) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var isSelf = user.Id == CurrentUserId;
        var normalizedEmail = (model.Email ?? string.Empty).Trim().ToLowerInvariant();

        var duplicateUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (duplicateUser != null && duplicateUser.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Email), $"Another account already uses '{normalizedEmail}'.");
        }

        if (isSelf && !model.IsActive)
        {
            ModelState.AddModelError(nameof(model.IsActive), "You cannot deactivate your own currently signed-in administrator account.");
        }

        if (isSelf && !model.Role.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot remove the Administrator role from your own account.");
        }

        if (!await _roleManager.RoleExistsAsync(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Selected role does not exist.");
        }

        if (ModelState.IsValid)
        {
            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();
            user.Email = normalizedEmail;
            user.UserName = normalizedEmail;
            user.PhoneNumber = model.PhoneNumber?.Trim();
            user.EmailConfirmed = model.EmailConfirmed;
            user.IsActive = model.IsActive;

            var updateResult = await _userManager.UpdateAsync(user);
            if (updateResult.Succeeded)
            {
                if (model.IsActive)
                {
                    await _userManager.SetLockoutEndDateAsync(user, null);
                }
                else
                {
                    await _userManager.SetLockoutEnabledAsync(user, true);
                    await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                }

                var currentRoles = await _userManager.GetRolesAsync(user);
                if (!currentRoles.Contains(model.Role) || currentRoles.Count != 1)
                {
                    if (currentRoles.Any())
                    {
                        await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    }
                    await _userManager.AddToRoleAsync(user, model.Role);
                }

                TempData["SuccessMessage"] = $"User account '{user.Email}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        await PopulateRolesAsync(model.Role);
        ViewBag.IsSelf = isSelf;
        return View(model);
    }

    public async Task<IActionResult> ResetPassword(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var model = new ResetUserPasswordDto
        {
            UserId = user.Id,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email ?? string.Empty
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetUserPasswordDto model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null) return NotFound();

        if (ModelState.IsValid)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = $"Password reset successfully for '{user.Email}'.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        model.FullName = $"{user.FirstName} {user.LastName}".Trim();
        model.Email = user.Email ?? string.Empty;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId)
        {
            TempData["ErrorMessage"] = "You cannot deactivate your own currently signed-in account.";
            return RedirectToAction(nameof(Index));
        }

        var isLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
        var currentlyActive = user.IsActive && !isLockedOut;

        if (currentlyActive)
        {
            user.IsActive = false;
            await _userManager.UpdateAsync(user);
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            TempData["SuccessMessage"] = $"Account '{user.Email}' has been deactivated.";
        }
        else
        {
            user.IsActive = true;
            await _userManager.UpdateAsync(user);
            await _userManager.SetLockoutEndDateAsync(user, null);
            TempData["SuccessMessage"] = $"Account '{user.Email}' has been activated.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId)
        {
            TempData["ErrorMessage"] = "You cannot delete your own currently signed-in administrator account.";
            return RedirectToAction(nameof(Index));
        }

        var email = user.Email;
        var result = await _userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"User account '{email}' deleted successfully!";
        }
        else
        {
            TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateRolesAsync(string? selectedRole = null)
    {
        var roles = await _roleManager.Roles
            .Select(r => r.Name!)
            .OrderBy(name => name)
            .ToListAsync();
        ViewBag.Roles = new SelectList(roles, selectedRole);
    }
}
