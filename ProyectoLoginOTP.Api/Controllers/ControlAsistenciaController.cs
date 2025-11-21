using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Data;

namespace ProyectoLoginOTP.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ControlAsistenciaController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ControlAsistenciaController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("docentes-bloque/{bloque}")]
        public async Task<ActionResult> GetDocentesPorBloque(string bloque)
        {
            var docentes = await _context.Usuarios
                .Where(u => u.Rol == "docente" && u.Activo)
                .Select(u => new {
                    u.Id,
                    u.NombreCompleto,
                    u.Email,
                    Estado = "Sin registrar",
                    Bloque = bloque
                })
                .ToListAsync();

            return Ok(new
            {
                bloque = bloque,
                totalDocentes = docentes.Count,
                docentes
            });
        }
    }
}