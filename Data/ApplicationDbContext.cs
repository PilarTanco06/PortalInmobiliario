using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PortalInmobiliario.Models;

namespace PortalInmobiliario.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Inmueble> Inmuebles { get; set; }
        public DbSet<Visita> Visitas { get; set; }
        public DbSet<Reserva> Reservas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Restricciones
            modelBuilder.Entity<Inmueble>()
                .HasIndex(i => i.Codigo)
                .IsUnique();

            modelBuilder.Entity<Inmueble>()
                .Property(i => i.Precio)
                .IsRequired();

            modelBuilder.Entity<Inmueble>()
                .Property(i => i.MetrosCuadrados)
                .IsRequired();

            modelBuilder.Entity<Visita>()
                .HasOne<Inmueble>()
                .WithMany()
                .HasForeignKey(v => v.InmuebleId);

            modelBuilder.Entity<Reserva>()
                .HasOne<Inmueble>()
                .WithMany()
                .HasForeignKey(r => r.InmuebleId);

            // Semilla de inmuebles
            modelBuilder.Entity<Inmueble>().HasData(
                new Inmueble { Id = 1, Codigo = "A101", Titulo = "Departamento céntrico", Imagen = "dep1.jpg", Tipo = "Departamento", Ciudad = "Lima", Direccion = "Av. Siempre Viva 123", Dormitorios = 2, Banos = 1, MetrosCuadrados = 70, Precio = 120000, Activo = true },
                new Inmueble { Id = 2, Codigo = "C202", Titulo = "Casa con jardín", Imagen = "casa1.jpg", Tipo = "Casa", Ciudad = "Cusco", Direccion = "Calle Los Andes 456", Dormitorios = 3, Banos = 2, MetrosCuadrados = 120, Precio = 220000, Activo = true },
                new Inmueble { Id = 3, Codigo = "O303", Titulo = "Oficina moderna", Imagen = "oficina1.jpg", Tipo = "Oficina", Ciudad = "Arequipa", Direccion = "Jr. Empresarial 789", Dormitorios = 0, Banos = 1, MetrosCuadrados = 50, Precio = 80000, Activo = true }
            );
        }
    }
}
