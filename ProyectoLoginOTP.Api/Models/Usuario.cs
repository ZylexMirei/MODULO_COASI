using System.ComponentModel.DataAnnotations;

namespace ProyectoLoginOTP.Api.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        [Required]
        public required string NombreCompleto { get; set; }

        [Required]
        public required string Username { get; set; }

        [Required]
        [EmailAddress]
        public required string Email { get; set; }

        [Required]
        public required string PasswordHash { get; set; }

        public string? OTP { get; set; }
        public DateTime? OTPExpiration { get; set; }
        public bool Activo { get; set; } = true;

        public string Rol { get; set; } = "docente";
        public int? DocenteId { get; set; }

        // NUEVAS PROPIEDADES PARA CONTRASEÑA TEMPORAL
        public bool RequiereCambioPassword { get; set; } = true;
        public DateTime? FechaExpiracionTemp { get; set; }

        // Hacer las fechas nullable para evitar SqlNullValueException con filas antiguas
        public DateTime? FechaCreacion { get; set; }
        public DateTime? FechaActualizacion { get; set; }
    }
}