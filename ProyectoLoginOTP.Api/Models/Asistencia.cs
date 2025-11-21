using System.ComponentModel.DataAnnotations;

namespace ProyectoLoginOTP.Api.Models
{
    public class Asistencia
    {
        public int Id { get; set; }

        [Required]
        public int DocenteId { get; set; }

        [Required]
        public DateTime Fecha { get; set; }

        public TimeSpan? HoraEntrada { get; set; }

        public TimeSpan? HoraSalida { get; set; }

        [Required]
        public string Estado { get; set; } = "Presente"; // Presente, Tarde, Ausente, Licencia

        public string? Observaciones { get; set; }

        public decimal? Latitud { get; set; }

        public decimal? Longitud { get; set; }

        // Navigation property
        public Usuario? Docente { get; set; }
    }
}