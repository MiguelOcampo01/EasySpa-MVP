using System;
using System.ComponentModel.DataAnnotations;

namespace EasySpa.Shared.Models
{
    /// <summary>
    /// Modelo de notificación usado para RF-07 (confirmaciones/recordatorios al cliente)
    /// y RF-13 (notificaciones al profesional por cambios en citas).
    /// </summary>
    public class Notificacion
    {
        [Key]
        public Guid IdNotificacion { get; set; } = Guid.NewGuid();

        /// <summary>
        /// ID del destinatario. Puede ser IdCliente o IdProfesional según el tipo de notificación.
        /// </summary>
        public Guid IdDestinatario { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        /// <summary>
        /// Tipos: Confirmacion, Recordatorio, Modificacion, Cancelacion, NuevaCita, CitaModificada, CitaCancelada
        /// </summary>
        public string Tipo { get; set; } = string.Empty;

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public bool Leida { get; set; } = false;
    }
}
