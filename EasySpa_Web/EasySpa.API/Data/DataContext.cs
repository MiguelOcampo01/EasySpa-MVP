using EasySpa.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace EasySpa.API.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Administrador> Administradores { get; set; }
        public DbSet<Profesional> Profesionales { get; set; }
        public DbSet<Servicio> Servicios { get; set; }
        public DbSet<Sede> Sedes { get; set; }
        public DbSet<Cita> Citas { get; set; }
        public DbSet<Disponibilidad> Disponibilidades { get; set; }
        public DbSet<Notificacion> Notificaciones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Relaciones
            modelBuilder.Entity<Cliente>()
                .HasOne(c => c.Usuario)
                .WithMany()
                .HasForeignKey(c => c.IdUser);

            modelBuilder.Entity<Administrador>()
                .HasOne(a => a.Usuario)
                .WithMany()
                .HasForeignKey(a => a.IdUser);

            modelBuilder.Entity<Profesional>()
                .HasOne(p => p.Usuario)
                .WithMany()
                .HasForeignKey(p => p.IdUser);

            // ── IDs fijos para que EnsureCreated no duplique ──────────────
            var sedeId        = new Guid("11111111-1111-1111-1111-111111111111");
            var servicioId    = new Guid("22222222-2222-2222-2222-222222222222");

            var userProfId    = new Guid("33333333-3333-3333-3333-333333333333");
            var profesionalId = new Guid("44444444-4444-4444-4444-444444444444");

            var userAdminId   = new Guid("55555555-5555-5555-5555-555555555555");
            var adminId       = new Guid("66666666-6666-6666-6666-666666666666");

            var userClienteId = new Guid("77777777-7777-7777-7777-777777777777");
            var clienteId     = new Guid("88888888-8888-8888-8888-888888888888");

            // ── Sede ──────────────────────────────────────────────────────
            modelBuilder.Entity<Sede>().HasData(new Sede
            {
                IdSede           = sedeId,
                Nombre           = "EasySpa Central",
                Direccion        = "Calle 10 #45-67",
                Ciudad           = "Medellín",
                Telefono         = "1234567",
                Email            = "central@easyspa.com",
                Estado           = "Activa",
                HorarioApertura  = new TimeSpan(8, 0, 0),
                HorarioCierre    = new TimeSpan(20, 0, 0)
            });

            // ── Servicio ──────────────────────────────────────────────────
            modelBuilder.Entity<Servicio>().HasData(new Servicio
            {
                IdServicio       = servicioId,
                Nombre           = "Masaje Relajante",
                Descripcion      = "Masaje de 60 minutos con aceites esenciales.",
                DuracionMin      = 60,
                Precio           = 80000,
                CategoriaServicio= "Bienestar",
                Activo           = true
            });

            // ── Usuario Profesional ───────────────────────────────────────
            modelBuilder.Entity<Usuario>().HasData(new Usuario
            {
                IdUser           = userProfId,
                NombreCompleto   = "Dr. Carlos Ruiz",
                CorreoElectronico= "carlos.ruiz@easyspa.com",
                Contrasenia      = "123456",
                Telefono         = "3001234567",
                Rol              = Roles.Profesional,
                Estado           = "Activo",
                FechaRegistro    = new DateTime(2026, 1, 1)
            });

            modelBuilder.Entity<Profesional>().HasData(new Profesional
            {
                IdProfesional    = profesionalId,
                IdUser           = userProfId,
                Especialidad     = "Fisioterapeuta",
                Descripcion      = "Especialista en masajes deportivos y terapéuticos.",
                Estado           = "Activo"
            });

            // ── Usuario Administrador ─────────────────────────────────────
            modelBuilder.Entity<Usuario>().HasData(new Usuario
            {
                IdUser           = userAdminId,
                NombreCompleto   = "Administrador EasySpa",
                CorreoElectronico= "admin@easyspa.com",
                Contrasenia      = "Admin123",
                Telefono         = "3000000000",
                Rol              = Roles.Administrador,
                Estado           = "Activo",
                FechaRegistro    = new DateTime(2026, 1, 1)
            });

            modelBuilder.Entity<Administrador>().HasData(new Administrador
            {
                IdAdministrador  = adminId,
                IdUser           = userAdminId,
                NivelAcceso      = 1
            });

            // ── Usuario Cliente de prueba ─────────────────────────────────
            modelBuilder.Entity<Usuario>().HasData(new Usuario
            {
                IdUser           = userClienteId,
                NombreCompleto   = "Cliente Demo",
                CorreoElectronico= "cliente@easyspa.com",
                Contrasenia      = "Cliente123",
                Telefono         = "3109876543",
                Rol              = Roles.Cliente,
                Estado           = "Activo",
                FechaRegistro    = new DateTime(2026, 1, 1)
            });

            modelBuilder.Entity<Cliente>().HasData(new Cliente
            {
                IdCliente        = clienteId,
                IdUser           = userClienteId,
                FechaNacimiento  = new DateTime(1995, 6, 15),
                Preferencias     = "Masajes relajantes"
            });
        }
    }
}
