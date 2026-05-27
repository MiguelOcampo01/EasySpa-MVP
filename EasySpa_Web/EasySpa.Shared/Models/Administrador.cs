using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Administrador
    {
        [Key]
        public Guid IdAdministrador { get; set; } = Guid.NewGuid();
        public Guid IdUser { get; set; }
        public Usuario? Usuario { get; set; }
        public int NivelAcceso { get; set; }
    }
}
