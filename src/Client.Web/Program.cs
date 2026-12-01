using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using OnlineStore.Web.Hubs;
using OnlineStore.Web.Repositories;
using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddDbContext<StoreDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("DefaultConnection"), sql => sql.CommandTimeout(60)));
// We use explicit SQL transactions. Do not enable automatic SQL retries without wrapping the
// whole transaction in an EF execution strategy and preserving payment/outbox idempotency.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
    options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
}).AddEntityFrameworkStores<StoreDbContext>().AddDefaultTokenProviders();
builder.Services.AddOptions<GoogleSignInOptions>().Bind(builder.Configuration.GetSection("Authentication:Google"))
    .Validate(x => !x.Enabled || x.IsConfigured, "Google sign-in requires a client ID and client secret.").ValidateOnStart();
var google = builder.Configuration.GetSection("Authentication:Google").Get<GoogleSignInOptions>() ?? new();
if (google.IsConfigured)
{
    builder.Services.AddAuthentication().AddGoogle(options =>
    {
        options.ClientId = google.ClientId;
        options.ClientSecret = google.ClientSecret;
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.UsePkce = true;
        options.SaveTokens = false;
        GoogleIdentity.ConfigureClaims(options);
        options.Events.OnRemoteFailure = context =>
        {
            // Do not echo OAuth errors, authorization codes or tokens into logs/HTML.
            context.HandleResponse();
            context.Response.Redirect("/Google/Callback?remoteError=cancelled");
            return Task.CompletedTask;
        };
    });
}
builder.Services.ConfigureExternalCookie(options =>
{
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
});
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "NOVA.Customer.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest") context.Response.StatusCode = 401;
        else context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.Name = "NOVA.Customer.Antiforgery";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddDistributedMemoryCache(); // Session cache only; the application database is SQL Server.
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "NOVA.GuestCart";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.IdleTimeout = TimeSpan.FromDays(2);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<OnlineStore.Web.Services.StoreOptions>()
    .Bind(builder.Configuration.GetSection("Store")).Validate(x => x.Currency == "USD", "This storefront edition formats USD; changing currency requires updating its display and contracts together.")
    .Validate(x => x.TaxRate >= 0 && x.TaxRate <= 1 && x.StandardShipping >= 0 && x.ExpressShipping >= 0 && x.FreeShippingThreshold >= 0, "Invalid store pricing settings.")
    .ValidateOnStart();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IOrderTotalCalculator, OrderTotalCalculator>();
builder.Services.AddScoped<IPaymentService, MockPaymentService>();
builder.Services.AddScoped<IOrderEventPublisher, OutboxOrderEventPublisher>();
builder.Services.AddScoped<IOutboxDeliveryRecorder, OutboxDeliveryRecorder>();
builder.Services.AddScoped<IIncomingOrderStore, SqlIncomingOrderStore>();
builder.Services.AddScoped<IOrderStatusUpdateHandler, OrderStatusUpdateHandler>();
builder.Services.AddScoped<ICatalogUpdateHandler, CatalogUpdateHandler>();
builder.Services.AddScoped<IOrderNotifier, SignalROrderNotifier>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddOptions<GoogleMapsOptions>().Bind(builder.Configuration.GetSection("GoogleMaps"))
    .Validate(x => !x.Enabled || x.IsConfigured, "Google Maps location lookup requires an API key.").ValidateOnStart();
builder.Services.AddHttpClient<IGoogleGeocoder, GoogleGeocoder>(client => client.Timeout = TimeSpan.FromSeconds(10))
    .RemoveAllLoggers() // Geocoding request URLs contain coordinates; never log them.
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<IWishlistService, WishlistService>();
builder.Services.AddOptions<EmailOptions>().Bind(builder.Configuration.GetSection("Email"))
    .Validate(x => x.IsValid(builder.Environment.IsDevelopment()),
        "Configure Email:Host, Port, From, UserName, Password, TLS and an HTTPS PublicBaseUrl. Local email storage is available only in Development.")
    .ValidateOnStart();
builder.Services.AddScoped<IStoreEmailSender, StoreEmailSender>();
builder.Services.AddScoped<DevelopmentAccess>();
// RabbitMQ: settings come from configuration (credentials from user-secrets, never from Git).
var rabbitSettings = new RabbitMqSettings();
builder.Configuration.GetSection(RabbitMqSettings.SectionName).Bind(rabbitSettings);
builder.Services.AddSingleton(rabbitSettings);

// Health checks, shown at /health.
builder.Services.AddHealthChecks()
    .AddCheck<DbContextHealthCheck<StoreDbContext>>("database")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq");
builder.Services.AddSingleton<RabbitMqPublisher>();
if (builder.Configuration["Integration:Transport"] == "RabbitMq")
{
    builder.Services.AddHostedService<OutboxDispatcher>();
    builder.Services.AddHostedService<StoreMessageConsumer>();
}
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("location", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 15, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("checkout", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});
var app = builder.Build();
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self' https://cdn.jsdelivr.net; style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com https://cdn.jsdelivr.net; img-src 'self' data: https:; connect-src 'self' wss:; object-src 'none'; base-uri 'self'; form-action 'self' https://accounts.google.com; frame-ancestors 'none'";
    context.Response.Headers["Permissions-Policy"] = "geolocation=(self)";
    await next();
});
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponse.WriteAsync }).AllowAnonymous();
app.MapHub<OrderHub>("/hubs/orders");
// Member 3 registers their transport/BackgroundService in this composition root later.
// No HTTP endpoint accepts warehouse updates; only the trusted in-process consumer or local simulator calls the handlers.
using (var scope = app.Services.CreateScope())
{
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider, app.Environment, app.Configuration);
}
await app.RunAsync();
public partial class Program { }
