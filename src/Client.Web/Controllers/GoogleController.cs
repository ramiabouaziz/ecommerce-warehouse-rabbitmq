using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace OnlineStore.Web.Controllers;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class GoogleController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    ICartService cart, IOptions<GoogleSignInOptions> options, ILogger<GoogleController> logger) : Controller
{
    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public IActionResult SignIn(string? returnUrl = null)
    {
        if (!options.Value.IsConfigured) return Unavailable();
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Manage));
        var callback = Url.Action(nameof(Callback), "Google", new { returnUrl = LocalUrl(returnUrl) });
        return Challenge(signIn.ConfigureExternalAuthenticationProperties("Google", callback!), "Google");
    }

    [HttpGet, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Callback(string? returnUrl = null, string? remoteError = null, CancellationToken ct = default)
    {
        if (!options.Value.IsConfigured) return Unavailable();
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Manage));
        var info = remoteError is null ? await signIn.GetExternalLoginInfoAsync() : null;
        var email = GoogleIdentity.VerifiedEmail(info);
        if (email is null) return await FailedAsync("Google sign-in was cancelled or could not be verified. Please try again.");
        var linked = await users.FindByLoginAsync("Google", info!.ProviderKey);
        if (linked is not null)
        {
            if (!await users.IsInRoleAsync(linked, "Customer")) return await FailedAsync("This account cannot sign in to NOVA.");
            var result = await signIn.ExternalLoginSignInAsync("Google", info.ProviderKey, isPersistent: false, bypassTwoFactor: false);
            if (!result.Succeeded) return await FailedAsync(result.IsLockedOut
                ? "Too many attempts. Wait 5 minutes, then try again." : "This account cannot sign in with Google right now.");
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            await MergeCartAsync(linked.Id, ct);
            return LocalRedirect(LocalUrl(returnUrl));
        }
        if (await users.FindByEmailAsync(email) is not null)
            return await FailedAsync("You already have a NOVA account with this email. Sign in with your password, then connect Google under My account > Sign-in options.");
        ViewData["GoogleEmail"] = email;
        return View("Complete", new GoogleRegistrationVm
        {
            FullName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? "",
            ReturnUrl = LocalUrl(returnUrl)
        });
    }

    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Complete(GoogleRegistrationVm model, CancellationToken ct)
    {
        if (!options.Value.IsConfigured) return Unavailable();
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Manage));
        var info = await signIn.GetExternalLoginInfoAsync();
        var email = GoogleIdentity.VerifiedEmail(info);
        if (email is null) return await FailedAsync("Your Google sign-in expired. Please try again.");
        ViewData["GoogleEmail"] = email; // Email/provider identity are never accepted from form fields.
        if (!ModelState.IsValid) return View(model);
        if (await users.FindByEmailAsync(email) is not null || await users.FindByLoginAsync("Google", info!.ProviderKey) is not null)
            return await FailedAsync("This account already exists. Please sign in, then connect Google under Sign-in options if needed.");
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true,
            FullName = model.FullName.Trim(), PhoneNumber = model.Phone.Trim() };
        var created = await users.CreateAsync(user);
        if (!created.Succeeded) { AddErrors(created); return View(model); }
        var role = await users.AddToRoleAsync(user, "Customer");
        var login = role.Succeeded ? await users.AddLoginAsync(user, info!) : role;
        if (!login.Succeeded)
        {
            await users.DeleteAsync(user);
            AddErrors(login); return View(model);
        }
        await signIn.SignInAsync(user, isPersistent: false);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        await MergeCartAsync(user.Id, ct);
        TempData["Success"] = "Welcome to NOVA. Your Google account is connected.";
        return LocalRedirect(LocalUrl(model.ReturnUrl));
    }

    [HttpGet, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Manage()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var logins = await users.GetLoginsAsync(user);
        return View(new GoogleAccountVm(options.Value.IsConfigured, logins.Any(x => x.LoginProvider == "Google"), await users.HasPasswordAsync(user)));
    }

    [HttpPost, Authorize(Roles = "Customer"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Link()
    {
        if (!options.Value.IsConfigured) return Unavailable();
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        var properties = signIn.ConfigureExternalAuthenticationProperties("Google", Url.Action(nameof(LinkCallback), "Google")!, user.Id);
        return Challenge(properties, "Google");
    }

    [HttpGet, Authorize(Roles = "Customer"), EnableRateLimiting("auth")]
    public async Task<IActionResult> LinkCallback()
    {
        if (!options.Value.IsConfigured) return Unavailable();
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        // The user ID bound into OAuth state prevents linking a callback from another session.
        var info = await signIn.GetExternalLoginInfoAsync(user.Id);
        var email = GoogleIdentity.VerifiedEmail(info);
        if (email is null || !string.Equals(users.NormalizeEmail(email), users.NormalizeEmail(user.Email), StringComparison.Ordinal))
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            TempData["Error"] = "Choose the Google account with the same email address as your NOVA account.";
            return RedirectToAction(nameof(Manage));
        }
        var result = await users.AddLoginAsync(user, info!);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Google is connected. You can now use Continue with Google." : "Google could not be connected. It may already belong to another account.";
        return RedirectToAction(nameof(Manage));
    }

    [HttpGet, Authorize(Roles = "Customer")]
    public async Task<IActionResult> SetPassword()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return await users.HasPasswordAsync(user) ? RedirectToAction("ChangePassword", "Account") : View(new SetPasswordVm());
    }

    [HttpPost, Authorize(Roles = "Customer"), EnableRateLimiting("auth")]
    public async Task<IActionResult> SetPassword(SetPasswordVm model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (await users.HasPasswordAsync(user)) return RedirectToAction("ChangePassword", "Account");
        if (!ModelState.IsValid) return View(model);
        var result = await users.AddPasswordAsync(user, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        await signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Your NOVA password is ready. You can sign in with Google or your password.";
        return RedirectToAction(nameof(Manage));
    }

    private string LocalUrl(string? value) => value is not null && Url.IsLocalUrl(value) ? value : Url.Content("~/");
    private IActionResult Unavailable()
    {
        TempData["Error"] = "Google sign-in is unavailable. Please use your NOVA email and password.";
        return RedirectToAction("Login", "Account");
    }
    private async Task<IActionResult> FailedAsync(string message)
    {
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        TempData["Error"] = message;
        return RedirectToAction("Login", "Account");
    }
    private void AddErrors(IdentityResult result) { foreach (var error in result.Errors) ModelState.AddModelError("", error.Description); }
    private async Task MergeCartAsync(string userId, CancellationToken ct)
    {
        try { await cart.MergeGuestAsync(userId, ct); }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Guest bag merge failed after Google sign-in for {UserId}.", userId);
            TempData["Error"] = "Signed in, but your guest bag could not be merged. Sign out and back in to retry.";
        }
    }
}
