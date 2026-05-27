using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Usuario
    {
        [Key]
        public Guid IdUser { get; set; } = Guid.NewGuid();
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string Contrasenia { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
        public string Estado { get; set; } = "Activo";
        public string Rol { get; set; } = string.Empty;
    }
}
