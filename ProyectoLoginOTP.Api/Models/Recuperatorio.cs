using System.ComponentModel.DataAnnotations;

namespace ProyectoLoginOTP.Api.Models
{
    public class Recuperatorio
    {
        public int Id { get; set; }

        [Required]
        public int PermisoId { get; set; }

        [Required]
        public int DocenteId { get; set; }

        [Required]
        public DateTime FechaRecuperatorio { get; set; }

        [Required]
        public TimeSpan HoraInicio { get; set; }

        [Required]
        public TimeSpan HoraFin { get; set; }

        [Required]
        public string Aula { get; set; } = string.Empty;

        public string Estado { get; set; } = "Programado"; // Programado, Realizado, Cancelado

        public string? Observaciones { get; set; }

        // Navigation properties
        public Permiso? Permiso { get; set; }
        public Usuario? Docente { get; set; }
    }
}