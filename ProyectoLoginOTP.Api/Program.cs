using ProyectoLoginOTP.Api.Data;
using ProyectoLoginOTP.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;  
using Microsoft.AspNetCore.Identity;
using ProyectoLoginOTP.Api.Models;
using Microsoft.Extensions.FileProviders;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    // Don't bind Kestrel to 5173 (frontend dev server) to avoid port conflicts with Vite.
    // Keep HTTPS for API and Swagger on 7158.
    options.ListenLocalhost(7158, listenOptions => listenOptions.UseHttps()); // HTTPS for API and Swagger
});

// CORS: allow the frontend dev server origin (both http and https variants)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "https://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
 
builder.Services.AddControllers();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new Exception("SecretKey no configurada");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<OtpService>();
builder.Services.AddTransient<EmailService>();
builder.Services.AddScoped<JwtService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseRouting();
app.UseCors("AllowFrontend");
app.UseSwagger();
app.UseSwaggerUI();

// If a built frontend exists (FrontendWeb/dist) serve it as static files so the solution can be packaged
try
{
    var contentRoot = builder.Environment.ContentRootPath; // typically the API project folder
    // Expect frontend folder to be sibling of API project folder
    var possibleFrontendDist = Path.GetFullPath(Path.Combine(contentRoot, "..", "FrontendWeb", "dist"));
    if (!Directory.Exists(possibleFrontendDist))
    {
        // also check alternative folder name
        possibleFrontendDist = Path.GetFullPath(Path.Combine(contentRoot, "..", "frontpeticion", "dist"));
    }

    if (Directory.Exists(possibleFrontendDist))
    {
        var fileProvider = new PhysicalFileProvider(possibleFrontendDist);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = fileProvider });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = fileProvider });

        // Map fallback to index.html for SPA routing
        app.MapFallbackToFile("{*path}", Path.Combine(possibleFrontendDist, "index.html"));
    }
}
catch
{
    // ignore errors while trying to serve static front-end
}

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
       
        try
        {
            db.Database.Migrate();
            logger.LogInformation("Migraciones aplicadas.");
        }
        catch (InvalidOperationException invEx) when (invEx.Message.Contains("PendingModelChangesWarning") || invEx.Message.Contains("pending changes"))
        {
            logger.LogWarning(invEx, "Hay cambios pendientes en el modelo. Se usa EnsureCreated() como fallback temporal.");
            db.Database.EnsureCreated();
        }

        try
        {
            db.Database.ExecuteSqlRaw("UPDATE Usuarios SET FechaCreacion = GETDATE() WHERE FechaCreacion IS NULL");
            db.Database.ExecuteSqlRaw("UPDATE Usuarios SET FechaActualizacion = GETDATE() WHERE FechaActualizacion IS NULL");
            logger.LogInformation("Registros con fechas NULL actualizados.");
        }
        catch (Exception exUpdate)
        {
            logger.LogWarning(exUpdate, "No se pudo ejecutar el UPDATE de fechas (revise esquema/privilegios).");
        }

        if (!scope.ServiceProvider.GetRequiredService<AppDbContext>().Usuarios.Any())
        {
            var hasher = new PasswordHasher<Usuario>();
            var user = new Usuario
            {
                NombreCompleto = "Administrador",
                Username = "admin",
                Email = "admin@local",
                PasswordHash = string.Empty,
                Rol = "admin",
                Activo = true,
                FechaCreacion = DateTime.Now,
                FechaActualizacion = DateTime.Now
            };
            user.PasswordHash = hasher.HashPassword(user, "Admin123!");
            db.Usuarios.Add(user);
            db.SaveChanges();
            logger.LogInformation("Usuario de prueba 'admin' creado (password: Admin123!).");
        }
    }
    catch (Exception ex)
    {
        scope.ServiceProvider.GetRequiredService<ILogger<Program>>().LogError(ex, "Error al aplicar migraciones / crear la base de datos.");
    }
}

// Re-enable HTTPS redirection so https://localhost:7158 works with a trusted dev certificate
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Open Swagger UI once after the application has started (configurable via AutoOpenSwagger setting).
var swaggerUrl = "https://localhost:7158/swagger/index.html";
var autoOpen = builder.Configuration.GetValue<bool>("AutoOpenSwagger", true);
if (autoOpen)
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = swaggerUrl,
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch
        {
            // ignore failures to open browser
        }
    });
}

app.Run();