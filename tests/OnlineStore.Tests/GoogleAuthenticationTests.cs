using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineStore.Web.Controllers;
using OnlineStore.Web.Domain;
using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;

namespace OnlineStore.Tests;

public sealed class GoogleAuthenticationTests
{
    [Fact] public async Task Existing_email_is_not_automatically_linked_or_signed_in()
    {
        using var users = new Users { EmailExists = true }; var signIn = new SignIns(users);
        var controller = Controller(users, signIn);
        var result = Assert.IsType<RedirectToActionResult>(await controller.Callback(ct: TestContext.Current.CancellationToken));
        Assert.Equal("Login", result.ActionName); Assert.Equal(0, users.Links); Assert.Equal(0, users.Created); Assert.Equal(0, signIn.SignedIn);
    }

    [Fact] public async Task External_registration_uses_cookie_email_and_merges_the_guest_cart()
    {
        using var users = new Users(); var signIn = new SignIns(users); var cart = new CartStub();
        var controller = Controller(users, signIn, cart);
        var result = Assert.IsType<LocalRedirectResult>(await controller.Complete(new GoogleRegistrationVm
            { FullName = "Test Customer", Phone = "+96170000000", ReturnUrl = "https://attacker.example" }, TestContext.Current.CancellationToken));
        Assert.Equal("/", result.Url); Assert.Equal("customer@gmail.com", users.CreatedUser!.Email);
        Assert.True(users.CreatedUser.EmailConfirmed); Assert.Equal("Customer", users.Role);
        Assert.Equal(1, users.Links); Assert.Equal(1, signIn.SignedIn); Assert.Equal(1, cart.Merges);
    }

    [Fact] public async Task Missing_external_cookie_cannot_create_an_account()
    {
        using var users = new Users(); var signIn = new SignIns(users) { Info = null };
        var controller = Controller(users, signIn);
        Assert.IsType<RedirectToActionResult>(await controller.Complete(new GoogleRegistrationVm { FullName = "Test", Phone = "+96170000000" }, TestContext.Current.CancellationToken));
        Assert.Equal(0, users.Created); Assert.Equal(0, signIn.SignedIn);
    }

    [Fact] public async Task Invalid_registration_does_not_create_a_user()
    {
        using var users = new Users(); var signIn = new SignIns(users); var controller = Controller(users, signIn);
        controller.ModelState.AddModelError("Phone", "A phone number is required.");
        Assert.IsType<ViewResult>(await controller.Complete(new GoogleRegistrationVm(), TestContext.Current.CancellationToken));
        Assert.Equal(0, users.Created);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Failed_role_or_login_assignment_does_not_leave_an_unusable_account(bool roleFails, bool linkFails)
    {
        using var users = new Users { RoleFails = roleFails, LinkFails = linkFails }; var signIn = new SignIns(users);
        Assert.IsType<ViewResult>(await Controller(users, signIn).Complete(new GoogleRegistrationVm { FullName = "Test", Phone = "+96170000000" }, TestContext.Current.CancellationToken));
        Assert.Equal(1, users.Deleted); Assert.Equal(0, signIn.SignedIn);
    }

    [Fact] public async Task Linked_login_honours_lockout_and_does_not_merge_the_cart()
    {
        using var users = new Users { Linked = true }; var signIn = new SignIns(users) { Result = Microsoft.AspNetCore.Identity.SignInResult.LockedOut };
        var cart = new CartStub();
        Assert.IsType<RedirectToActionResult>(await Controller(users, signIn, cart).Callback(ct: TestContext.Current.CancellationToken));
        Assert.Equal(0, cart.Merges); Assert.False(signIn.BypassedTwoFactor);
    }

    [Fact] public async Task Linked_login_preserves_a_local_return_url()
    {
        using var users = new Users { Linked = true }; var signIn = new SignIns(users); var cart = new CartStub();
        var result = Assert.IsType<LocalRedirectResult>(await Controller(users, signIn, cart).Callback("/Checkout", ct: TestContext.Current.CancellationToken));
        Assert.Equal("/Checkout", result.Url); Assert.Equal(1, cart.Merges);
    }

    [Fact] public async Task Linking_requires_the_current_user_binding_and_matching_email()
    {
        using var users = new Users { CurrentEmail = "different@gmail.com" }; var signIn = new SignIns(users);
        var result = Assert.IsType<RedirectToActionResult>(await Controller(users, signIn).LinkCallback());
        Assert.Equal("Manage", result.ActionName); Assert.Equal("current-user", signIn.ExpectedXsrf); Assert.Equal(0, users.Links);
    }

    private static GoogleController Controller(Users users, SignIns signIns, CartStub? cart = null)
    {
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton<IAuthenticationService, AuthenticationStub>().BuildServiceProvider() };
        var context = new ActionContext(http, new RouteData(), new ControllerActionDescriptor());
        return new GoogleController(users, signIns, cart ?? new CartStub(), Microsoft.Extensions.Options.Options.Create(new GoogleSignInOptions
            { Enabled = true, ClientId = "test-client", ClientSecret = "test-secret" }), NullLogger<GoogleController>.Instance)
        { ControllerContext = new ControllerContext(context), Url = new UrlHelper(context), TempData = new TempDataDictionary(http, new TempDataStub()) };
    }

    private sealed class Users : UserManager<ApplicationUser>
    {
        public Users() : base(new StoreStub(), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(), [], [],
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), new ServiceCollection().BuildServiceProvider(), NullLogger<UserManager<ApplicationUser>>.Instance) { }
        public bool EmailExists { get; init; } public bool Linked { get; init; } public bool RoleFails { get; init; } public bool LinkFails { get; init; }
        public int Created { get; private set; } public int Deleted { get; private set; } public int Links { get; private set; }
        public string CurrentEmail { get; init; } = "customer@gmail.com"; public string? Role { get; private set; } public ApplicationUser? CreatedUser { get; private set; }
        private ApplicationUser Current => new() { Id = "current-user", Email = CurrentEmail };
        public override Task<ApplicationUser?> GetUserAsync(ClaimsPrincipal principal) => Task.FromResult<ApplicationUser?>(Current);
        public override Task<ApplicationUser?> FindByEmailAsync(string email) => Task.FromResult<ApplicationUser?>(EmailExists ? Current : null);
        public override Task<ApplicationUser?> FindByLoginAsync(string provider, string key) => Task.FromResult<ApplicationUser?>(Linked ? Current : null);
        public override Task<bool> IsInRoleAsync(ApplicationUser user, string role) => Task.FromResult(true);
        public override Task<IdentityResult> CreateAsync(ApplicationUser user) { Created++; CreatedUser = user; return Task.FromResult(IdentityResult.Success); }
        public override Task<IdentityResult> DeleteAsync(ApplicationUser user) { Deleted++; return Task.FromResult(IdentityResult.Success); }
        public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role) { Role = role; return Task.FromResult(RoleFails ? Failure : IdentityResult.Success); }
        public override Task<IdentityResult> AddLoginAsync(ApplicationUser user, UserLoginInfo login) { Links++; return Task.FromResult(LinkFails ? Failure : IdentityResult.Success); }
        private static IdentityResult Failure => IdentityResult.Failed(new IdentityError { Description = "Test failure" });
    }
    private sealed class SignIns(Users users) : SignInManager<ApplicationUser>(users, new HttpContextAccessor(), new PrincipalFactory(),
        Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), NullLogger<SignInManager<ApplicationUser>>.Instance,
        new AuthenticationSchemeProvider(Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions())), new DefaultUserConfirmation<ApplicationUser>())
    {
        public ExternalLoginInfo? Info { get; init; } = new(new ClaimsPrincipal(new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.Email, "customer@gmail.com"), new Claim(GoogleIdentity.VerifiedEmailClaim, "true") })), "Google", "google-user-id", "Google");
        public Microsoft.AspNetCore.Identity.SignInResult Result { get; init; } = Microsoft.AspNetCore.Identity.SignInResult.Success;
        public int SignedIn { get; private set; } public string? ExpectedXsrf { get; private set; } public bool BypassedTwoFactor { get; private set; }
        public override Task<ExternalLoginInfo?> GetExternalLoginInfoAsync(string? expectedXsrf = null) { ExpectedXsrf = expectedXsrf; return Task.FromResult(Info); }
        public override Task<Microsoft.AspNetCore.Identity.SignInResult> ExternalLoginSignInAsync(string provider, string key, bool isPersistent, bool bypassTwoFactor)
        { BypassedTwoFactor = bypassTwoFactor; return Task.FromResult(Result); }
        public override Task SignInAsync(ApplicationUser user, bool isPersistent, string? authenticationMethod = null) { SignedIn++; return Task.CompletedTask; }
    }
    private sealed class PrincipalFactory : IUserClaimsPrincipalFactory<ApplicationUser>
    { public Task<ClaimsPrincipal> CreateAsync(ApplicationUser user) => Task.FromResult(new ClaimsPrincipal()); }
    private sealed class TempDataStub : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
    private sealed class AuthenticationStub : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
    private sealed class CartStub : ICartService
    {
        public int Merges { get; private set; }
        public Task MergeGuestAsync(string userId, CancellationToken ct = default) { Merges++; return Task.CompletedTask; }
        public Task<CartVm> GetAsync(ShippingMethod method = ShippingMethod.Standard, CancellationToken ct = default) => throw new NotSupportedException();
        public Task AddAsync(Guid id, int quantity, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Guid id, int quantity, CancellationToken ct = default) => throw new NotSupportedException();
        public Task RemoveAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task ClearAsync(CancellationToken ct = default) => throw new NotSupportedException();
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
