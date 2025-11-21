using System.ComponentModel.DataAnnotations;

namespace ProyectoLoginOTP.Api.Models
{
    public class Horario
    {
        public int Id { get; set; }

        [Required]
        public string Dia { get; set; } = string.Empty; // "Lunes", "Martes", etc.

        [Required]
        public string Hora { get; set; } = string.Empty; // "08:00 - 10:00"

        [Required]
        public string Asignatura { get; set; } = string.Empty;

        public string Codigo { get; set; } = string.Empty;
        public int Paralelo { get; set; }

        [Required]
        public string Aula { get; set; } = string.Empty;

        [Required]
        public string Docente { get; set; } = string.Empty;

        // NUEVO: Necesitamos el ID del docente para las relaciones
        public int? DocenteId { get; set; }

        public string Semestre { get; set; } = string.Empty;

      
    }
}