using EasySpa.API.Data;
using EasySpa.Shared.Models;
using EasySpa.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    /// <summary>
    /// RF-11: Visualización de agenda del profesional (diaria / semanal / mensual)
    /// RF-12: Gestión de disponibilidad del profesional
    /// RF-13: Notificación de cambios en citas asignadas
    /// RF-10: Gestión de perfil del profesional
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ProfesionalController : ControllerBase
    {
        private readonly DataContext _context;

        public ProfesionalController(DataContext context)
        {
            _context = context;
        }

        // ─────────────────────────────────────────────────────────────
        // RF-11 | Visualización de agenda
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Devuelve la agenda del profesional filtrada por vista (diaria/semanal/mensual).
        /// El parámetro <paramref name="vista"/> acepta: "diaria", "semanal", "mensual".
        /// </summary>
        [HttpGet("{idProfesional}/agenda")]
        public async Task<ActionResult<IEnumerable<Cita>>> GetAgenda(
            Guid idProfesional,
            [FromQuery] string vista = "semanal",
            [FromQuery] DateTime? fechaReferencia = null)
        {
            var fecha = fechaReferencia ?? DateTime.Today;

            DateTime desde, hasta;
            switch (vista.ToLower())
            {
                case "diaria":
                    desde = fecha.Date;
                    hasta = fecha.Date.AddDays(1);
                    break;
                case "mensual":
                    desde = new DateTime(fecha.Year, fecha.Month, 1);
                    hasta = desde.AddMonths(1);
                    break;
                default: // semanal
                    int diff = (7 + (fecha.DayOfWeek - DayOfWeek.Monday)) % 7;
                    desde = fecha.AddDays(-diff).Date;
                    hasta = desde.AddDays(7);
                    break;
            }

            // DEBUG: Ver qué ID está llegando y qué fechas
            Console.WriteLine($"Consultando agenda para Profesional: {idProfesional}");
            Console.WriteLine($"Rango: {desde} hasta {hasta}");

            var agenda = await _context.Citas
                .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
                .Include(c => c.Servicio)
                .Include(c => c.Sede)
                .Where(c => c.IdProfesional == idProfesional
                         && c.FechaHora >= desde
                         && c.FechaHora < hasta)
                .OrderBy(c => c.FechaHora)
                .ToListAsync();

            Console.WriteLine($"Citas encontradas: {agenda.Count}");

            return Ok(agenda);
        }

        // ─────────────────────────────────────────────────────────────
        // RF-12 | Gestión de disponibilidad
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todos los bloques de disponibilidad del profesional.</summary>
        [HttpGet("{idProfesional}/disponibilidad")]
        public async Task<ActionResult<IEnumerable<Disponibilidad>>> GetDisponibilidad(Guid idProfesional)
        {
            var disponibilidades = await _context.Disponibilidades
                .Where(d => d.IdProfesional == idProfesional)
                .OrderBy(d => d.DiaSemana)
                .ThenBy(d => d.HoraInicio)
                .ToListAsync();

            return Ok(disponibilidades);
        }

        /// <summary>Agrega un bloque de disponibilidad semanal recurrente.</summary>
        [HttpPost("{idProfesional}/disponibilidad")]
        public async Task<ActionResult<Disponibilidad>> AgregarDisponibilidad(
            Guid idProfesional,
            [FromBody] Disponibilidad disponibilidad)
        {
            // Verificar que el profesional existe
            var existe = await _context.Profesionales.AnyAsync(p => p.IdProfesional == idProfesional);
            if (!existe) return NotFound("Profesional no encontrado.");

            // Validar solapamiento con bloques existentes del mismo día
            var solapado = await _context.Disponibilidades.AnyAsync(d =>
                d.IdProfesional == idProfesional &&
                d.DiaSemana == disponibilidad.DiaSemana &&
                d.HoraInicio < disponibilidad.HoraFin &&
                d.HoraFin > disponibilidad.HoraInicio &&
                d.Estado == "Disponible");

            if (solapado)
                return Conflict("Ya existe un bloque de disponibilidad que se solapa con el horario indicado.");

            disponibilidad.IdDisponibilidad = Guid.NewGuid();
            disponibilidad.IdProfesional = idProfesional;
            disponibilidad.Estado = "Disponible";

            _context.Disponibilidades.Add(disponibilidad);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDisponibilidad), new { idProfesional }, disponibilidad);
        }

        /// <summary>Actualiza un bloque de disponibilidad (horario o estado).</summary>
        [HttpPut("{idProfesional}/disponibilidad/{idDisponibilidad}")]
        public async Task<IActionResult> ActualizarDisponibilidad(
            Guid idProfesional,
            Guid idDisponibilidad,
            [FromBody] Disponibilidad dto)
        {
            var disp = await _context.Disponibilidades
                .FirstOrDefaultAsync(d => d.IdDisponibilidad == idDisponibilidad && d.IdProfesional == idProfesional);

            if (disp == null) return NotFound();

            disp.DiaSemana = dto.DiaSemana;
            disp.HoraInicio = dto.HoraInicio;
            disp.HoraFin = dto.HoraFin;
            disp.Estado = dto.Estado;
            disp.FechaExcepcion = dto.FechaExcepcion;
            disp.MotivoExcepcion = dto.MotivoExcepcion;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Elimina un bloque de disponibilidad.</summary>
        [HttpDelete("{idProfesional}/disponibilidad/{idDisponibilidad}")]
        public async Task<IActionResult> EliminarDisponibilidad(Guid idProfesional, Guid idDisponibilidad)
        {
            var disp = await _context.Disponibilidades
                .FirstOrDefaultAsync(d => d.IdDisponibilidad == idDisponibilidad && d.IdProfesional == idProfesional);

            if (disp == null) return NotFound();

            _context.Disponibilidades.Remove(disp);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-13 | Notificaciones de cambios en citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Obtiene las notificaciones pendientes de leer del profesional.
        /// Las notificaciones se generan cuando una cita es cancelada o modificada.
        /// </summary>
        [HttpGet("{idProfesional}/notificaciones")]
        public async Task<ActionResult<IEnumerable<NotificacionDto>>> GetNotificaciones(Guid idProfesional)
        {
            var notificaciones = await _context.Notificaciones
                .Where(n => n.IdDestinatario == idProfesional && !n.Leida)
                .OrderByDescending(n => n.FechaCreacion)
                .Select(n => new NotificacionDto
                {
                    IdNotificacion = n.IdNotificacion,
                    Mensaje = n.Mensaje,
                    Tipo = n.Tipo,
                    FechaCreacion = n.FechaCreacion,
                    Leida = n.Leida
                })
                .ToListAsync();

            return Ok(notificaciones);
        }

        /// <summary>Marca una notificación como leída.</summary>
        [HttpPut("{idProfesional}/notificaciones/{idNotificacion}/leida")]
        public async Task<IActionResult> MarcarNotificacionLeida(Guid idProfesional, Guid idNotificacion)
        {
            var notif = await _context.Notificaciones
                .FirstOrDefaultAsync(n => n.IdNotificacion == idNotificacion && n.IdDestinatario == idProfesional);

            if (notif == null) return NotFound();

            notif.Leida = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-10 | Gestión de perfil del profesional
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene el perfil completo del profesional.</summary>
        [HttpGet("{idProfesional}/perfil")]
        public async Task<ActionResult<Profesional>> GetPerfil(Guid idProfesional)
        {
            var profesional = await _context.Profesionales
                .Include(p => p.Usuario)
                .Include(p => p.Disponibilidades)
                .FirstOrDefaultAsync(p => p.IdProfesional == idProfesional);

            if (profesional == null) return NotFound();
            return Ok(profesional);
        }

        /// <summary>Actualiza el perfil del profesional (datos personales y profesionales).</summary>
        [HttpPut("{idProfesional}/perfil")]
        public async Task<IActionResult> ActualizarPerfil(Guid idProfesional, [FromBody] ActualizarPerfilProfesionalDto dto)
        {
            var profesional = await _context.Profesionales
                .Include(p => p.Usuario)
                .FirstOrDefaultAsync(p => p.IdProfesional == idProfesional);

            if (profesional == null) return NotFound();

            profesional.Especialidad = dto.Especialidad;
            profesional.Descripcion = dto.Descripcion;
            profesional.FotoURL = dto.FotoURL ?? profesional.FotoURL;

            if (profesional.Usuario != null)
            {
                profesional.Usuario.NombreCompleto = dto.NombreCompleto;
                profesional.Usuario.Telefono = dto.Telefono;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
