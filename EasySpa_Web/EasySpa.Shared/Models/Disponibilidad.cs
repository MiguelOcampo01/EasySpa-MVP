using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Disponibilidad
    {
        [Key]
        public Guid IdDisponibilidad { get; set; } = Guid.NewGuid();
        public Guid IdProfesional { get; set; }
        public DayOfWeek DiaSemana { get; set; }
        public TimeSpan HoraInicio { get; set; }
        public TimeSpan HoraFin { get; set; }
        public string Estado { get; set; } = "Disponible";
        public DateTime? FechaExcepcion { get; set; }
        public string MotivoExcepcion { get; set; } = string.Empty;
    }
}
