using System.Data;
using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using Footynet.Data;
using Footynet.Models;
using Footynet.Repository;
using Footynet.Repository.Interfaces;
using Footynet.Service;
using Footynet.Service.Interfaces;
using Footynet.Validators;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Footynet.Email;
using Footynet.Hubs;
using Footynet.Service.Email;
using Footynet.Localization;
using Footynet.Model;
using Footynet.Filters;
using Footynet.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog: console everywhere, rolling files only in Development
// (container file systems in hosting are ephemeral; the platform collects console output)
var loggerConfig = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}");
if (builder.Environment.IsDevelopment())
{
    loggerConfig.WriteTo.File("Logs/footynet-.log", rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
}
Log.Logger = loggerConfig.CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddDbContext<FootynetDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IDbConnection>(provider =>
    new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository pattern
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJobAdRepository, JobAdRepository>();
builder.Services.AddScoped<IPlayerRepository, PlayerRepository>();
builder.Services.AddScoped<IClubRepository, ClubRepository>();
builder.Services.AddScoped<IJobApplicationRepository, JobApplicationRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

// Services
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<IJobAdService, JobAdService>();
builder.Services.AddScoped<IClubService, ClubService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IReportService, ReportService>();

// JWT Authentication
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            // The default 5 minutes of tolerance would stretch a 15-minute token to 20
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        // Browsers can't set an Authorization header on WebSocket connections, so the SignalR
        // client sends the JWT as ?access_token=... — accept it, but only for the hub path
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(ChatHub.Path))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddSignalR();

// Email: SMTP when Email:Host is configured, otherwise emails are only logged (local development)
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection("App"));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
if (string.IsNullOrWhiteSpace(builder.Configuration["Email:Host"]))
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
else
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddHostedService<EmailBackgroundService>();
builder.Services.Configure<MessageEmailOptions>(builder.Configuration.GetSection("MessageEmails"));
builder.Services.AddHostedService<UnreadMessageEmailService>();

// Localization: the frontend sends Accept-Language (hr/en). Code uses AppMessages keys; texts are in
// Footynet.Model/Resources/SharedResource.resx (English) and SharedResource.hr.resx (Croatian)
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
var supportedCultures = new[] { "hr", "en" };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("hr")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);
});

builder.Services.AddControllers(options => options.Filters.Add<PagingLimits>())
    .ConfigureApiBehaviorOptions(options =>
    {
        // Return validation errors as { status, message, errors } with translated messages,
        // in the same shape as ExceptionMiddleware so the frontend can show them directly
        options.InvalidModelStateResponseFactory = context =>
        {
            var localizer = context.HttpContext.RequestServices
                .GetRequiredService<IStringLocalizer<SharedResource>>();
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => e.Key,
                    e => e.Value!.Errors.Select(err => localizer[err.ErrorMessage].Value).ToArray());
            // The first failing rule's key doubles as the error code
            var firstKey = context.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
            var message = errors.Values.SelectMany(m => m).FirstOrDefault()
                ?? localizer[AppMessages.General.ValidationFailed].Value;
            var code = firstKey != null && !localizer[firstKey].ResourceNotFound ? firstKey : AppMessages.General.ValidationFailed;
            return new BadRequestObjectResult(new { status = 400, message, code, errors });
        };
    });
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks().AddDbContextCheck<FootynetDbContext>("database");
builder.Services.AddFootynetRateLimits();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<LoginDtoValidator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Footynet API",
        Version = "v1",
        Description = "Football Player-Club Connection Platform"
    });
    
    // JWT Authentication in Swagger
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        var configured = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        string[] allowedOrigins = configured is { Length: > 0 } ? configured : ["http://localhost:3000"];
        if (builder.Environment.IsDevelopment())
            policy.SetIsOriginAllowed(origin => allowedOrigins.Contains(origin) || DevCors.IsLocalNetworkOrigin(origin));
        else
            policy.WithOrigins(allowedOrigins);
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var url = app.Urls.FirstOrDefault() ?? "http://localhost:5067";
        var swaggerUrl = $"{url}/swagger";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = swaggerUrl,
            UseShellExecute = true
        });
    });
}



// Real client IP and scheme from the hosting proxy (see RateLimits); must run first
app.UseForwardedHeaders();
app.UseSecurityHeaders();

// The frontend calls the API over plain http in development (NEXT_PUBLIC_API_URL); redirecting
// to https there would send a redirect without CORS headers and the browser would block it
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
// Health pings arrive every minute or so; keep them out of the log unless they fail
app.UseSerilogRequestLogging(options => options.GetLevel = (context, _, exception) =>
    exception != null || context.Response.StatusCode >= 500 ? Serilog.Events.LogEventLevel.Error
    : context.Request.Path.StartsWithSegments("/health") ? Serilog.Events.LogEventLevel.Verbose
    : Serilog.Events.LogEventLevel.Information);
// Must run before ExceptionMiddleware so error messages are translated into the request's culture
app.UseRequestLocalization();
app.UseMiddleware<Footynet.Middleware.ExceptionMiddleware>();
app.UseCors("AllowFrontend");
// After CORS, so a 429 still carries CORS headers and the frontend can show the message
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
// /health/live: the process answers (for the host's restart checks)
// /health: the database is reachable too (for uptime monitoring)
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health");
app.MapHub<ChatHub>(ChatHub.Path);

// Apply migrations and seed admin
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<FootynetDbContext>();
    await context.Database.MigrateAsync();
    
    var adminEmail = builder.Configuration["AdminSeed:Email"];
    var adminPassword = builder.Configuration["AdminSeed:Password"];
    var adminExists = await context.Users.AnyAsync(u => u is Admin);
    if (!adminExists && (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword)))
    {
        Log.Warning("No admin user exists and AdminSeed:Email / AdminSeed:Password are not configured; skipping admin seed");
    }
    else if (!adminExists)
    {
        var admin = new Admin
        {
            Id = Guid.NewGuid(),
            Email = User.NormalizeEmail(adminEmail!),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            EmailConfirmed = true
        };
        context.Users.Add(admin);
        await context.SaveChangesAsync();
    }
}

app.Run();
