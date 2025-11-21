using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;
using ProyectoLoginOTP.Api.Models;
using ProyectoLoginOTP.Api.Services;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

// DTOs
public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class UsuarioRegistroRequest
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    // Cambiado el nombre del campo en DTO no es obligatorio, pero aquí se asume que contiene la contraseña en claro
    public string PasswordHash { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string Rol { get; set; } = "docente";
}

public class ResetPasswordRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class VerifyOtpRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

public class EnviarOtpRequest
{
    public string Email { get; set; } = string.Empty;
}

public class UsernameRequest
{
    public string Username { get; set; } = string.Empty;
}

public class UsuarioView
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = "docente";
    public bool Activo { get; set; }
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }
}

public class UpdateUserRequest
{
    public string? NombreCompleto { get; set; }
    public string? Rol { get; set; }
    public bool? Activo { get; set; }
}

// NUEVOS DTOs PARA CONTRASEÑA TEMPORAL
public class UsuarioRegistroAdminRequest
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = "docente";
}

public class CambiarPasswordRequest
{
    public string Username { get; set; } = string.Empty;
    public string PasswordActual { get; set; } = string.Empty;
    public string PasswordNueva { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
public class UsuariosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OtpService _otpService;
    private readonly EmailService _emailService;
    private readonly JwtService _jwtService;

    public UsuariosController(AppDbContext context, OtpService otpService, EmailService emailService, JwtService jwtService)
    {
        _context = context;
        _otpService = otpService;
        _emailService = emailService;
        _jwtService = jwtService;
    }

    // POST api/Usuarios/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            if (request == null) return BadRequest("Datos requeridos");

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Username == request.Username && u.Activo);

            if (usuario == null)
                return Unauthorized("Usuario no encontrado");

            var passwordHasher = new PasswordHasher<Usuario>();
            var verifyResult = PasswordVerificationResult.Failed;
            try
            {
                verifyResult = passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.Password);
            }
            catch
            {
                verifyResult = PasswordVerificationResult.Failed;
            }

            bool passwordValido = verifyResult != PasswordVerificationResult.Failed;

            if (!passwordValido)
            {
                if (VerifyPasswordLegacy(request.Password, usuario.PasswordHash))
                {
                    usuario.PasswordHash = passwordHasher.HashPassword(usuario, request.Password);
                    usuario.FechaActualizacion = DateTime.UtcNow;
                    _context.Update(usuario);
                    await _context.SaveChangesAsync();
                    passwordValido = true;
                }
            }

            if (!passwordValido)
                return Unauthorized("Contraseña incorrecta");

            // Generar y enviar OTP siempre que el login sea exitoso
            try
            {
                var otp = _otpService.GenerateOtp(usuario.Email ?? usuario.Username);
                _emailService.SendOtpEmail(usuario.Email, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enviando OTP en login: {ex.Message}");
                return StatusCode(500, $"No se pudo enviar OTP al correo configurado: {ex.Message}");
            }

            // Devuelve flag requiereCambioPassword para que el cliente sepa si debe forzar cambio
            return Ok(new
            {
                success = true,
                message = "Login exitoso - OTP enviado",
                username = usuario.Username,
                email = usuario.Email,
                role = usuario.Rol,
                nombre = usuario.NombreCompleto,
                requiereCambioPassword = usuario.RequiereCambioPassword
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Enviar OTP por username (útil para login desde clientes que no tienen el email)
    [HttpPost("enviar-otp-login")]
    public async Task<IActionResult> EnviarOtpPorUsername([FromBody] UsernameRequest req)
    {
        try
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Username)) return BadRequest("Username requerido");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Username == req.Username && u.Activo);
            if (usuario == null) return NotFound("Usuario no encontrado");

            var otp = _otpService.GenerateOtp(usuario.Email ?? usuario.Username);
            try
            {
                _emailService.SendOtpEmail(usuario.Email, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enviando OTP por username: {ex.Message}");
                return StatusCode(500, $"Error enviando OTP: {ex.Message}");
            }

            return Ok(new { success = true, mensaje = "OTP enviado" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // POST api/Usuarios/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UsuarioRegistroRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest("Datos de registro requeridos.");

            if (string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.PasswordHash) ||
                string.IsNullOrWhiteSpace(request.NombreCompleto))
            {
                return BadRequest("Todos los campos son obligatorios.");
            }

            var existe = await _context.Usuarios
                .AnyAsync(u => u.Username == request.Username || u.Email == request.Email);

            if (existe)
                return Conflict("El nombre de usuario o email ya está en uso.");

            var nuevo = new Usuario
            {
                NombreCompleto = request.NombreCompleto,
                Username = request.Username,
                Email = request.Email,
                PasswordHash = string.Empty,
                Activo = request.Activo,
                Rol = string.IsNullOrWhiteSpace(request.Rol) ? "docente" : request.Rol,
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow,
                // Hacer que el registro normal también requiera cambio de contraseña en el primer login
                RequiereCambioPassword = true
            };

            var hasher = new PasswordHasher<Usuario>();
            nuevo.PasswordHash = hasher.HashPassword(nuevo, request.PasswordHash);

            _context.Usuarios.Add(nuevo);
            await _context.SaveChangesAsync();

            // Enviar email de bienvenida con las credenciales proporcionadas (opcional)
            try
            {
                _emailService.SendWelcomeEmail(nuevo.Email, nuevo.Username, request.PasswordHash);
            }
            catch (Exception emailEx)
            {
                Console.WriteLine($"Error enviando email de bienvenida: {emailEx.Message}");
            }

            return Ok(new { success = true, mensaje = "Usuario creado correctamente", usuarioId = nuevo.Id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // POST api/Usuarios/register-admin (SOLO para admin)
    [HttpPost("register-admin")]
    public async Task<IActionResult> RegisterByAdmin([FromBody] UsuarioRegistroAdminRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest("Datos de registro requeridos.");

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.NombreCompleto))
            {
                return BadRequest("Nombre, usuario y email son obligatorios.");
            }

            var existe = await _context.Usuarios.AnyAsync(u => u.Username == request.Username || u.Email == request.Email);
            if (existe) return Conflict("El nombre de usuario o email ya está en uso.");

            // Generar contraseña temporal segura
            var temporaryPassword = GenerateTemporaryPassword();

            var nuevo = new Usuario
            {
                NombreCompleto = request.NombreCompleto,
                Username = request.Username,
                Email = request.Email,
                PasswordHash = string.Empty,
                Activo = true,
                Rol = string.IsNullOrWhiteSpace(request.Rol) ? "docente" : request.Rol,
                RequiereCambioPassword = true,
                FechaExpiracionTemp = DateTime.UtcNow.AddDays(1), // Expira en 24 horas
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow
            };

            var hasher = new PasswordHasher<Usuario>();
            nuevo.PasswordHash = hasher.HashPassword(nuevo, temporaryPassword);

            _context.Usuarios.Add(nuevo);
            await _context.SaveChangesAsync();

            // Enviar email de bienvenida con contraseña temporal
            try
            {
                _emailService.SendWelcomeEmail(nuevo.Email, nuevo.Username, temporaryPassword);
            }
            catch (Exception emailEx)
            {
                // Logear error pero no fallar el registro
                Console.WriteLine($"Error enviando email de bienvenida: {emailEx.Message}");
            }

            // Nota: NO enviar OTP aquí. El OTP se debe generar y enviar durante el flujo de login
            // para que el código enviado corresponda al intento de acceso más reciente. Enviar
            // OTP en el registro puede causar confusiones si el usuario solicita otro código al
            // iniciar sesión.

            return Ok(new
            {
                success = true,
                mensaje = "Usuario creado correctamente",
                usuarioId = nuevo.Id,
                aviso = "Se ha enviado la contraseña temporal por email"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error al crear usuario: {ex.Message}");
        }
    }

    // PUT api/Usuarios/cambiar-password (para usuario normal)
    [HttpPut("cambiar-password")]
    public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordRequest request)
    {
        try
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Username == request.Username && u.Activo);

            if (usuario == null) return NotFound("Usuario no encontrado");

            // Verificar contraseña actual
            var passwordHasher = new PasswordHasher<Usuario>();
            var verifyResult = passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.PasswordActual);

            if (verifyResult == PasswordVerificationResult.Failed)
                return Unauthorized("Contraseña actual incorrecta");

            // Actualizar contraseña
            usuario.PasswordHash = passwordHasher.HashPassword(usuario, request.PasswordNueva);
            usuario.RequiereCambioPassword = false;
            usuario.FechaExpiracionTemp = null;
            usuario.FechaActualizacion = DateTime.UtcNow;

            _context.Usuarios.Update(usuario);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, mensaje = "Contraseña actualizada correctamente" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error al cambiar contraseña: {ex.Message}");
        }
    }

    // GET api/Usuarios/all
    [HttpGet("all")]
    public async Task<IActionResult> GetAllUsers()
    {
        try
        {
            var usuarios = await _context.Usuarios
                .Select(u => new UsuarioView
                {
                    Id = u.Id,
                    NombreCompleto = u.NombreCompleto,
                    Username = u.Username,
                    Email = u.Email,
                    Rol = u.Rol,
                    Activo = u.Activo,
                    FechaCreacion = u.FechaCreacion,
                    FechaActualizacion = u.FechaActualizacion
                })
                .ToListAsync();

            return Ok(usuarios);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // PUT api/Usuarios/update/{id}
    [HttpPut("update/{id}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest req)
    {
        try
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return NotFound("Usuario no encontrado");

            if (!string.IsNullOrWhiteSpace(req.NombreCompleto))
                usuario.NombreCompleto = req.NombreCompleto;

            if (!string.IsNullOrWhiteSpace(req.Rol))
                usuario.Rol = req.Rol;

            if (req.Activo.HasValue)
                usuario.Activo = req.Activo.Value;

            usuario.FechaActualizacion = DateTime.UtcNow;

            _context.Usuarios.Update(usuario);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, mensaje = "Usuario actualizado" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Enviar OTP numérico (login)
    [HttpPost("enviar-otp")]
    public async Task<IActionResult> EnviarOtp([FromBody] EnviarOtpRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email requerido");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email && u.Activo);
            if (usuario == null)
                return NotFound("Usuario no encontrado");

            var otp = _otpService.GenerateOtp(request.Email);

            try
            {
                _emailService.SendOtpEmail(request.Email, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enviando OTP: {ex.Message}");
                return StatusCode(500, $"Error enviando OTP: {ex.Message}");
            }

            return Ok(new { success = true, mensaje = "OTP enviado" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Enviar OTP alfanumérico para recuperación
    [HttpPost("enviar-otp-recuperacion")]
    public async Task<IActionResult> EnviarOtpRecuperacion([FromBody] EnviarOtpRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email requerido");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email && u.Activo);
            if (usuario == null)
                return NotFound("Usuario no encontrado");

            var otp = _otpService.GenerateOtp(request.Email); // 6 dígitos numéricos

            try
            {
                _emailService.SendPasswordRecoveryEmail(request.Email, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enviando OTP: {ex.Message}");
                return StatusCode(500, $"Error enviando OTP: {ex.Message}");
            }

            return Ok(new { success = true, mensaje = "OTP de recuperación enviado" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Verificar OTP (login)
    [HttpPost("verificar-otp")]
    public async Task<IActionResult> VerificarOtp([FromBody] VerifyOtpRequest request)
    {
        try
        {
            if (request == null) return BadRequest("Datos requeridos");

            if (!_otpService.VerifyOtp(request.Email, request.Otp))
                return BadRequest("OTP incorrecto o expirado");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email && u.Activo);
            if (usuario == null) return NotFound("Usuario no encontrado");

            var token = _jwtService.GenerateToken(usuario.Username, usuario.Email);

            return Ok(new
            {
                message = "OTP válido",
                token = token,
                usuario = new
                {
                    username = usuario.Username,
                    nombreCompleto = usuario.NombreCompleto,
                    role = usuario.Rol
                },
                requiereCambioPassword = usuario.RequiereCambioPassword
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Verificar OTP recuperación
    [HttpPost("verificar-otp-recuperacion")]
    public IActionResult VerificarOtpRecuperacion([FromBody] VerifyOtpRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Otp))
            return BadRequest("Email y OTP requeridos");

        if (_otpService.VerifyOtp(req.Email, req.Otp))
            return Ok(new { success = true, mensaje = "OTP válido" });

        return BadRequest("OTP incorrecto o expirado");
    }

    // Reset de contraseña
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.NewPassword) || string.IsNullOrWhiteSpace(req.Otp))
                return BadRequest("Datos incompletos");

            if (!_otpService.VerifyOtp(req.Email, req.Otp))
                return BadRequest("OTP incorrecto o expirado");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == req.Email && u.Activo);
            if (usuario == null) return NotFound("Usuario no encontrado");

            var hasher = new PasswordHasher<Usuario>();
            usuario.PasswordHash = hasher.HashPassword(usuario, req.NewPassword);
            usuario.RequiereCambioPassword = false;
            usuario.FechaExpiracionTemp = null;
            usuario.FechaActualizacion = DateTime.UtcNow;
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, mensaje = "Contraseña actualizada" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Obtener rol por username o email
    [HttpGet("obtener-rol")]
    public async Task<IActionResult> ObtenerRol([FromQuery] string? username, [FromQuery] string? email)
    {
        try
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => (username != null && u.Username == username) || (email != null && u.Email == email));

            if (usuario == null) return NotFound(new { success = false, mensaje = "Usuario no encontrado" });

            return Ok(new { success = true, rol = usuario.Rol });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }

    // Helper para generar contraseña temporal
    private string GenerateTemporaryPassword()
    {
        const string mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string minusculas = "abcdefghjkmnpqrstuvwxyz";
        const string numeros = "23456789";
        const string especiales = "!@#$%&*";

        var random = new Random();
        var password = new char[8];

        // Asegurar al menos un carácter de cada tipo
        password[0] = mayusculas[random.Next(mayusculas.Length)];
        password[1] = minusculas[random.Next(minusculas.Length)];
        password[2] = numeros[random.Next(numeros.Length)];
        password[3] = especiales[random.Next(especiales.Length)];

        // Resto de caracteres aleatorios
        var todosCaracteres = mayusculas + minusculas + numeros + especiales;
        for (int i = 4; i < 8; i++)
        {
            password[i] = todosCaracteres[random.Next(todosCaracteres.Length)];
        }

        // Mezclar los caracteres
        return new string(password.OrderBy(x => random.Next()).ToArray());
    }

    // -------------------------
    // Helpers / legacy support
    // -------------------------
    private string HashPasswordLegacy(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    private bool VerifyPasswordLegacy(string inputPassword, string storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
            return false;

        if (storedHash.Length >= 43 && storedHash.EndsWith("="))
        {
            var inputHash = HashPasswordLegacy(inputPassword);
            return inputHash == storedHash;
        }

        return inputPassword == storedHash;
    }
}