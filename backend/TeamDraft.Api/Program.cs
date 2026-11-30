using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using TeamDraft.Api.Auth;
using TeamDraft.Api.Data;
using TeamDraft.Api.Services;
using TeamDraft.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TeamDraft API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Introduce el token JWT así: Bearer {tu token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement {
            {
                new OpenApiSecurityScheme {
                    Reference = new OpenApiReference {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});
// La versión se configura explícitamente para evitar abrir una conexión MySQL
// durante el registro de servicios y controlar mejor los arranques en frío.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection.");
}

var mysqlVersionText = builder.Configuration["Database:MySqlVersion"] ?? "8.0.36";
if (!Version.TryParse(mysqlVersionText, out var mysqlVersion))
{
    throw new InvalidOperationException("Database:MySqlVersion debe ser una versión válida, por ejemplo 8.0.36.");
}

// Mantener transacciones explicitas (registro, picks, administracion).
// EnableRetryOnFailure entra en conflicto con BeginTransactionAsync si no se ejecuta
// la unidad transaccional completa con CreateExecutionStrategy().
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(
    connectionString,
    new MySqlServerVersion(mysqlVersion)
));
builder.Services.AddControllers();
var allowedOrigins = builder.Configuration["Frontend:AllowedOrigins"]
    ?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
    ?? (builder.Environment.IsDevelopment() ? new[] { "http://localhost:5173" } : Array.Empty<string>());

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Falta Frontend:AllowedOrigins en producción.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt")
);

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
// En local se mantienen las fotos existentes. En producción, Cloudinary
// evita que se pierdan al suspenderse o reiniciarse el servidor gratuito.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<IPhotoService, PhotoService>();
}
else
{
    builder.Services.AddHttpClient<IPhotoService, CloudinaryPhotoService>();
}

var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>() ?? throw new InvalidOperationException(
        "Jwt settings are not configured."
    );

if (string.IsNullOrWhiteSpace(jwtSettings.Key) ||
    Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
{
    throw new InvalidOperationException("Jwt:Key debe contener al menos 32 bytes UTF-8.");
}

var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = key,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();

    // Una base de datos nueva en Aiven necesita las tablas antes del seeder.
    // En desarrollo no se fuerzan migraciones sobre la base local existente.
    if (!app.Environment.IsDevelopment())
    {
        await context.Database.MigrateAsync();
    }

    await DbSeeder.SeedAdminAsync(
        context,
        passwordService,
        app.Configuration["BootstrapAdmin:Password"]);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Comprobación ligera de que el contenedor acepta peticiones HTTP.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();