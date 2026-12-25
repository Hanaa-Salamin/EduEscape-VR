using System.Security.Claims;
using System.Text;
using EduEscape.Api.Data;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Middleware;
using EduEscape.Api.Repositories;
using EduEscape.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database ----------
var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' missing");
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(connStr, new MySqlServerVersion(new Version(8, 0, 36))));

// ---------- Dependency Injection ----------
builder.Services.AddScoped<IComponentRepository, ComponentRepository>();
builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IComponentService, ComponentService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<IQuizService, QuizService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
// Strategy: اختيار سياسة النجاح من الإعدادات. الافتراضي AllCorrect (BR-12: 5/5).
var minPassScore = builder.Configuration.GetValue<int?>("Quiz:MinPassScore");
if (minPassScore.HasValue)
    builder.Services.AddSingleton<IPassPolicy>(new ThresholdPassPolicy(minPassScore.Value));
else
    builder.Services.AddSingleton<IPassPolicy, AllCorrectPassPolicy>();

// ---------- JWT ----------
var jwt = builder.Configuration.GetSection("Jwt");
var jwtKey = jwt["Key"] ?? throw new InvalidOperationException("Jwt:Key missing");
if (jwtKey.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt["Issuer"],
            ValidateAudience = true, ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

// ---------- Controllers (خطأ الـ validation بنفس صيغة الأخطاء الموحدة) ----------
builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
    o.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(
        new { error = new { code = "VALIDATION_ERROR", message = "Invalid request data." } }));

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization", Type = SecuritySchemeType.Http,
        Scheme = "bearer", BearerFormat = "JWT", In = ParameterLocation.Header
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
          Array.Empty<string>() }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AdminPanel", policy =>
    {
        // Only needed when the panel is opened from a separate dev server (e.g. VS Code Live Server).
        // The Docker "web" service serves the panel and the API from one origin, so it needs no CORS.
        policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// ---------- Migrations + Seed ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseStartup.MigrateWithRetryAsync(db, app.Logger);
    await DbSeeder.SeedAsync(db, app.Configuration);
}

// ---------- Pipeline ----------
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AdminPanel");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Used by the Docker health check: healthy only when the database can be reached.
app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok(new { status = "healthy" }) : Results.StatusCode(503))
    .ExcludeFromDescription();

app.Run();

// Lets the integration tests start the real application (WebApplicationFactory<Program>).
public partial class Program { }
