using System.Net.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineStore.Web.Controllers;
using OnlineStore.Web.Domain;
using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;

namespace OnlineStore.Tests;

public sealed class PasswordResetTests
{
    [Fact] public async Task Known_email_receives_a_reset_link_using_the_configured_nova_origin()
    {
        using var users = new UsersStub(known: true); var sender = new SenderStub();
        var controller = Controller(users, sender);
        controller.HttpContext.Request.Host = new HostString("untrusted.example");
        var result = Assert.IsType<ViewResult>(await controller.ForgotPassword(new ForgotPasswordVm { Email = " person@gmail.com " }, TestContext.Current.CancellationToken));
        Assert.Equal("person@gmail.com", sender.Recipient);
        Assert.Contains("https://localhost:7143/Account/ResetPassword?", sender.Body);
        Assert.DoesNotContain("untrusted.example", sender.Body);
        Assert.True((bool)result.ViewData["Sent"]!);
        Assert.False(result.ViewData.ContainsKey("DevelopmentResetLink"));
    }

    [Fact] public async Task Unknown_email_and_provider_failure_have_the_same_public_response()
    {
        using var unknown = new UsersStub(known: false); var noMail = new SenderStub();
        var unknownResult = Assert.IsType<ViewResult>(await Controller(unknown, noMail).ForgotPassword(new ForgotPasswordVm { Email = "unknown@gmail.com" }, TestContext.Current.CancellationToken));
        using var known = new UsersStub(known: true); var failedMail = new SenderStub { Fail = true };
        var failureResult = Assert.IsType<ViewResult>(await Controller(known, failedMail).ForgotPassword(new ForgotPasswordVm { Email = "person@gmail.com" }, TestContext.Current.CancellationToken));
        Assert.Equal(0, noMail.Calls); Assert.Equal(1, failedMail.Calls);
        Assert.Equal(unknownResult.ViewData["Sent"], failureResult.ViewData["Sent"]);
        Assert.Equal(unknownResult.ViewData["LocalEmailOnly"], failureResult.ViewData["LocalEmailOnly"]);
        Assert.False(failureResult.ViewData.ContainsKey("DevelopmentResetLink"));
        Assert.True(failureResult.ViewData.ModelState.IsValid);
    }

    [Fact] public async Task Invalid_input_does_not_attempt_email_delivery()
    {
        using var users = new UsersStub(known: true); var sender = new SenderStub();
        var controller = Controller(users, sender);
        controller.ModelState.AddModelError("Email", "Enter a valid email address.");
        var result = Assert.IsType<ViewResult>(await controller.ForgotPassword(new ForgotPasswordVm { Email = "invalid" }, TestContext.Current.CancellationToken));
        Assert.Equal(0, sender.Calls);
        Assert.False(result.ViewData.ContainsKey("Sent"));
    }

    private static AccountController Controller(UsersStub users, SenderStub sender) => new(
        users, null!, null!, sender,
        Options.Create(new EmailOptions { Host = "smtp.gmail.com", PublicBaseUrl = "https://localhost:7143" }),
        NullLogger<AccountController>.Instance)
    { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

    private sealed class SenderStub : IStoreEmailSender
    {
        public bool Fail { get; init; }
        public int Calls { get; private set; }
        public string Recipient { get; private set; } = "";
        public string Body { get; private set; } = "";
        public Task SendAsync(string recipient, string subject, string body, CancellationToken ct = default)
        {
            Calls++; Recipient = recipient; Body = body;
            return Fail ? Task.FromException(new SmtpException("Test provider rejection")) : Task.CompletedTask;
        }
    }

    private sealed class UsersStub(bool known) : UserManager<ApplicationUser>(
        new StoreStub(), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(), [], [],
        new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), new ServiceCollection().BuildServiceProvider(),
        NullLogger<UserManager<ApplicationUser>>.Instance)
    {
        public override Task<ApplicationUser?> FindByEmailAsync(string email) => Task.FromResult(known ? new ApplicationUser { Email = email } : null);
        public override Task<string> GeneratePasswordResetTokenAsync(ApplicationUser user) => Task.FromResult("test-only-token");
    }

    private sealed class StoreStub : IUserStore<ApplicationUser>
    {
        public void Dispose() { }
        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.Id);
        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.UserName);
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.NormalizedUserName);
        public Task SetUserNameAsync(ApplicationUser user, string? name, CancellationToken ct) => throw new NotSupportedException();
        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? name, CancellationToken ct) => throw new NotSupportedException();
        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByIdAsync(string id, CancellationToken ct) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByNameAsync(string name, CancellationToken ct) => throw new NotSupportedException();
    }
}
