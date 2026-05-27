using EasySpa.API.Data;
using EasySpa.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProfesionalesController : ControllerBase
    {
        private readonly DataContext _context;

        public ProfesionalesController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Profesional>>> GetProfesionales()
        {
            return await _context.Profesionales
                .Include(p => p.Usuario)
                .Where(p => p.Estado == "Activo")
                .ToListAsync();
        }
    }
}
