using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartDesk.API.Hubs;
using SmartDesk.API.Services;
using SmartDesk.Application.Interfaces;
using SmartDesk.Infrastructure.Data;
using SmartDesk.Infrastructure.Services;
using TicketService = SmartDesk.Infrastructure.Services.TicketService;
using MLService = SmartDesk.Infrastructure.Services.MLService;
using CommentService = SmartDesk.Infrastructure.Services.CommentService;
using AttachmentService = SmartDesk.Infrastructure.Services.AttachmentService;
using NotificationService = SmartDesk.Infrastructure.Services.NotificationService;
using ReportService = SmartDesk.Infrastructure.Services.ReportService;
using EmailService = SmartDesk.Infrastructure.Services.EmailService;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// SignalR
builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationHub, SignalRNotificationHub>();

// Register services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddSingleton<IMLService, MLService>();
builder.Services.AddSingleton<ISettingsService, SettingsService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// CORS — allow React frontend (Vite dev :5173, Docker :3000)
var allowedOrigins = builder.Configuration["AllowedOrigins"]?.Split(',')
    ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(["http://localhost:5173", "http://localhost:3000", .. allowedOrigins])
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());  // Required for SignalR
});

// JWT Authentication — also allow token via query string for SignalR WebSocket
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Set it in appsettings.Production.json or the Jwt__Key environment variable.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey))
        };

        // SignalR sends JWT as query param ?access_token=... because
        // browser WebSockets cannot set Authorization headers
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Auto-run migrations on startup (works in both dev and Docker)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    var adminEmail = app.Configuration["Admin:Email"];
    var adminPassword = app.Configuration["Admin:Password"];
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        await scope.ServiceProvider.GetRequiredService<IAuthService>()
            .EnsureAdminAsync(adminEmail, adminPassword);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// When published, the website is served by the API from wwwroot
var websiteFiles = new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (context.File.Name == "index.html")
            context.Context.Response.Headers.CacheControl = "no-cache";
    }
};
app.UseStaticFiles(websiteFiles);
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Map the SignalR hub endpoint
app.MapHub<NotificationHub>("/hubs/notifications");

// Unknown API addresses stay 404; every other page is handled by the website
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html", websiteFiles);

app.Run();
