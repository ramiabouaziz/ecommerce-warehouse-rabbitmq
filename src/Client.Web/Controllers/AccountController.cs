using System.Text;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
namespace OnlineStore.Web.Controllers;
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    ICartService cart, IStoreEmailSender emailSender, IOptions<EmailOptions> emailOptions, ILogger<AccountController> logger) : Controller
{
    [HttpGet, AllowAnonymous] public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new RegisterVm());
    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new ApplicationUser { UserName = model.Email.Trim(), Email = model.Email.Trim(), FullName = model.FullName.Trim(), PhoneNumber = model.Phone.Trim() };
        var result = await users.CreateAsync(user, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        var role = await users.AddToRoleAsync(user, "Customer");
        if (!role.Succeeded) { await users.DeleteAsync(user); AddErrors(role); return View(model); }
        await signIn.SignInAsync(user, isPersistent: false);
        await MergeCartSafelyAsync(user.Id, ct);
        TempData["Success"] = "Welcome to NOVA. Your account is ready.";
        return RedirectToAction("Index", "Home");
    }
    [HttpGet, AllowAnonymous] public IActionResult Login(string? returnUrl = null)
        => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new LoginVm { ReturnUrl = returnUrl });
    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.IsLockedOut ? "Too many attempts. Wait 5 minutes, then try again." : "The email or password is incorrect.");
            return View(model);
        }
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is not null) await MergeCartSafelyAsync(user.Id, ct);
        return model.ReturnUrl is not null && Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl) : RedirectToAction("Index", "Home");
    }
    [HttpPost, Authorize] public async Task<IActionResult> Logout()
    { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }
    [HttpGet, AllowAnonymous] public IActionResult ForgotPassword()
    {
        ViewData["LocalEmailOnly"] = !emailOptions.Value.UsesSmtp;
        return View(new ForgotPasswordVm());
    }
    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVm model, CancellationToken ct)
    {
        ViewData["LocalEmailOnly"] = !emailOptions.Value.UsesSmtp;
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is not null)
        {
            var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
            // SMTP links use the configured site address, never the incoming Host header.
            var link = emailOptions.Value.UsesSmtp
                ? emailOptions.Value.ResetLink(user.Email!, token)
                : Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme)!;
            try
            {
                await emailSender.SendAsync(user.Email!, "Reset your NOVA password", $"Use this link to choose a new password:\n{link}\n\nThis link expires after 1 hour. Ignore this message if you did not request it.", ct);
            }
            catch (Exception ex) when (ex is SmtpException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                // The public response stays identical for unknown accounts and delivery errors.
                logger.LogWarning("Password-reset email delivery failed ({FailureType}). Check the SMTP configuration and provider status.", ex.GetType().Name);
            }
        }
        ViewData["Sent"] = true; return View(model);
    }
    [HttpGet, AllowAnonymous] public IActionResult ResetPassword(string? email, string? token)
        => string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email) ? BadRequest() : View(new ResetPasswordVm { Email = email, Token = token });
    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordVm model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is null) { TempData["Success"] = "Password reset completed. You can sign in."; return RedirectToAction(nameof(Login)); }
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token)); }
        catch (FormatException) { ModelState.AddModelError("", "The reset link is invalid. Request a new one."); return View(model); }
        var result = await users.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        TempData["Success"] = "Your password has been updated."; return RedirectToAction(nameof(Login));
    }
    [HttpGet, Authorize(Roles = "Customer")] public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        return View(new ProfileVm { FullName = user.FullName, Email = user.Email ?? "", Phone = user.PhoneNumber ?? "" });
    }
    [HttpPost, Authorize(Roles = "Customer")] public async Task<IActionResult> Profile(ProfileVm model)
    {
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        model.Email = user.Email ?? "";
        if (!ModelState.IsValid) return View(model);
        user.FullName = model.FullName.Trim(); user.PhoneNumber = model.Phone.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        await signIn.RefreshSignInAsync(user); TempData["Success"] = "Profile updated."; return RedirectToAction(nameof(Profile));
    }
    [HttpGet, Authorize(Roles = "Customer")] public async Task<IActionResult> ChangePassword()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return await users.HasPasswordAsync(user) ? View(new ChangePasswordVm()) : RedirectToAction("SetPassword", "Google");
    }
    [HttpPost, Authorize(Roles = "Customer")] public async Task<IActionResult> ChangePassword(ChangePasswordVm model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        await signIn.RefreshSignInAsync(user); TempData["Success"] = "Password changed."; return RedirectToAction(nameof(Profile));
    }
    [HttpGet] public IActionResult AccessDenied() => View("~/Views/Home/Error.cshtml", new ErrorVm(403, "Access restricted.", "Sign in with a customer account to continue."));
    private void AddErrors(IdentityResult result) { foreach (var error in result.Errors) ModelState.AddModelError("", error.Description); }
    private async Task MergeCartSafelyAsync(string userId, CancellationToken ct)
    {
        try { await cart.MergeGuestAsync(userId, ct); }
        catch (Exception ex) { logger.LogWarning(ex, "Guest bag merge failed for {UserId}; the session bag has been retained.", userId); TempData["Error"] = "Signed in, but your guest bag could not be merged. Sign out and back in to retry."; }
    }
}
