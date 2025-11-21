using System;

namespace ProyectoLoginOTP.Wpf.Models
{
    public class SolicitudPermiso
    {
        public int Id { get; set; }
        public string Docente { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;
        public DateTime FechaAusencia { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string Estado { get; set; } = "Pendiente"; // Pendiente / Aprobado / Rechazado
        public string ComentarioDirector { get; set; } = string.Empty;

        // Datos de recuperatorio que rellena el director al aprobar
        public DateTime? FechaRecuperatorio { get; set; }
        public string? HoraRecuperatorio { get; set; }
        public string? AulaRecuperatorio { get; set; }
    }
}