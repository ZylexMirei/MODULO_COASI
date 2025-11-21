using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MateriasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public MateriasController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Materias
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetMaterias()
        {
            try
            {
                var materias = await _context.Materias
                    .OrderBy(m => m.Carrera)
                    .ThenBy(m => m.Nombre)
                    .ToListAsync();

                var result = materias.Select(m => new
                {
                    m.Id,
                    m.Codigo,
                    m.Nombre,
                    m.Carrera,
                    Paralelos = DeserializarParalelos(m.ParalelosJson)
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener materias: {ex.Message}");
            }
        }

        // GET: api/Materias/5
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetMateria(int id)
        {
            try
            {
                var materia = await _context.Materias.FindAsync(id);

                if (materia == null)
                    return NotFound("Materia no encontrada");

                return Ok(new
                {
                    materia.Id,
                    materia.Codigo,
                    materia.Nombre,
                    materia.Carrera,
                    Paralelos = DeserializarParalelos(materia.ParalelosJson)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener materia: {ex.Message}");
            }
        }

        // POST: api/Materias
        [HttpPost]
        public async Task<ActionResult<object>> CreateMateria([FromBody] MateriaCreateRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Datos de materia requeridos");

                var existeCodigo = await _context.Materias
                    .AnyAsync(m => m.Codigo == request.Codigo);

                if (existeCodigo)
                    return Conflict("Ya existe una materia con este código");

                var materia = new MateriaEntity
                {
                    Codigo = request.Codigo,
                    Nombre = request.Nombre,
                    Carrera = request.Carrera,
                    ParalelosJson = SerializarParalelos(request.Paralelos)
                };

                _context.Materias.Add(materia);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetMateria), new { id = materia.Id }, new
                {
                    materia.Id,
                    materia.Codigo,
                    materia.Nombre,
                    materia.Carrera,
                    Paralelos = DeserializarParalelos(materia.ParalelosJson)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear materia: {ex.Message}");
            }
        }

        // PUT: api/Materias/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMateria(int id, [FromBody] MateriaUpdateRequest request)
        {
            try
            {
                var materia = await _context.Materias.FindAsync(id);
                if (materia == null)
                    return NotFound("Materia no encontrada");

                if (materia.Codigo != request.Codigo)
                {
                    var existeCodigo = await _context.Materias
                        .AnyAsync(m => m.Codigo == request.Codigo && m.Id != id);

                    if (existeCodigo)
                        return Conflict("Ya existe otra materia con este código");
                }

                materia.Codigo = request.Codigo;
                materia.Nombre = request.Nombre;
                materia.Carrera = request.Carrera;
                materia.ParalelosJson = SerializarParalelos(request.Paralelos);

                _context.Materias.Update(materia);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Materia actualizada correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar materia: {ex.Message}");
            }
        }

        // DELETE: api/Materias/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMateria(int id)
        {
            try
            {
                var materia = await _context.Materias.FindAsync(id);
                if (materia == null)
                    return NotFound("Materia no encontrada");

                _context.Materias.Remove(materia);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Materia eliminada correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar materia: {ex.Message}");
            }
        }

        // GET: api/Materias/estadisticas
        [HttpGet("estadisticas")]
        public async Task<ActionResult<object>> GetEstadisticas()
        {
            try
            {
                var materias = await _context.Materias.ToListAsync();

                var totalMaterias = materias.Count;
                var carrerasUnicas = materias.Select(m => m.Carrera).Distinct().Count();
                var totalParalelos = materias.Sum(m => DeserializarParalelos(m.ParalelosJson).Count);

                return Ok(new
                {
                    totalMaterias,
                    carrerasUnicas,
                    totalParalelos,
                    carreras = materias.GroupBy(m => m.Carrera)
                        .Select(g => new { carrera = g.Key, cantidad = g.Count() })
                        .OrderByDescending(x => x.cantidad)
                        .ToList()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener estadísticas: {ex.Message}");
            }
        }

        // Helper methods
        private List<ParaleloDto> DeserializarParalelos(string json)
        {
            if (string.IsNullOrEmpty(json) || json == "[]")
                return new List<ParaleloDto>();

            try
            {
                return JsonSerializer.Deserialize<List<ParaleloDto>>(json) ?? new List<ParaleloDto>();
            }
            catch
            {
                return new List<ParaleloDto>();
            }
        }

        private string SerializarParalelos(List<ParaleloDto> paralelos)
        {
            return JsonSerializer.Serialize(paralelos ?? new List<ParaleloDto>());
        }
    }

    // =============================================
    // CLASES DEL MODELO - TODO EN EL MISMO ARCHIVO
    // =============================================

    // Entidad para Entity Framework
    public class MateriaEntity
    {
        public int Id { get; set; }

        [Required]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Carrera { get; set; } = string.Empty;

        public string ParalelosJson { get; set; } = "[]";
    }

    // DTOs para requests
    public class MateriaCreateRequest
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Carrera { get; set; } = string.Empty;
        public List<ParaleloDto> Paralelos { get; set; } = new List<ParaleloDto>();
    }

    public class MateriaUpdateRequest
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Carrera { get; set; } = string.Empty;
        public List<ParaleloDto> Paralelos { get; set; } = new List<ParaleloDto>();
    }

    public class ParaleloDto
    {
        public string Numero { get; set; } = string.Empty;
        public string Aula { get; set; } = string.Empty;
        public string Docente { get; set; } = string.Empty;
    }
}