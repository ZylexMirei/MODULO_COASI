using System.Collections.Generic;
using System.Text.Json;
using static ProyectoLoginOTP.Wpf.Ventanas.AdminWindow;

namespace ProyectoLoginOTP.Wpf.Models
{
    public class Materia
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Carrera { get; set; } = string.Empty;
        public string ParalelosJson { get; set; } = "[]";

        public List<ParaleloDto> Paralelos
        {
            get
            {
                if (string.IsNullOrEmpty(ParalelosJson) || ParalelosJson == "[]")
                    return new List<ParaleloDto>();

                try
                {
                    return JsonSerializer.Deserialize<List<ParaleloDto>>(ParalelosJson)
                        ?? new List<ParaleloDto>();
                }
                catch
                {
                    return new List<ParaleloDto>();
                }
            }
        }
        public int CantidadParalelos => Paralelos.Count;
    }
    public class ParaleloDto
    {
        public string Numero { get; set; } = string.Empty;
        public string Aula { get; set; } = string.Empty;
        public string Docente { get; set; } = string.Empty;
    }
}
