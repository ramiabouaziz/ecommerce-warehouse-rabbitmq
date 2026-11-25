
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Warehouse.Web.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;

    public StaffController(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    // Accounts an administrator can create: day-to-day staff, or managers who also see reports.
    private static readonly string[] AssignableRoles = { "Staff", "Manager" };

    public async Task<IActionResult> Index()
    {
        var accounts = new List<StaffListItem>();

        foreach (var role in AssignableRoles)
        {
            foreach (var user in await _userManager.GetUsersInRoleAsync(role))
            {
                accounts.Add(new StaffListItem(
                    user.Email ?? user.UserName ?? "",
                    user.UserName ?? "",
                    user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow,
                    role));
            }
        }

        return View(accounts.OrderBy(a => a.Role).ThenBy(a => a.Email).ToList());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffCreateViewModel model)
    {
        if (!AssignableRoles.Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Choose Staff or Manager.");

        if (!ModelState.IsValid)
            return View(model);

        var staff = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(staff, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(staff, model.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(staff);

            ModelState.AddModelError(
                string.Empty,
                $"Could not assign the {model.Role} role. The account was not created.");

            return View(model);
        }

        TempData["Success"] = $"{model.Role} account created successfully.";

        return RedirectToAction(nameof(Index));
    }
}

public class StaffCreateViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Staff";
}

public record StaffListItem(string Email, string UserName, bool Locked, string Role);
