using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Cliente
    {
        [Key]
        public Guid IdCliente { get; set; } = Guid.NewGuid();
        public Guid IdUser { get; set; }
        public Usuario? Usuario { get; set; }
        public DateTime FechaNacimiento { get; set; }
        public string Preferencias { get; set; } = string.Empty;
    }
}
