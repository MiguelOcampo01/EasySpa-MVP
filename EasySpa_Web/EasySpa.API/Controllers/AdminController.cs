using EasySpa.API.Data;
using EasySpa.Shared.Models;
using EasySpa.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    /// <summary>
    /// RF-14: Gestión administrativa de citas
    /// RF-15: Gestión de profesionales
    /// RF-16: Gestión de servicios
    /// RF-17: Gestión de sedes
    /// RF-18: Generación de reportes
    /// RF-20: Control de acceso por roles
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly DataContext _context;

        public AdminController(DataContext context)
        {
            _context = context;
        }

        // ─────────────────────────────────────────────────────────────
        // RF-14 | Gestión administrativa de citas
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todas las citas del spa con detalle completo.</summary>
        [HttpGet("citas")]
        public async Task<ActionResult<IEnumerable<Cita>>> GetTodasLasCitas(
            [FromQuery] string? estado,
            [FromQuery] Guid? idSede,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            var query = _context.Citas
                .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
                .Include(c => c.Servicio)
                .Include(c => c.Profesional).ThenInclude(p => p!.Usuario)
                .Include(c => c.Sede)
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(c => c.Estado == estado);

            if (idSede.HasValue)
                query = query.Where(c => c.IdSede == idSede.Value);

            if (desde.HasValue)
                query = query.Where(c => c.FechaHora >= desde.Value);

            if (hasta.HasValue)
                query = query.Where(c => c.FechaHora <= hasta.Value);

            return await query.OrderByDescending(c => c.FechaHora).ToListAsync();
        }

        /// <summary>Obtiene una cita específica por ID.</summary>
        [HttpGet("citas/{id}")]
        public async Task<ActionResult<Cita>> GetCita(Guid id)
        {
            var cita = await _context.Citas
                .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
                .Include(c => c.Servicio)
                .Include(c => c.Profesional).ThenInclude(p => p!.Usuario)
                .Include(c => c.Sede)
                .FirstOrDefaultAsync(c => c.IdCita == id);

            if (cita == null) return NotFound();
            return Ok(cita);
        }

        /// <summary>Actualiza el estado de una cita (admin puede forzar cualquier estado).</summary>
        [HttpPut("citas/{id}/estado")]
        public async Task<IActionResult> ActualizarEstadoCita(Guid id, [FromBody] string nuevoEstado)
        {
            var estadosValidos = new[] { "Agendada", "Confirmada", "Cancelada", "Atendida", "Completada", "NoAsistio" };
            if (!estadosValidos.Contains(nuevoEstado))
                return BadRequest($"Estado inválido. Valores permitidos: {string.Join(", ", estadosValidos)}");

            var cita = await _context.Citas.FindAsync(id);
            if (cita == null) return NotFound();

            cita.Estado = nuevoEstado;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-15 | Gestión de profesionales
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todos los profesionales (activos e inactivos).</summary>
        [HttpGet("profesionales")]
        public async Task<ActionResult<IEnumerable<Profesional>>> GetProfesionales([FromQuery] string? estado)
        {
            var query = _context.Profesionales
                .Include(p => p.Usuario)
                .Include(p => p.Disponibilidades)
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(p => p.Estado == estado);

            return await query.ToListAsync();
        }

        /// <summary>Registra un nuevo profesional junto con su usuario.</summary>
        [HttpPost("profesionales")]
        public async Task<ActionResult<Profesional>> CrearProfesional([FromBody] CrearProfesionalDto dto)
        {
            if (await _context.Usuarios.AnyAsync(u => u.CorreoElectronico == dto.CorreoElectronico))
                return BadRequest("El correo ya está registrado.");

            var usuario = new Usuario
            {
                NombreCompleto = dto.NombreCompleto,
                CorreoElectronico = dto.CorreoElectronico,
                Contrasenia = dto.Contrasenia,
                Telefono = dto.Telefono,
                Rol = Roles.Profesional
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            var profesional = new Profesional
            {
                IdUser = usuario.IdUser,
                Especialidad = dto.Especialidad,
                Descripcion = dto.Descripcion,
                FotoURL = dto.FotoURL ?? string.Empty,
                Estado = "Activo"
            };

            _context.Profesionales.Add(profesional);
            await _context.SaveChangesAsync();

            profesional.Usuario = usuario;
            return CreatedAtAction(nameof(GetProfesionales), new { id = profesional.IdProfesional }, profesional);
        }

        /// <summary>Edita un profesional existente.</summary>
        [HttpPut("profesionales/{id}")]
        public async Task<IActionResult> EditarProfesional(Guid id, [FromBody] EditarProfesionalDto dto)
        {
            var profesional = await _context.Profesionales
                .Include(p => p.Usuario)
                .FirstOrDefaultAsync(p => p.IdProfesional == id);

            if (profesional == null) return NotFound();

            profesional.Especialidad = dto.Especialidad;
            profesional.Descripcion = dto.Descripcion;
            profesional.FotoURL = dto.FotoURL ?? profesional.FotoURL;
            profesional.Estado = dto.Estado;

            if (profesional.Usuario != null)
            {
                profesional.Usuario.NombreCompleto = dto.NombreCompleto;
                profesional.Usuario.Telefono = dto.Telefono;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Elimina (desactiva) un profesional.</summary>
        [HttpDelete("profesionales/{id}")]
        public async Task<IActionResult> EliminarProfesional(Guid id)
        {
            var profesional = await _context.Profesionales
                .Include(p => p.Usuario)
                .FirstOrDefaultAsync(p => p.IdProfesional == id);

            if (profesional == null) return NotFound();

            // Baja lógica: inactivar en lugar de borrar físicamente
            profesional.Estado = "Inactivo";
            if (profesional.Usuario != null)
                profesional.Usuario.Estado = "Inactivo";

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-20 | Control de acceso por roles y gestión de usuarios
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todos los usuarios registrados.</summary>
        [HttpGet("usuarios")]
        public async Task<ActionResult<IEnumerable<Usuario>>> GetUsuarios()
        {
            var usuarios = await _context.Usuarios
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();
            
            // Ocultar contraseñas
            usuarios.ForEach(u => u.Contrasenia = "********");
            return Ok(usuarios);
        }

        /// <summary>Cambia el rol de un usuario.</summary>
        [HttpPut("usuarios/{id}/rol")]
        public async Task<IActionResult> CambiarRol(Guid id, [FromBody] string nuevoRol)
        {
            var rolesValidos = new[] { Roles.Administrador, Roles.Profesional, Roles.Cliente };
            if (!rolesValidos.Contains(nuevoRol))
                return BadRequest("Rol inválido.");

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return NotFound();

            usuario.Rol = nuevoRol;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Cambia el estado de un usuario (Activo/Inactivo).</summary>
        [HttpPut("usuarios/{id}/estado")]
        public async Task<IActionResult> CambiarEstadoUsuario(Guid id, [FromBody] string nuevoEstado)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return NotFound();

            usuario.Estado = nuevoEstado;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-16 | Gestión de servicios
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todos los servicios (activos e inactivos).</summary>
        [HttpGet("servicios")]
        public async Task<ActionResult<IEnumerable<Servicio>>> GetServicios([FromQuery] bool? activo)
        {
            var query = _context.Servicios.AsQueryable();
            if (activo.HasValue)
                query = query.Where(s => s.Activo == activo.Value);
            return await query.ToListAsync();
        }

        /// <summary>Crea un nuevo servicio.</summary>
        [HttpPost("servicios")]
        public async Task<ActionResult<Servicio>> CrearServicio([FromBody] Servicio servicio)
        {
            servicio.IdServicio = Guid.NewGuid();
            servicio.Activo = true;
            _context.Servicios.Add(servicio);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetServicios), new { id = servicio.IdServicio }, servicio);
        }

        /// <summary>Edita un servicio existente.</summary>
        [HttpPut("servicios/{id}")]
        public async Task<IActionResult> EditarServicio(Guid id, [FromBody] Servicio dto)
        {
            var servicio = await _context.Servicios.FindAsync(id);
            if (servicio == null) return NotFound();

            servicio.Nombre = dto.Nombre;
            servicio.Descripcion = dto.Descripcion;
            servicio.DuracionMin = dto.DuracionMin;
            servicio.Precio = dto.Precio;
            servicio.CategoriaServicio = dto.CategoriaServicio;
            servicio.ImagenURL = dto.ImagenURL;
            servicio.Activo = dto.Activo;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Elimina (desactiva) un servicio.</summary>
        [HttpDelete("servicios/{id}")]
        public async Task<IActionResult> EliminarServicio(Guid id)
        {
            var servicio = await _context.Servicios.FindAsync(id);
            if (servicio == null) return NotFound();

            servicio.Activo = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-17 | Gestión de sedes
        // ─────────────────────────────────────────────────────────────

        /// <summary>Obtiene todas las sedes.</summary>
        [HttpGet("sedes")]
        public async Task<ActionResult<IEnumerable<Sede>>> GetSedes([FromQuery] string? estado)
        {
            var query = _context.Sedes.AsQueryable();
            if (!string.IsNullOrEmpty(estado))
                query = query.Where(s => s.Estado == estado);
            return await query.ToListAsync();
        }

        /// <summary>Registra una nueva sede.</summary>
        [HttpPost("sedes")]
        public async Task<ActionResult<Sede>> CrearSede([FromBody] Sede sede)
        {
            sede.IdSede = Guid.NewGuid();
            sede.Estado = "Activa";
            _context.Sedes.Add(sede);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetSedes), new { id = sede.IdSede }, sede);
        }

        /// <summary>Edita una sede existente.</summary>
        [HttpPut("sedes/{id}")]
        public async Task<IActionResult> EditarSede(Guid id, [FromBody] Sede dto)
        {
            var sede = await _context.Sedes.FindAsync(id);
            if (sede == null) return NotFound();

            sede.Nombre = dto.Nombre;
            sede.Direccion = dto.Direccion;
            sede.Ciudad = dto.Ciudad;
            sede.Telefono = dto.Telefono;
            sede.Email = dto.Email;
            sede.Estado = dto.Estado;
            sede.HorarioApertura = dto.HorarioApertura;
            sede.HorarioCierre = dto.HorarioCierre;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Elimina (desactiva) una sede.</summary>
        [HttpDelete("sedes/{id}")]
        public async Task<IActionResult> EliminarSede(Guid id)
        {
            var sede = await _context.Sedes.FindAsync(id);
            if (sede == null) return NotFound();

            sede.Estado = "Inactiva";
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // RF-18 | Generación de reportes
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Reporte de ocupación, cancelaciones, inasistencias e ingresos.
        /// Parámetros opcionales: sede, rango de fechas.
        /// </summary>
        [HttpGet("reportes/general")]
        public async Task<ActionResult<ReporteGeneralDto>> GetReporteGeneral(
            [FromQuery] Guid? idSede,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            desde ??= DateTime.Today.AddMonths(-1);
            hasta ??= DateTime.Today.AddDays(1);

            var query = _context.Citas
                .Include(c => c.Servicio)
                .Where(c => c.FechaHora >= desde && c.FechaHora <= hasta);

            if (idSede.HasValue)
                query = query.Where(c => c.IdSede == idSede.Value);

            var citas = await query.ToListAsync();

            var reporte = new ReporteGeneralDto
            {
                Desde = desde.Value,
                Hasta = hasta.Value,
                TotalCitas = citas.Count,
                CitasAgendadas = citas.Count(c => c.Estado == "Agendada"),
                CitasCompletadas = citas.Count(c => c.Estado == "Completada"),
                CitasCanceladas = citas.Count(c => c.Estado == "Cancelada"),
                CitasNoAsistio = citas.Count(c => c.Estado == "NoAsistio"),
                IngresosTotales = citas.Where(c => c.Estado == "Completada").Sum(c => c.PrecioFinal),
                TasaOcupacion = citas.Count > 0
                    ? Math.Round((double)citas.Count(c => c.Estado == "Completada") / citas.Count * 100, 2)
                    : 0
            };

            return Ok(reporte);
        }

        /// <summary>Reporte de ingresos agrupados por servicio.</summary>
        [HttpGet("reportes/servicios")]
        public async Task<ActionResult<IEnumerable<ReporteServicioDto>>> GetReporteServicios(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            desde ??= DateTime.Today.AddMonths(-1);
            hasta ??= DateTime.Today.AddDays(1);

            var resultado = await _context.Citas
                .Include(c => c.Servicio)
                .Where(c => c.FechaHora >= desde && c.FechaHora <= hasta && c.Estado == "Completada")
                .GroupBy(c => new { c.IdServicio, c.Servicio!.Nombre })
                .Select(g => new ReporteServicioDto
                {
                    IdServicio = g.Key.IdServicio,
                    NombreServicio = g.Key.Nombre,
                    TotalCitas = g.Count(),
                    Ingresos = g.Sum(c => c.PrecioFinal)
                })
                .OrderByDescending(r => r.Ingresos)
                .ToListAsync();

            return Ok(resultado);
        }

        /// <summary>Reporte de rendimiento por profesional.</summary>
        [HttpGet("reportes/profesionales")]
        public async Task<ActionResult<IEnumerable<ReporteProfesionalDto>>> GetReporteProfesionales(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            desde ??= DateTime.Today.AddMonths(-1);
            hasta ??= DateTime.Today.AddDays(1);

            var resultado = await _context.Citas
                .Include(c => c.Profesional).ThenInclude(p => p!.Usuario)
                .Where(c => c.FechaHora >= desde && c.FechaHora <= hasta)
                .GroupBy(c => new { c.IdProfesional, c.Profesional!.Usuario!.NombreCompleto })
                .Select(g => new ReporteProfesionalDto
                {
                    IdProfesional = g.Key.IdProfesional,
                    NombreProfesional = g.Key.NombreCompleto,
                    TotalCitas = g.Count(),
                    CitasCompletadas = g.Count(c => c.Estado == "Completada"),
                    CitasCanceladas = g.Count(c => c.Estado == "Cancelada"),
                    Ingresos = g.Where(c => c.Estado == "Completada").Sum(c => c.PrecioFinal)
                })
                .OrderByDescending(r => r.Ingresos)
                .ToListAsync();

            return Ok(resultado);
        }

        // ─────────────────────────────────────────────────────────────
        // RF-08 | Gestión de recordatorios
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Genera recordatorios automáticos para todas las citas del día siguiente.
        /// Este endpoint simula la tarea automática del sistema.
        /// </summary>
        [HttpPost("recordatorios/generar")]
        public async Task<IActionResult> GenerarRecordatorios()
        {
            var mañana = DateTime.Today.AddDays(1);
            var citas = await _context.Citas
                .Include(c => c.Servicio)
                .Where(c => c.FechaHora.Date == mañana && c.Estado == "Agendada")
                .ToListAsync();

            int recordatoriosEnviados = 0;
            foreach (var cita in citas)
            {
                // Evitar duplicados si ya existe un recordatorio para esta cita hoy
                var yaExiste = await _context.Notificaciones.AnyAsync(n =>
                    n.IdDestinatario == cita.IdCliente &&
                    n.Tipo == "Recordatorio" &&
                    n.FechaCreacion.Date == DateTime.Today);

                if (!yaExiste)
                {
                    _context.Notificaciones.Add(new Notificacion
                    {
                        IdDestinatario = cita.IdCliente,
                        Mensaje = $"Recordatorio: Mañana tienes una cita de {cita.Servicio?.Nombre} a las {cita.FechaHora:HH:mm}.",
                        Tipo = "Recordatorio",
                        FechaCreacion = DateTime.UtcNow
                    });
                    recordatoriosEnviados++;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { Mensaje = $"Se generaron {recordatoriosEnviados} recordatorios." });
        }
    }
}
