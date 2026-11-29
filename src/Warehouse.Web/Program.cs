using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Warehouse.Web.Hubs;
using Warehouse.Web.Repositories;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shared.Messaging;
using Warehouse.Web.Data;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;
using Warehouse.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddSingleton<DashboardNotifier>();

builder.Services.AddDbContext<WarehouseDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("WarehouseConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<WarehouseDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// RabbitMQ: settings come from configuration (credentials from user-secrets, never from Git).
var rabbitSettings = new RabbitMqSettings();
builder.Configuration.GetSection(RabbitMqSettings.SectionName).Bind(rabbitSettings);
builder.Services.AddSingleton(rabbitSettings);

// Health checks, shown at /health.
builder.Services.AddHealthChecks()
    .AddCheck<DbContextHealthCheck<WarehouseDbContext>>("database")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq");
builder.Services.AddScoped<WarehouseMessageHandler>();
builder.Services.AddScoped<OutboxStager>();
builder.Services.AddScoped<OrderFulfilmentService>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<OrderQueryService>();
builder.Services.AddScoped<DashboardService>();

// Gemini (AI restock advice): the API key comes from user-secrets, never from Git.
builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection(GeminiOptions.SectionName));
builder.Services.AddHttpClient<RestockAdviceService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

if (builder.Configuration["Integration:Transport"] == "RabbitMq")
{
    builder.Services.AddSingleton<RabbitMqPublisher>();
    builder.Services.AddHostedService<WarehouseMessageConsumer>();
    builder.Services.AddHostedService<WarehouseOutboxDispatcher>();
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultControllerRoute();
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponse.WriteAsync }).AllowAnonymous();
app.MapHub<DashboardHub>("/hubs/dashboard");

// Seed Identity roles and administrator.
await IdentitySeeder.SeedRolesAsync(app.Services);

await AdminSeeder.SeedAdminAsync(
    app.Services,
    app.Configuration);

// Seed the product catalogue (same ids as the store) when the warehouse is empty.
await CatalogSeeder.SeedAsync(app.Services);


app.Run();
