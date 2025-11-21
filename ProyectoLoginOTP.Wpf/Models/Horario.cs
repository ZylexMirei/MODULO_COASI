using System;

namespace ProyectoLoginOTP.Wpf.Models
{
    public class Horario
    {
        public int Id { get; set; }
        public string Dia { get; set; } = string.Empty;
        public string Hora { get; set; } = string.Empty;
        public string Asignatura { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public int Paralelo { get; set; }
        public string Aula { get; set; } = string.Empty;
        public string Docente { get; set; } = string.Empty;
        public int? DocenteId { get; set; }
        public string Semestre { get; set; } = string.Empty;

        public string DisplayInfo => $"{Hora} - {Asignatura} - Aula {Aula}";
    }
}