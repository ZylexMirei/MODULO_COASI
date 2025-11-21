using Microsoft.EntityFrameworkCore;
using ProyectoLoginOTP.Api.Controllers;
using ProyectoLoginOTP.Api.Models;

namespace ProyectoLoginOTP.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Usuario> Usuarios { get; set; } = null!;
        public DbSet<Permiso> Permisos { get; set; } = null!;
        public DbSet<Recuperatorio> Recuperatorios { get; set; } = null!;
        public DbSet<Asistencia> Asistencias { get; set; } = null!;
        public DbSet<Horario> Horarios { get; set; } = null!;

        // ✅ CAMBIO: Usar MateriaEntity en lugar de Materia
        public DbSet<MateriaEntity> Materias { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Asistencia>()
                .Property(a => a.Latitud)
                .HasPrecision(10, 8);

            modelBuilder.Entity<Asistencia>()
                .Property(a => a.Longitud)
                .HasPrecision(11, 8);

            // Configurar MateriaEntity
            modelBuilder.Entity<MateriaEntity>()
                .Property(m => m.ParalelosJson)
                .HasColumnType("nvarchar(max)");
        }
    }
}