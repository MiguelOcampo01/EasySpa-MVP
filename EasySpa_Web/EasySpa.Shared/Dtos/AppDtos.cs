using System;

namespace EasySpa.Shared.Dtos
{
    // ─── Admin DTOs ───────────────────────────────────────────────────────────

    /// <summary>DTO para crear un nuevo profesional (RF-15).</summary>
    public class CrearProfesionalDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string Contrasenia { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Especialidad { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? FotoURL { get; set; }
    }

    /// <summary>DTO para editar un profesional existente (RF-15).</summary>
    public class EditarProfesionalDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Especialidad { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? FotoURL { get; set; }
        public string Estado { get; set; } = "Activo";
    }

    /// <summary>Reporte general del spa (RF-18).</summary>
    public class ReporteGeneralDto
    {
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public int TotalCitas { get; set; }
        public int CitasAgendadas { get; set; }
        public int CitasCompletadas { get; set; }
        public int CitasCanceladas { get; set; }
        public int CitasNoAsistio { get; set; }
        public float IngresosTotales { get; set; }
        public double TasaOcupacion { get; set; }
    }

    /// <summary>Reporte de ingresos por servicio (RF-18).</summary>
    public class ReporteServicioDto
    {
        public Guid IdServicio { get; set; }
        public string NombreServicio { get; set; } = string.Empty;
        public int TotalCitas { get; set; }
        public float Ingresos { get; set; }
    }

    /// <summary>Reporte de rendimiento por profesional (RF-18).</summary>
    public class ReporteProfesionalDto
    {
        public Guid IdProfesional { get; set; }
        public string NombreProfesional { get; set; } = string.Empty;
        public int TotalCitas { get; set; }
        public int CitasCompletadas { get; set; }
        public int CitasCanceladas { get; set; }
        public float Ingresos { get; set; }
    }

    // ─── Profesional DTOs ─────────────────────────────────────────────────────

    /// <summary>DTO para actualizar el perfil de un profesional (RF-10).</summary>
    public class ActualizarPerfilProfesionalDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Especialidad { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? FotoURL { get; set; }
    }

    // ─── Cliente DTOs ─────────────────────────────────────────────────────────

    /// <summary>DTO para agendar una cita (RF-03).</summary>
    public class AgendarCitaDto
    {
        public Guid IdServicio { get; set; }
        public Guid IdProfesional { get; set; }
        public Guid IdSede { get; set; }
        public DateTime FechaHora { get; set; }
    }

    /// <summary>DTO para modificar una cita (RF-04).</summary>
    public class ModificarCitaDto
    {
        public DateTime NuevaFechaHora { get; set; }
        public Guid? IdSede { get; set; }
    }

    /// <summary>DTO para actualizar el perfil del cliente (RF-10).</summary>
    public class ActualizarPerfilClienteDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public DateTime FechaNacimiento { get; set; }
        public string Preferencias { get; set; } = string.Empty;
    }

    /// <summary>DTO para calificar una cita (RN-14).</summary>
    public class CalificarCitaDto
    {
        public int Puntuacion { get; set; }
        public string? Comentario { get; set; }
    }

    // ─── Compartidos ──────────────────────────────────────────────────────────

    /// <summary>DTO de respuesta de notificación (RF-07, RF-08, RF-13).</summary>
    public class NotificacionDto
    {
        public Guid IdNotificacion { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public bool Leida { get; set; }
    }

    /// <summary>Horario disponible devuelto para visualización de disponibilidad (RF-06).</summary>
    public class HorarioDisponibleDto
    {
        public DateTime FechaHoraInicio { get; set; }
        public DateTime FechaHoraFin { get; set; }
        public bool Disponible { get; set; }
    }

    // ─── Auth DTOs ────────────────────────────────────────────────────────────

    /// <summary>DTO de registro de cliente (RF-01).</summary>
    public class RegistroClienteDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string Contrasenia { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public DateTime FechaNacimiento { get; set; }
    }

    /// <summary>Respuesta del login con rol e ID de perfil (RF-02, RF-20).</summary>
    public class LoginResponseDto
    {
        public Guid IdUser { get; set; }
        /// <summary>IdCliente, IdProfesional o IdAdministrador según el rol.</summary>
        public Guid? IdPerfil { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        /// <summary>Cliente | Profesional | Administrador</summary>
        public string Rol { get; set; } = string.Empty;
    }
}
