using ProyectoLoginOTP.Api.Models;
using System.Text.Json.Serialization;

public class Permiso
{
    public int Id { get; set; }
    public int DocenteId { get; set; }
    public string TipoPermiso { get; set; } = string.Empty;
    public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Estado { get; set; } = "Pendiente";
    public string? Observaciones { get; set; }
    public DateTime? FechaAprobacion { get; set; }
    public int? AprobadoPor { get; set; } // ← Este sí existe en la BD

    // Navigation properties
    [JsonIgnore]
    public Usuario? Docente { get; set; }
  
}