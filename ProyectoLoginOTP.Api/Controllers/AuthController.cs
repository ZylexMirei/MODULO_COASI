using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Models;
using ProyectoLoginOTP.Api.Data;
using Microsoft.AspNetCore.Identity;


namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login([FromBody] AuthLoginRequest request)
        {
            try
            {
                var usuario = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.Username == request.Username && u.Activo);

                if (usuario == null)
                    return Ok(new { success = false, mensaje = "Usuario no encontrado" });

                var hasher = new PasswordHasher<Usuario>();
                var storedHash = usuario.PasswordHash ?? string.Empty;

                // Intentar verificación estándar (hash)
                var verify = hasher.VerifyHashedPassword(usuario, storedHash, request.Password);
                if (verify == PasswordVerificationResult.Success || verify == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    var token = $"token-{usuario.Id}-{usuario.Rol}";
                    return Ok(new { success = true, token, rol = usuario.Rol, nombre = usuario.NombreCompleto, usuarioId = usuario.Id, mensaje = "Login exitoso" });
                }

                // Fallback: contraseña almacenada en texto plano (migración en caliente)
                if (!string.IsNullOrEmpty(storedHash) && storedHash == request.Password)
                {
                    // Re-hashear la contraseña y guardar
                    usuario.PasswordHash = hasher.HashPassword(usuario, request.Password);
                    usuario.FechaActualizacion = DateTime.Now;
                    _context.Usuarios.Update(usuario);
                    await _context.SaveChangesAsync();

                    var token = $"token-{usuario.Id}-{usuario.Rol}";
                    return Ok(new { success = true, token, rol = usuario.Rol, nombre = usuario.NombreCompleto, usuarioId = usuario.Id, mensaje = "Login exitoso (contraseña migrada a hash)" });
                }

                return Ok(new { success = false, mensaje = "Contraseña incorrecta" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, mensaje = $"Error: {ex.Message}" });
            }
        }

        [HttpPost("verify-otp")]
        public ActionResult VerifyOtp()
        {
            return Ok(new { success = true, mensaje = "OTP no requerido" });
        }
    }

    public class AuthLoginRequest
    {
        public required string Username { get; set; }
        public required string Password { get; set; }
    }
}