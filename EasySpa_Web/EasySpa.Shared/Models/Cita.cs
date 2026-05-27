using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Cita
    {
        [Key]
        public Guid IdCita { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "El cliente es obligatorio.")]
        public Guid IdCliente { get; set; }
        public Cliente? Cliente { get; set; }

        [Required(ErrorMessage = "El servicio es obligatorio.")]
        public Guid IdServicio { get; set; }
        public Servicio? Servicio { get; set; }

        [Required(ErrorMessage = "El profesional es obligatorio.")]
        public Guid IdProfesional { get; set; }
        public Profesional? Profesional { get; set; }

        [Required(ErrorMessage = "La sede es obligatoria.")]
        public Guid IdSede { get; set; }
        public Sede? Sede { get; set; }

        [Required(ErrorMessage = "La fecha y hora son obligatorias.")]
        public DateTime FechaHora { get; set; }
        public string Estado { get; set; } = "Agendada";
        public float PrecioFinal { get; set; }

        // RN-14: Calificación y comentarios
        public int? Puntuacion { get; set; } // 1 a 5
        public string? ComentarioCliente { get; set; }
    }
}
