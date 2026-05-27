using EasySpa.API.Data;
using EasySpa.Shared.Models;
using EasySpa.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Controllers
{
    /// <summary>
    /// RF-01: Registro de usuarios (crea el usuario y el perfil de Cliente)
    /// RF-02: Autenticación de usuarios por rol
    /// RF-20: Control de acceso por roles (el rol viaja en la respuesta de login)
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly DataContext _context;

        public UsuariosController(DataContext context)
        {
            _context = context;
        }

        // RF-02 | Autenticación
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginDto login)
        {
            var user = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.CorreoElectronico == login.Email &&
                    u.Contrasenia == login.Password &&
                    u.Estado == "Activo");

            if (user == null)
                return Unauthorized("Credenciales incorrectas o usuario inactivo.");

            Guid? idPerfil = null;
            switch (user.Rol)
            {
                case Roles.Cliente:
                    var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.IdUser == user.IdUser);
                    idPerfil = cliente?.IdCliente;
                    break;
                case Roles.Profesional:
                    var prof = await _context.Profesionales.FirstOrDefaultAsync(p => p.IdUser == user.IdUser);
                    idPerfil = prof?.IdProfesional;
                    break;
                case Roles.Administrador:
                    var admin = await _context.Administradores.FirstOrDefaultAsync(a => a.IdUser == user.IdUser);
                    idPerfil = admin?.IdAdministrador;
                    break;
            }

            return Ok(new LoginResponseDto
            {
                IdUser = user.IdUser,
                IdPerfil = idPerfil,
                NombreCompleto = user.NombreCompleto,
                CorreoElectronico = user.CorreoElectronico,
                Rol = user.Rol
            });
        }

        // RF-01 | Registro de cliente
        [HttpPost("register")]
        public async Task<ActionResult<LoginResponseDto>> Register([FromBody] RegistroClienteDto dto)
        {
            if (await _context.Usuarios.AnyAsync(u => u.CorreoElectronico == dto.CorreoElectronico))
                return BadRequest("El correo ya está registrado.");

            var usuario = new Usuario
            {
                NombreCompleto = dto.NombreCompleto,
                CorreoElectronico = dto.CorreoElectronico,
                Contrasenia = dto.Contrasenia,
                Telefono = dto.Telefono,
                Rol = Roles.Cliente,
                FechaRegistro = DateTime.UtcNow,
                Estado = "Activo"
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            var cliente = new Cliente
            {
                IdUser = usuario.IdUser,
                FechaNacimiento = dto.FechaNacimiento,
                Preferencias = string.Empty
            };

            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();

            return Ok(new LoginResponseDto
            {
                IdUser = usuario.IdUser,
                IdPerfil = cliente.IdCliente,
                NombreCompleto = usuario.NombreCompleto,
                CorreoElectronico = usuario.CorreoElectronico,
                Rol = usuario.Rol
            });
        }

        // RF-10 | Consulta de usuario
        [HttpGet("{id}")]
        public async Task<ActionResult<Usuario>> GetUsuario(Guid id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return NotFound();
            usuario.Contrasenia = string.Empty;
            return Ok(usuario);
        }
    }
}
