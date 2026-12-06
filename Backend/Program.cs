using Microsoft.EntityFrameworkCore;
using Backend.Infrastructure.Database;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Backend.Infrastructure.Database.Repositories;
using Backend.Core.Interfaces;
using Backend.Core.Services;

LoadDotEnvFile(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHttpClient();

builder.Services.AddOpenApi();

var frontendUrl = builder.Configuration["Urls:FrontendUrl"] ?? throw new InvalidOperationException("Frontend URL is not configured in appsettings.json");

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev",
        policy => policy.WithOrigins(frontendUrl)
                        .AllowAnyHeader()
                        .AllowAnyMethod());
});

// Register the Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string 'ConnectionStrings:DefaultConnection' is not configured. " +
        "Set 'ConnectionStrings__DefaultConnection' in Backend/.env, via 'dotnet user-secrets', or via environment variables.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure C# to validate Supabase Asymmetric JWTs automatically
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var validIssuer = builder.Configuration["Jwt:ValidIssuer"];
        var authority = builder.Configuration["Jwt:Authority"];

        // Tell ASP.NET Core to automatically fetch the public keys from Supabase! No secret needed.
        options.Authority = authority;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,

            // Validate the Audience
            ValidateAudience = true,
            ValidAudience = "authenticated",

            // Ensure the token actually came from your specific project
            ValidateIssuer = true,
            ValidIssuer = validIssuer
        };
    });

builder.Services.AddAuthorization();

// Register Services
builder.Services.AddScoped<ICandidateService, CandidateService>();
builder.Services.AddScoped<IPartyService, PartyService>();
builder.Services.AddScoped<IElectionService, ElectionService>();
builder.Services.AddScoped<INewsService, NewsService>();
builder.Services.AddScoped<ILawSummaryService, LawSummaryService>();
builder.Services.AddScoped<IPromiseService, PromiseService>();

// Register Repositories
builder.Services.AddScoped<ICandidateRepository, CandidateRepository>();
builder.Services.AddScoped<IPartyRepository, PartyRepository>();
builder.Services.AddScoped<IElectionRepository, ElectionRepository>();
builder.Services.AddScoped<INewsRepository, NewsRepository>();
builder.Services.AddScoped<IPromiseRepository, PromiseRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Force HTTPS in production
    app.UseHttpsRedirection();
}

// Enable the policy right away
app.UseCors("AllowAngularDev");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => "API is live and running!");
app.Run();

static void LoadDotEnvFile(string filePath)
{
    if (!File.Exists(filePath)) return;

    foreach (var rawLine in File.ReadAllLines(filePath))
    {
        var line = rawLine.Trim();
        if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0) continue;

        var key = line[..separatorIndex].Trim();
        var value = line[(separatorIndex + 1)..].Trim();

        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
        {
            value = value[1..^1];
        }

        if (!string.IsNullOrEmpty(key) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}