using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Sede
    {
        [Key]
        public Guid IdSede { get; set; } = Guid.NewGuid();
        public string Nombre { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Ciudad { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Estado { get; set; } = "Activa";
        public TimeSpan HorarioApertura { get; set; }
        public TimeSpan HorarioCierre { get; set; }
    }
}
