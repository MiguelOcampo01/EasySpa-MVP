using EasySpa.API.Data;
using EasySpa.Shared.Models;
using EasySpa.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    /// <summary>
    /// RF-03: Agendamiento de citas
    /// RF-04: Modificación de citas
    /// RF-05: Cancelación de citas
    /// RF-06: Visualización de disponibilidad en tiempo real
    /// RF-09: Historial de citas
    /// RF-10: Gestión de perfil del cliente
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ClienteController : ControllerBase
    {
        private readonly DataContext _context;

        public ClienteController(DataContext context)
        {
            _context = context;
        }

        // ─────────────────────────────────────────────────────────────
        // RF-03 | Agendamiento de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Agenda una nueva cita validando:
        ///   - Disponibilidad del profesional en ese bloque horario (RF-06)
        ///   - Que no exista otra cita del mismo profesional a esa hora (RN-01)
        ///   - Que no exista otra cita del mismo cliente a esa hora
        /// </summary>
        [HttpPost("{idCliente}/citas")]
        public async Task<ActionResult<Cita>> AgendarCita(Guid idCliente, [FromBody] AgendarCitaDto dto)
        {
            // Verificar que el cliente existe
            var cliente = await _context.Clientes.FindAsync(idCliente);
            if (cliente == null) return NotFound("Cliente no encontrado.");

            // Verificar que sede, servicio y profesional existen
            var servicio = await _context.Servicios.FindAsync(dto.IdServicio);
            if (servicio == null || !servicio.Activo) return BadRequest("Servicio no disponible.");

            var profesional = await _context.Profesionales.FindAsync(dto.IdProfesional);
            if (profesional == null || profesional.Estado != "Activo") return BadRequest("Profesional no disponible.");

            var sede = await _context.Sedes.FindAsync(dto.IdSede);
            if (sede == null || sede.Estado != "Activa") return BadRequest("Sede no disponible.");

            // RF-06: Verificar disponibilidad del profesional (bloque horario)
            var diaSemana = dto.FechaHora.DayOfWeek;
            var horaInicio = dto.FechaHora.TimeOfDay;
            var horaFin = horaInicio.Add(TimeSpan.FromMinutes(servicio.DuracionMin));

            var tieneDisponibilidad = await _context.Disponibilidades.AnyAsync(d =>
                d.IdProfesional == dto.IdProfesional &&
                d.DiaSemana == diaSemana &&
                d.HoraInicio <= horaInicio &&
                d.HoraFin >= horaFin &&
                d.Estado == "Disponible" &&
                (!d.FechaExcepcion.HasValue || d.FechaExcepcion.Value.Date != dto.FechaHora.Date));

            if (!tieneDisponibilidad)
                return Conflict("El profesional no tiene disponibilidad en ese horario.");

            // RF-04 (regla de negocio): No duplicar cita del profesional (RN-01)
            var profesionalOcupado = await _context.Citas.AnyAsync(c =>
                c.IdProfesional == dto.IdProfesional &&
                c.Estado != "Cancelada" &&
                c.FechaHora < dto.FechaHora.Add(TimeSpan.FromMinutes(servicio.DuracionMin)) &&
                c.FechaHora.Add(TimeSpan.FromMinutes(
                    _context.Servicios.Where(s => s.IdServicio == c.IdServicio).Select(s => s.DuracionMin).FirstOrDefault()
                )) > dto.FechaHora);

            if (profesionalOcupado)
                return Conflict("El profesional ya tiene una cita en ese horario.");

            // Verificar que el mismo cliente no tenga otra cita a esa hora (RN-04)
            var clienteOcupado = await _context.Citas.AnyAsync(c =>
                c.IdCliente == idCliente &&
                c.Estado != "Cancelada" &&
                c.FechaHora < dto.FechaHora.Add(TimeSpan.FromMinutes(servicio.DuracionMin)) &&
                c.FechaHora.Add(TimeSpan.FromMinutes(
                    _context.Servicios.Where(s => s.IdServicio == c.IdServicio).Select(s => s.DuracionMin).FirstOrDefault()
                )) > dto.FechaHora);

            if (clienteOcupado)
                return Conflict("Ya tienes una cita agendada en ese horario que se solapa.");

            var cita = new Cita
            {
                IdCliente = idCliente,
                IdServicio = dto.IdServicio,
                IdProfesional = dto.IdProfesional,
                IdSede = dto.IdSede,
                FechaHora = dto.FechaHora,
                Estado = "Agendada",
                PrecioFinal = servicio.Precio
            };

            _context.Citas.Add(cita);

            // RF-07: Crear notificación de confirmación automática al cliente
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = idCliente,
                Mensaje = $"Tu cita de {servicio.Nombre} ha sido confirmada para el {dto.FechaHora:dd/MM/yyyy 'a las' HH:mm}.",
                Tipo = "Confirmacion",
                FechaCreacion = DateTime.UtcNow
            });

            // RF-13: Notificar al profesional sobre nueva cita
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = dto.IdProfesional,
                Mensaje = $"Tienes una nueva cita de {servicio.Nombre} para el {dto.FechaHora:dd/MM/yyyy 'a las' HH:mm}.",
                Tipo = "NuevaCita",
                FechaCreacion = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetHistorial), new { idCliente }, cita);
        }

        // ─────────────────────────────────────────────────────────────
        // RF-04 | Modificación de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>Modifica la fecha/hora, sede o profesional de una cita existente.</summary>
        [HttpPut("{idCliente}/citas/{idCita}")]
        public async Task<IActionResult> ModificarCita(Guid idCliente, Guid idCita, [FromBody] ModificarCitaDto dto)
        {
            var cita = await _context.Citas
                .Include(c => c.Servicio)
                .FirstOrDefaultAsync(c => c.IdCita == idCita && c.IdCliente == idCliente);

            if (cita == null) return NotFound("Cita no encontrada.");
            if (cita.Estado == "Cancelada") return BadRequest("No se puede modificar una cita cancelada.");
            if (cita.Estado == "Completada") return BadRequest("No se puede modificar una cita completada.");

            // Validar disponibilidad en el nuevo horario
            var diaSemana = dto.NuevaFechaHora.DayOfWeek;
            var horaInicio = dto.NuevaFechaHora.TimeOfDay;
            var duracion = cita.Servicio?.DuracionMin ?? 60;
            var horaFin = horaInicio.Add(TimeSpan.FromMinutes(duracion));

            var tieneDisponibilidad = await _context.Disponibilidades.AnyAsync(d =>
                d.IdProfesional == cita.IdProfesional &&
                d.DiaSemana == diaSemana &&
                d.HoraInicio <= horaInicio &&
                d.HoraFin >= horaFin &&
                d.Estado == "Disponible");

            if (!tieneDisponibilidad)
                return Conflict("El profesional no tiene disponibilidad en el nuevo horario.");

            var profesionalOcupado = await _context.Citas.AnyAsync(c =>
                c.IdProfesional == cita.IdProfesional &&
                c.IdCita != idCita &&
                c.Estado != "Cancelada" &&
                c.FechaHora == dto.NuevaFechaHora);

            if (profesionalOcupado)
                return Conflict("El profesional ya tiene una cita en el nuevo horario.");

            var fechaAnterior = cita.FechaHora;
            cita.FechaHora = dto.NuevaFechaHora;
            if (dto.IdSede.HasValue) cita.IdSede = dto.IdSede.Value;

            // RF-07: Notificación de modificación
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = idCliente,
                Mensaje = $"Tu cita ha sido reprogramada de {fechaAnterior:dd/MM/yyyy HH:mm} a {dto.NuevaFechaHora:dd/MM/yyyy HH:mm}.",
                Tipo = "Modificacion",
                FechaCreacion = DateTime.UtcNow
            });

            // RF-13: Notificar al profesional
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = cita.IdProfesional,
                Mensaje = $"Una cita fue reprogramada de {fechaAnterior:dd/MM/yyyy HH:mm} a {dto.NuevaFechaHora:dd/MM/yyyy HH:mm}.",
                Tipo = "CitaModificada",
                FechaCreacion = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-05 | Cancelación de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>Cancela una cita del cliente y libera el horario automáticamente.</summary>
        [HttpDelete("{idCliente}/citas/{idCita}")]
        public async Task<IActionResult> CancelarCita(Guid idCliente, Guid idCita)
        {
            var cita = await _context.Citas
                .Include(c => c.Servicio)
                .FirstOrDefaultAsync(c => c.IdCita == idCita && c.IdCliente == idCliente);

            if (cita == null) return NotFound("Cita no encontrada.");
            if (cita.Estado == "Cancelada") return BadRequest("La cita ya está cancelada.");
            if (cita.Estado == "Completada") return BadRequest("No se puede cancelar una cita completada.");

            cita.Estado = "Cancelada";

            // RF-07: Notificación de cancelación al cliente
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = idCliente,
                Mensaje = $"Tu cita de {cita.Servicio?.Nombre} del {cita.FechaHora:dd/MM/yyyy 'a las' HH:mm} ha sido cancelada.",
                Tipo = "Cancelacion",
                FechaCreacion = DateTime.UtcNow
            });

            // RF-13: Notificar al profesional
            _context.Notificaciones.Add(new Notificacion
            {
                IdDestinatario = cita.IdProfesional,
                Mensaje = $"Una cita del {cita.FechaHora:dd/MM/yyyy 'a las' HH:mm} fue cancelada por el cliente.",
                Tipo = "CitaCancelada",
                FechaCreacion = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-06 | Visualización de disponibilidad en tiempo real
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Devuelve los horarios disponibles de un profesional para un servicio y fecha dados.
        /// Excluye los horarios ya reservados por otras citas.
        /// </summary>
        [HttpGet("disponibilidad")]
        public async Task<ActionResult<IEnumerable<HorarioDisponibleDto>>> GetHorariosDisponibles(
            [FromQuery] Guid idProfesional,
            [FromQuery] Guid idServicio,
            [FromQuery] DateTime fecha)
        {
            var servicio = await _context.Servicios.FindAsync(idServicio);
            if (servicio == null) return NotFound("Servicio no encontrado.");

            var diaSemana = fecha.DayOfWeek;

            // Bloques de disponibilidad del profesional para ese día
            var bloques = await _context.Disponibilidades
                .Where(d => d.IdProfesional == idProfesional
                         && d.DiaSemana == diaSemana
                         && d.Estado == "Disponible"
                         && (!d.FechaExcepcion.HasValue || d.FechaExcepcion.Value.Date != fecha.Date))
                .ToListAsync();

            // Citas ya agendadas del profesional ese día
            var citasExistentes = await _context.Citas
                .Where(c => c.IdProfesional == idProfesional
                         && c.FechaHora.Date == fecha.Date
                         && c.Estado != "Cancelada")
                .ToListAsync();

            var duracion = TimeSpan.FromMinutes(servicio.DuracionMin);
            var horarios = new List<HorarioDisponibleDto>();

            foreach (var bloque in bloques)
            {
                var slot = bloque.HoraInicio;
                while (slot + duracion <= bloque.HoraFin)
                {
                    var inicio = fecha.Date.Add(slot);
                    var fin = inicio.Add(duracion);

                    // Verificar que no haya cita solapada
                    var ocupado = citasExistentes.Any(c =>
                        c.FechaHora < fin && c.FechaHora.Add(TimeSpan.FromMinutes(60)) > inicio);

                    if (!ocupado)
                    {
                        horarios.Add(new HorarioDisponibleDto
                        {
                            FechaHoraInicio = inicio,
                            FechaHoraFin = fin,
                            Disponible = true
                        });
                    }

                    slot = slot.Add(duracion);
                }
            }

            return Ok(horarios);
        }

        // ─────────────────────────────────────────────────────────────
        // RF-09 | Historial de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene el historial de citas del cliente (pasadas y futuras).</summary>
        [HttpGet("{idCliente}/citas")]
        public async Task<ActionResult<IEnumerable<Cita>>> GetHistorial(
            Guid idCliente,
            [FromQuery] string? estado,
            [FromQuery] bool? soloHistorial)
        {
            var query = _context.Citas
                .Include(c => c.Servicio)
                .Include(c => c.Profesional).ThenInclude(p => p!.Usuario)
                .Include(c => c.Sede)
                .Where(c => c.IdCliente == idCliente)
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(c => c.Estado == estado);

            if (soloHistorial == true)
                query = query.Where(c => c.FechaHora < DateTime.UtcNow);

            return await query.OrderByDescending(c => c.FechaHora).ToListAsync();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-08 | Recordatorios (consulta de notificaciones del cliente)
        // ─────────────────────────────────────────────────────────────

        /// <summary>Devuelve las notificaciones/recordatorios pendientes del cliente.</summary>
        [HttpGet("{idCliente}/notificaciones")]
        public async Task<ActionResult<IEnumerable<NotificacionDto>>> GetNotificaciones(Guid idCliente)
        {
            var notificaciones = await _context.Notificaciones
                .Where(n => n.IdDestinatario == idCliente && !n.Leida)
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

        /// <summary>Marca una notificación del cliente como leída.</summary>
        [HttpPut("{idCliente}/notificaciones/{idNotificacion}/leida")]
        public async Task<IActionResult> MarcarLeida(Guid idCliente, Guid idNotificacion)
        {
            var notif = await _context.Notificaciones
                .FirstOrDefaultAsync(n => n.IdNotificacion == idNotificacion && n.IdDestinatario == idCliente);

            if (notif == null) return NotFound();
            notif.Leida = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-10 | Gestión de perfil del cliente
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene el perfil del cliente.</summary>
        [HttpGet("{idCliente}/perfil")]
        public async Task<ActionResult<Cliente>> GetPerfil(Guid idCliente)
        {
            var cliente = await _context.Clientes
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(c => c.IdCliente == idCliente);

            if (cliente == null) return NotFound();
            return Ok(cliente);
        }

        /// <summary>Actualiza el perfil del cliente.</summary>
        [HttpPut("{idCliente}/perfil")]
        public async Task<IActionResult> ActualizarPerfil(Guid idCliente, [FromBody] ActualizarPerfilClienteDto dto)
        {
            var cliente = await _context.Clientes
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(c => c.IdCliente == idCliente);

            if (cliente == null) return NotFound();

            cliente.Preferencias = dto.Preferencias;
            cliente.FechaNacimiento = dto.FechaNacimiento;

            if (cliente.Usuario != null)
            {
                cliente.Usuario.NombreCompleto = dto.NombreCompleto;
                cliente.Usuario.Telefono = dto.Telefono;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RN-14 | Calificación de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>Permite al cliente calificar una cita completada.</summary>
        [HttpPost("{idCliente}/citas/{idCita}/calificar")]
        public async Task<IActionResult> CalificarCita(Guid idCliente, Guid idCita, [FromBody] CalificarCitaDto dto)
        {
            var cita = await _context.Citas
                .FirstOrDefaultAsync(c => c.IdCita == idCita && c.IdCliente == idCliente);

            if (cita == null) return NotFound("Cita no encontrada.");
            if (cita.Estado != "Completada" && cita.Estado != "Atendida") 
                return BadRequest("Solo se pueden calificar citas atendidas o completadas.");

            if (dto.Puntuacion < 1 || dto.Puntuacion > 5)
                return BadRequest("La puntuación debe estar entre 1 y 5.");

            cita.Puntuacion = dto.Puntuacion;
            cita.ComentarioCliente = dto.Comentario;

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
