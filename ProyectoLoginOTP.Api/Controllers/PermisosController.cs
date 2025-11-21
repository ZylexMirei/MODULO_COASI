using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;
using ProyectoLoginOTP.Api.Models;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PermisosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PermisosController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Permisos
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Permiso>>> GetPermisos()
        {
            try
            {
                var permisos = await _context.Permisos
                    .Include(p => p.Docente)
                    .OrderByDescending(p => p.FechaSolicitud)
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener permisos: {ex.Message}");
            }
        }

        // GET: api/Permisos/docente/5
        [HttpGet("docente/{docenteId}")]
        public async Task<ActionResult<IEnumerable<Permiso>>> GetPermisosByDocente(int docenteId)
        {
            try
            {
                var permisos = await _context.Permisos
                    .Where(p => p.DocenteId == docenteId)
                    .OrderByDescending(p => p.FechaSolicitud)
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener permisos del docente: {ex.Message}");
            }
        }

        // GET: api/Permisos/pendientes
        [HttpGet("pendientes")]
        public async Task<ActionResult<IEnumerable<Permiso>>> GetPermisosPendientes()
        {
            try
            {
                var permisos = await _context.Permisos
                    .Where(p => p.Estado == "Pendiente")
                    .Include(p => p.Docente)
                    .OrderBy(p => p.FechaSolicitud)
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener permisos pendientes: {ex.Message}");
            }
        }

        // GET: api/Permisos/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Permiso>> GetPermiso(int id)
        {
            try
            {
                var permiso = await _context.Permisos
                    .Include(p => p.Docente)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (permiso == null)
                    return NotFound("Permiso no encontrado");

                return Ok(permiso);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener permiso: {ex.Message}");
            }
        }

        // POST: api/Permisos
        [HttpPost]
        public async Task<ActionResult<Permiso>> CreatePermiso([FromBody] PermisoCreateRequest request)
        {
            try
            {
                if (request == null) return BadRequest("Datos del permiso requeridos");

                // Validar que el docente existe
                var docente = await _context.Usuarios.FindAsync(request.DocenteId);
                if (docente == null)
                    return NotFound("Docente no encontrado");

                var permiso = new Permiso
                {
                    DocenteId = request.DocenteId,
                    TipoPermiso = request.TipoPermiso,
                    FechaInicio = request.FechaInicio,
                    FechaFin = request.FechaFin,
                    Motivo = request.Motivo,
                    FechaSolicitud = DateTime.UtcNow,
                    Estado = "Pendiente"
                };

                _context.Permisos.Add(permiso);
                await _context.SaveChangesAsync(); // ← Aquí está fallando

                return CreatedAtAction(nameof(GetPermiso), new { id = permiso.Id }, permiso);
            }
            catch (Exception ex)
            {
                // MOSTRAR ERROR COMPLETO
                return StatusCode(500, $"Error al crear permiso: {ex.Message}\nInner: {ex.InnerException?.Message}");
            }
        }
        // PUT: api/Permisos/aprobar/5
        [HttpPut("aprobar/{id}")]
        public async Task<IActionResult> AprobarPermiso(int id, [FromBody] AprobarPermisoRequest request)
        {
            try
            {
                var permiso = await _context.Permisos.FindAsync(id);
                if (permiso == null)
                    return NotFound("Permiso no encontrado");

                permiso.Estado = "Aprobado";
                permiso.Observaciones = request.Observaciones;
                permiso.FechaAprobacion = DateTime.UtcNow;
                permiso.AprobadoPor = request.DirectorId;

                _context.Permisos.Update(permiso);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Permiso aprobado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al aprobar permiso: {ex.Message}");
            }
        }

        // PUT: api/Permisos/rechazar/5
        [HttpPut("rechazar/{id}")]
        public async Task<IActionResult> RechazarPermiso(int id, [FromBody] RechazarPermisoRequest request)
        {
            try
            {
                var permiso = await _context.Permisos.FindAsync(id);
                if (permiso == null)
                    return NotFound("Permiso no encontrado");

                permiso.Estado = "Rechazado";
                permiso.Observaciones = request.Observaciones;
                permiso.FechaAprobacion = DateTime.UtcNow;
                permiso.AprobadoPor = request.DirectorId;

                _context.Permisos.Update(permiso);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Permiso rechazado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al rechazar permiso: {ex.Message}");
            }
        }

        // DELETE: api/Permisos/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePermiso(int id)
        {
            try
            {
                var permiso = await _context.Permisos.FindAsync(id);
                if (permiso == null)
                    return NotFound("Permiso no encontrado");

                _context.Permisos.Remove(permiso);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Permiso eliminado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar permiso: {ex.Message}");
            }
        }
    }

    // DTOs para requests
    public class PermisoCreateRequest
    {
        public int DocenteId { get; set; }
        public string TipoPermiso { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string Motivo { get; set; } = string.Empty;
    }

    public class AprobarPermisoRequest
    {
        public int DirectorId { get; set; }
        public string? Observaciones { get; set; }
    }

    public class RechazarPermisoRequest
    {
        public int DirectorId { get; set; }
        public string Observaciones { get; set; } = string.Empty;
    }
}