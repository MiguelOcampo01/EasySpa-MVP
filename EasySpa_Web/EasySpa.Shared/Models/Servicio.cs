using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    public class Servicio
    {
        [Key]
        public Guid IdServicio { get; set; } = Guid.NewGuid();
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int DuracionMin { get; set; }
        public float Precio { get; set; }
        public string CategoriaServicio { get; set; } = string.Empty;
        public string ImagenURL { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
    }
}
