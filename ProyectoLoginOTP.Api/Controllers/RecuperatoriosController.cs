using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;
using ProyectoLoginOTP.Api.Models;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RecuperatoriosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RecuperatoriosController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Recuperatorios
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Recuperatorio>>> GetRecuperatorios()
        {
            try
            {
                var recuperatorios = await _context.Recuperatorios
                    .Include(r => r.Docente)
                    .Include(r => r.Permiso)
                    .OrderByDescending(r => r.FechaRecuperatorio)
                    .ToListAsync();

                return Ok(recuperatorios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener recuperatorios: {ex.Message}");
            }
        }

        // GET: api/Recuperatorios/programados
        [HttpGet("programados")]
        public async Task<ActionResult<IEnumerable<Recuperatorio>>> GetRecuperatoriosProgramados()
        {
            try
            {
                var hoy = DateTime.Today;
                var recuperatorios = await _context.Recuperatorios
                    .Include(r => r.Docente)
                    .Include(r => r.Permiso)
                    .Where(r => r.FechaRecuperatorio >= hoy && r.Estado == "Programado")
                    .OrderBy(r => r.FechaRecuperatorio)
                    .ThenBy(r => r.HoraInicio)
                    .ToListAsync();

                return Ok(recuperatorios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener recuperatorios programados: {ex.Message}");
            }
        }

        // GET: api/Recuperatorios/docente/5
        [HttpGet("docente/{docenteId}")]
        public async Task<ActionResult<IEnumerable<Recuperatorio>>> GetRecuperatoriosByDocente(int docenteId)
        {
            try
            {
                var recuperatorios = await _context.Recuperatorios
                    .Include(r => r.Permiso)
                    .Where(r => r.DocenteId == docenteId)
                    .OrderByDescending(r => r.FechaRecuperatorio)
                    .ToListAsync();

                return Ok(recuperatorios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener recuperatorios del docente: {ex.Message}");
            }
        }

        // GET: api/Recuperatorios/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Recuperatorio>> GetRecuperatorio(int id)
        {
            try
            {
                var recuperatorio = await _context.Recuperatorios
                    .Include(r => r.Docente)
                    .Include(r => r.Permiso)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (recuperatorio == null)
                    return NotFound("Recuperatorio no encontrado");

                return Ok(recuperatorio);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener recuperatorio: {ex.Message}");
            }
        }

        // POST: api/Recuperatorios
        [HttpPost]
        public async Task<ActionResult<Recuperatorio>> CreateRecuperatorio([FromBody] RecuperatorioCreateRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Datos del recuperatorio requeridos");

                // Validar que el permiso existe
                var permiso = await _context.Permisos.FindAsync(request.PermisoId);
                if (permiso == null)
                    return NotFound("Permiso no encontrado");

                // Validar que el docente existe
                var docente = await _context.Usuarios.FindAsync(request.DocenteId);
                if (docente == null)
                    return NotFound("Docente no encontrado");

                var recuperatorio = new Recuperatorio
                {
                    PermisoId = request.PermisoId,
                    DocenteId = request.DocenteId,
                    FechaRecuperatorio = request.FechaRecuperatorio,
                    HoraInicio = request.HoraInicio,
                    HoraFin = request.HoraFin,
                    Aula = request.Aula,
                    Estado = "Programado",
                    Observaciones = request.Observaciones
                };

                _context.Recuperatorios.Add(recuperatorio);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetRecuperatorio), new { id = recuperatorio.Id }, recuperatorio);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear recuperatorio: {ex.Message}");
            }
        }

        // PUT: api/Recuperatorios/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRecuperatorio(int id, [FromBody] RecuperatorioUpdateRequest request)
        {
            try
            {
                var recuperatorio = await _context.Recuperatorios.FindAsync(id);
                if (recuperatorio == null)
                    return NotFound("Recuperatorio no encontrado");

                recuperatorio.FechaRecuperatorio = request.FechaRecuperatorio;
                recuperatorio.HoraInicio = request.HoraInicio;
                recuperatorio.HoraFin = request.HoraFin;
                recuperatorio.Aula = request.Aula;
                recuperatorio.Observaciones = request.Observaciones;

                _context.Recuperatorios.Update(recuperatorio);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Recuperatorio actualizado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar recuperatorio: {ex.Message}");
            }
        }

        // PUT: api/Recuperatorios/completar/5
        [HttpPut("completar/{id}")]
        public async Task<IActionResult> CompletarRecuperatorio(int id)
        {
            try
            {
                var recuperatorio = await _context.Recuperatorios.FindAsync(id);
                if (recuperatorio == null)
                    return NotFound("Recuperatorio no encontrado");

                recuperatorio.Estado = "Realizado";
                _context.Recuperatorios.Update(recuperatorio);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Recuperatorio marcado como realizado" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al completar recuperatorio: {ex.Message}");
            }
        }

        // PUT: api/Recuperatorios/cancelar/5
        [HttpPut("cancelar/{id}")]
        public async Task<IActionResult> CancelarRecuperatorio(int id, [FromBody] string observaciones)
        {
            try
            {
                var recuperatorio = await _context.Recuperatorios.FindAsync(id);
                if (recuperatorio == null)
                    return NotFound("Recuperatorio no encontrado");

                recuperatorio.Estado = "Cancelado";
                recuperatorio.Observaciones = observaciones;
                _context.Recuperatorios.Update(recuperatorio);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Recuperatorio cancelado" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al cancelar recuperatorio: {ex.Message}");
            }
        }

        // DELETE: api/Recuperatorios/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRecuperatorio(int id)
        {
            try
            {
                var recuperatorio = await _context.Recuperatorios.FindAsync(id);
                if (recuperatorio == null)
                    return NotFound("Recuperatorio no encontrado");

                _context.Recuperatorios.Remove(recuperatorio);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Recuperatorio eliminado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar recuperatorio: {ex.Message}");
            }
        }
    }

    // DTOs para requests
    public class RecuperatorioCreateRequest
    {
        public int PermisoId { get; set; }
        public int DocenteId { get; set; }
        public DateTime FechaRecuperatorio { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public TimeSpan HoraFin { get; set; }
        public string Aula { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class RecuperatorioUpdateRequest
    {
        public DateTime FechaRecuperatorio { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public TimeSpan HoraFin { get; set; }
        public string Aula { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }
}