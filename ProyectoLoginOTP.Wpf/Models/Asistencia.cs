using System;

namespace ProyectoLoginOTP.Wpf.Models
{
    public class Asistencia
    {
        public int Id { get; set; }
        public string Docente { get; set; } = string.Empty;
        public string Asignatura { get; set; } = string.Empty;
        public string Aula { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string HoraClase { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime? HoraRegistro { get; set; }
        public string Observaciones { get; set; } = string.Empty;

        public string EstadoColor
        {
            get
            {
                return Estado switch
                {
                    "Presente" => "#4CAF50",
                    "Tarde" => "#FF9800",
                    "Ausente" => "#F44336",
                    "Licencia" => "#2196F3",
                    _ => "#9E9E9E"
                };
            }
        }

        public string EstadoIcono
        {
            get
            {
                return Estado switch
                {
                    "Presente" => "✅",
                    "Tarde" => "⏰",
                    "Ausente" => "❌",
                    "Licencia" => "📋",
                    _ => "❓"
                };
            }
        }
    }

    public static class AsistenciaData
    {
        public static List<Asistencia> GetAsistenciasDeHoy()
        {
            var hoy = DateTime.Today;
            return new List<Asistencia>
            {
                new Asistencia {
                    Id = 1,
                    Docente = "Genesis Danae Selaya Ticona",
                    Asignatura = "Programación I",
                    Aula = "LAB3",
                    Fecha = hoy,
                    HoraClase = "07:30-10:00",
                    Estado = "Presente",
                    HoraRegistro = hoy.AddHours(7).AddMinutes(35)
                },
                new Asistencia {
                    Id = 2,
                    Docente = "Maria Laura Huanca",
                    Asignatura = "Álgebra I",
                    Aula = "607",
                    Fecha = hoy,
                    HoraClase = "10:00-11:45",
                    Estado = "Tarde",
                    HoraRegistro = hoy.AddHours(10).AddMinutes(15)
                },
                new Asistencia {
                    Id = 3,
                    Docente = "Galo Fabricio Melgar",
                    Asignatura = "Cálculo I",
                    Aula = "610",
                    Fecha = hoy,
                    HoraClase = "10:00-12:30",
                    Estado = "Ausente",
                    Observaciones = "Sin justificación"
                },
            };
        }
    }
}