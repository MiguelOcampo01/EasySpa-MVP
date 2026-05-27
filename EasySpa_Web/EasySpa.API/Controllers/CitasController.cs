using EasySpa.API.Data;
using EasySpa.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CitasController : ControllerBase
    {
        private readonly DataContext _context;

        public CitasController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Cita>>> GetCitas()
        {
            return await _context.Citas
                .Include(c => c.Cliente)
                .Include(c => c.Servicio)
                .Include(c => c.Profesional)
                .Include(c => c.Sede)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Cita>> PostCita(Cita cita)
        {
            // RN-03: Cada cita debe estar asociada obligatoriamente a un cliente, servicio, sede y profesional
            if (cita.IdCliente == Guid.Empty || cita.IdServicio == Guid.Empty || 
                cita.IdProfesional == Guid.Empty || cita.IdSede == Guid.Empty)
            {
                return BadRequest("Todos los campos (Cliente, Servicio, Profesional, Sede) son obligatorios.");
            }

            // Validation: RN-01 and RN-02 (simplified for MVP)
            var existeCita = await _context.Citas.AnyAsync(c => 
                c.IdProfesional == cita.IdProfesional && 
                c.FechaHora == cita.FechaHora &&
                c.Estado != "Cancelada");

            if (existeCita)
            {
                return BadRequest("El profesional ya tiene una cita en ese horario.");
            }

            _context.Citas.Add(cita);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetCitas", new { id = cita.IdCita }, cita);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelarCita(Guid id)
        {
            var cita = await _context.Citas.FindAsync(id);
            if (cita == null)
            {
                return NotFound();
            }

            cita.Estado = "Cancelada";
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
