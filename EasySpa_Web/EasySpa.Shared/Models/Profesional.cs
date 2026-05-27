using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Profesional
    {
        [Key]
        public Guid IdProfesional { get; set; } = Guid.NewGuid();
        public Guid IdUser { get; set; }
        public Usuario? Usuario { get; set; }
        public string Especialidad { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string FotoURL { get; set; } = string.Empty;
        public string Estado { get; set; } = "Activo";

        public ICollection<Disponibilidad> Disponibilidades { get; set; } = new List<Disponibilidad>();
    }
}
