using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;
using ProyectoLoginOTP.Api.Models;
using System.Text.Json;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AsistenciasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AsistenciasController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Asistencias
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Asistencia>>> GetAsistencias()
        {
            try
            {
                var asistencias = await _context.Asistencias
                    .Include(a => a.Docente)
                    .OrderByDescending(a => a.Fecha)
                    .ThenByDescending(a => a.HoraEntrada)
                    .ToListAsync();

                return Ok(asistencias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener asistencias: {ex.Message}");
            }
        }

        // GET: api/Asistencias/hoy
        [HttpGet("hoy")]
        public async Task<ActionResult<IEnumerable<Asistencia>>> GetAsistenciasHoy()
        {
            try
            {
                var hoy = DateTime.Today;
                var asistencias = await _context.Asistencias
                    .Include(a => a.Docente)
                    .Where(a => a.Fecha == hoy)
                    .OrderBy(a => a.Docente != null ? a.Docente.NombreCompleto : "")
                    .ToListAsync();

                return Ok(asistencias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener asistencias de hoy: {ex.Message}");
            }
        }

        // GET: api/Asistencias/docente/5
        [HttpGet("docente/{docenteId}")]
        public async Task<ActionResult<IEnumerable<Asistencia>>> GetAsistenciasByDocente(int docenteId)
        {
            try
            {
                var asistencias = await _context.Asistencias
                    .Where(a => a.DocenteId == docenteId)
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(asistencias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener asistencias del docente: {ex.Message}");
            }
        }

        // GET: api/Asistencias/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Asistencia>> GetAsistencia(int id)
        {
            try
            {
                var asistencia = await _context.Asistencias
                    .Include(a => a.Docente)
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (asistencia == null)
                    return NotFound("Asistencia no encontrada");

                return Ok(asistencia);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener asistencia: {ex.Message}");
            }
        }

        // POST: api/Asistencias
        [HttpPost]
        public async Task<ActionResult<Asistencia>> CreateAsistencia([FromBody] AsistenciaCreateRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Datos de asistencia requeridos");

                var hoy = DateTime.Today;
                var ahora = DateTime.Now;

                // CONVERSIÓN DE DÍAS A ESPAÑOL - CORREGIDO
                var diaSemana = ahora.DayOfWeek.ToString() switch
                {
                    "Monday" => "Lunes",
                    "Tuesday" => "Martes",
                    "Wednesday" => "Miércoles",
                    "Thursday" => "Jueves",
                    "Friday" => "Viernes",
                    "Saturday" => "Sábado",
                    "Sunday" => "Domingo",
                    _ => ahora.DayOfWeek.ToString()
                };

                var horaActual = ahora.TimeOfDay;

                // 1. Verificar si ya existe asistencia para hoy
                var asistenciaExistente = await _context.Asistencias
                    .FirstOrDefaultAsync(a => a.DocenteId == request.DocenteId && a.Fecha == hoy);

                if (asistenciaExistente != null)
                    return Conflict("Ya existe un registro de asistencia para hoy");

                // 2. Obtener horarios del docente para hoy (búsqueda flexible)
                var diaSemanaLower = diaSemana.ToLower();
                var diasBusqueda = new List<string>
                {
                    diaSemanaLower,
                    diaSemanaLower.Substring(0, 3), // "Sábado" -> "Sáb"
                    diaSemanaLower.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u") // Sin acentos
                };

                // Buscar en todos los formatos posibles
                var horariosHoy = await _context.Horarios
                    .Where(h => h.DocenteId == request.DocenteId &&
                           diasBusqueda.Any(d => h.Dia.ToLower().Contains(d)))
                    .ToListAsync();

                // Si no encuentra, mostrar diagnóstico
                if (!horariosHoy.Any())
                {
                    var todosHorariosDocente = await _context.Horarios
                        .Where(h => h.DocenteId == request.DocenteId)
                        .Select(h => new { h.Dia, h.Hora, h.Asignatura })
                        .ToListAsync();

                    var diasUnicos = todosHorariosDocente.Select(h => h.Dia).Distinct();

                    return BadRequest($"No tienes horarios para {diaSemana}. " +
                                     $"Tus días: {string.Join(", ", diasUnicos)}. " +
                                     $"Tus horarios: {JsonSerializer.Serialize(todosHorariosDocente)}");
                }

                // 3. Verificar si el docente tiene clase en este momento
                bool tieneClaseAhora = false;
                Horario? horarioActual = null;

                foreach (var horario in horariosHoy)
                {
                    var horaInicio = ParseHoraInicio(horario.Hora);
                    if (horaInicio.HasValue && horaActual >= horaInicio.Value && horaActual <= horaInicio.Value.Add(TimeSpan.FromHours(2)))
                    {
                        tieneClaseAhora = true;
                        horarioActual = horario;
                        break;
                    }
                }

                if (!tieneClaseAhora && horariosHoy.Any())
                {
                    // Si tiene horarios pero no en este momento, permitir registro con advertencia
                    horarioActual = horariosHoy.First();
                }
                else if (!horariosHoy.Any())
                {
                    return BadRequest("No tienes horarios asignados para hoy");
                }

                // 4. Calcular estado automáticamente
                string estado = "Presente";
                string observaciones = "Asistencia registrada correctamente";

                if (horarioActual != null)
                {
                    var horaInicioClase = ParseHoraInicio(horarioActual.Hora);
                    if (horaInicioClase.HasValue)
                    {
                        var tolerancia = new TimeSpan(0, 10, 0); // 10 minutos de tolerancia

                        if (horaActual > horaInicioClase.Value.Add(tolerancia))
                        {
                            estado = "Tarde";
                            var minutosRetraso = (horaActual - horaInicioClase.Value).TotalMinutes;
                            observaciones = $"Llegó {minutosRetraso:0} minutos tarde. {horarioActual.Asignatura} - {horarioActual.Aula}";
                        }
                        else
                        {
                            observaciones = $"Puntual. {horarioActual.Asignatura} - {horarioActual.Aula}";
                        }
                    }

                    if (!tieneClaseAhora)
                    {
                        observaciones += " (Registro fuera de horario de clase)";
                    }
                }

                // 5. Crear registro de asistencia
                var asistencia = new Asistencia
                {
                    DocenteId = request.DocenteId,
                    Fecha = hoy,
                    HoraEntrada = horaActual,
                    Estado = estado,
                    Observaciones = $"{observaciones}. {request.Observaciones}",
                    Latitud = request.Latitud,
                    Longitud = request.Longitud
                };

                _context.Asistencias.Add(asistencia);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Asistencia registrada correctamente",
                    estado = estado,
                    observaciones = observaciones,
                    asistenciaId = asistencia.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear asistencia: {ex.Message}\nInner: {ex.InnerException?.Message}");
            }
        }

        // PUT: api/Asistencias/registrar-salida/5
        [HttpPut("registrar-salida/{id}")]
        public async Task<IActionResult> RegistrarSalida(int id)
        {
            try
            {
                var asistencia = await _context.Asistencias.FindAsync(id);
                if (asistencia == null)
                    return NotFound("Asistencia no encontrada");

                asistencia.HoraSalida = DateTime.Now.TimeOfDay;
                _context.Asistencias.Update(asistencia);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Salida registrada correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al registrar salida: {ex.Message}");
            }
        }

        // PUT: api/Asistencias/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsistencia(int id, [FromBody] AsistenciaUpdateRequest request)
        {
            try
            {
                var asistencia = await _context.Asistencias.FindAsync(id);
                if (asistencia == null)
                    return NotFound("Asistencia no encontrada");

                asistencia.Estado = request.Estado;
                asistencia.Observaciones = request.Observaciones;

                _context.Asistencias.Update(asistencia);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Asistencia actualizada correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar asistencia: {ex.Message}");
            }
        }

        // GET: api/Asistencias/estadisticas/hoy
        [HttpGet("estadisticas/hoy")]
        public async Task<ActionResult<object>> GetEstadisticasHoy()
        {
            try
            {
                var hoy = DateTime.Today;
                var asistenciasHoy = await _context.Asistencias
                    .Where(a => a.Fecha == hoy)
                    .ToListAsync();

                var total = asistenciasHoy.Count;
                var presentes = asistenciasHoy.Count(a => a.Estado == "Presente");
                var tardes = asistenciasHoy.Count(a => a.Estado == "Tarde");
                var ausentes = asistenciasHoy.Count(a => a.Estado == "Ausente");
                var licencias = asistenciasHoy.Count(a => a.Estado == "Licencia");

                return Ok(new
                {
                    total,
                    presentes,
                    tardes,
                    ausentes,
                    licencias,
                    porcentajeAsistencia = total > 0 ? (presentes * 100 / total) : 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener estadísticas: {ex.Message}");
            }
        }

        // Helper para convertir hora string a TimeSpan
        private TimeSpan? ParseHoraInicio(string horaString)
        {
            // Convierte "08:00 - 10:00" a TimeSpan(08, 00, 00)
            if (string.IsNullOrEmpty(horaString) || !horaString.Contains("-"))
                return null;

            try
            {
                var partes = horaString.Split('-');
                if (partes.Length >= 1 && TimeSpan.TryParse(partes[0].Trim(), out var horaInicio))
                {
                    return horaInicio;
                }
            }
            catch
            {
                return null;
            }

            return null;
        }
    }

    // DTOs para requests
    public class AsistenciaCreateRequest
    {
        public int DocenteId { get; set; }
        public string Estado { get; set; } = "Presente";
        public string? Observaciones { get; set; }
        public decimal? Latitud { get; set; }
        public decimal? Longitud { get; set; }
    }

    public class AsistenciaUpdateRequest
    {
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }
}