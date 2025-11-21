using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Models;
using ProyectoLoginOTP.Api.Data;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocenteController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DocenteController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("mi-asistencia/{usuarioId}")]
        public async Task<ActionResult> GetMiAsistencia(int usuarioId)
        {
            var usuario = await _context.Usuarios.FindAsync(usuarioId);
            if (usuario == null) return NotFound();

            // Datos de ejemplo - en sistema real consultarías tabla Asistencias
            var asistencias = new[]
            {
                new { Fecha = DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd"), Estado = "presente", HoraEntrada = "07:30", Bloque = "A" },
                new { Fecha = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), Estado = "retraso", HoraEntrada = "08:15", Bloque = "A" },
                new { Fecha = DateTime.Today.ToString("yyyy-MM-dd"), Estado = "pendiente", HoraEntrada = "", Bloque = "" }
            };

            return Ok(new
            {
                docente = usuario.NombreCompleto,
                asistencias
            });
        }

        // Método cambiado a síncrono para evitar la advertencia CS1998 (async sin await).
        [HttpPost("solicitar-permiso")]
        public ActionResult SolicitarPermiso([FromBody] SolicitudPermisoRequest request)
        {
            // En sistema real, guardar en tabla SolicitudesPermiso
            return Ok(new
            {
                success = true,
                mensaje = "Solicitud de permiso enviada para revisión",
                fechaSolicitud = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                estado = "pendiente"
            });
        }

        [HttpGet("mi-perfil/{usuarioId}")]
        public async Task<ActionResult> GetMiPerfil(int usuarioId)
        {
            var usuario = await _context.Usuarios
                .Where(u => u.Id == usuarioId)
                .Select(u => new {
                    u.Id,
                    u.NombreCompleto,
                    u.Username,
                    u.Email,
                    u.Rol,
                    u.FechaCreacion
                })
                .FirstOrDefaultAsync();

            if (usuario == null) return NotFound();

            return Ok(usuario);
        }
    }

    public class SolicitudPermisoRequest
    {
        public int UsuarioId { get; set; }

        // Evitar advertencias CS8618 inicializando con string vacío
        public string FechaPermiso { get; set; } = string.Empty;
        public string Motivo { get; set; } = string.Empty;
        public string Comentarios { get; set; } = string.Empty;
    }
}