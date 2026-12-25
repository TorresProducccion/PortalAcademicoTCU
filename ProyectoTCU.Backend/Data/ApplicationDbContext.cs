using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Data;

/// <summary>
/// Contexto de datos principal. Por ahora solo incluye las tablas de Identity
/// (usuarios, roles, claims y tokens). Las entidades de dominio se agregarán
/// con sus respectivos módulos.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    /// <summary>
    /// Claves de los filtros globales de consulta de <see cref="Publicacion"/> (named query
    /// filters de EF Core 10). Permiten ignorar uno sin ignorar el otro (ej.: la papelera del
    /// Admin ignora solo el de borrado lógico, conservando el de compañía activa).
    /// </summary>
    public const string FiltroSoftDelete = "Publicacion_SoftDelete";
    public const string FiltroCompaniaActiva = "Publicacion_CompaniaActiva";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

        // El filtro global de borrado lógico en Publicacion convive con relaciones REQUERIDAS
        // (Comentario y RevisionPublicacion apuntan a Publicacion). EF advierte de una posible
        // interacción; aquí es intencional (al ocultar una publicación, sus dependientes quedan
        // fuera de los Include), por lo que se silencia ese aviso concreto.
        optionsBuilder.ConfigureWarnings(w =>
            w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
    }

    public DbSet<Publicacion> Publicaciones => Set<Publicacion>();
    public DbSet<Compania> Companias => Set<Compania>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<GrupoAcademico> GruposAcademicos => Set<GrupoAcademico>();
    public DbSet<NivelAcademico> NivelesAcademicos => Set<NivelAcademico>();
    public DbSet<UsuarioCompania> UsuarioCompanias => Set<UsuarioCompania>();
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();
    public DbSet<InvitacionActivacion> InvitacionesActivacion => Set<InvitacionActivacion>();
    public DbSet<RevisionPublicacion> RevisionesPublicacion => Set<RevisionPublicacion>();
    public DbSet<Recurso> Recursos => Set<Recurso>();
    public DbSet<Comentario> Comentarios => Set<Comentario>();
    public DbSet<Descarga> Descargas => Set<Descarga>();
    public DbSet<HistorialContrasena> HistorialContrasenas => Set<HistorialContrasena>();
    public DbSet<ConfiguracionInstitucional> ConfiguracionesInstitucionales => Set<ConfiguracionInstitucional>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.NombreCompleto).HasMaxLength(150);
        });

        builder.Entity<ApplicationRole>(e =>
        {
            e.Property(r => r.Descripcion).HasMaxLength(200);
        });

        builder.Entity<Publicacion>(e =>
        {
            e.Property(p => p.Titulo).IsRequired().HasMaxLength(200);
            e.Property(p => p.Slug).IsRequired().HasMaxLength(220);
            e.Property(p => p.Resumen).HasMaxLength(500);
            e.Property(p => p.Estado).HasConversion<int>();
            e.Property(p => p.PortadaArchivo).HasMaxLength(120);
            e.Property(p => p.PdfArchivo).HasMaxLength(120);
            e.Property(p => p.PdfNombreOriginal).HasMaxLength(260);

            // No se permite borrar un catálogo con publicaciones que lo usan.
            e.HasOne(p => p.Categoria)
                .WithMany()
                .HasForeignKey(p => p.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(p => p.Nivel)
                .WithMany()
                .HasForeignKey(p => p.NivelAcademicoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(p => p.Slug).IsUnique();
            e.HasIndex(p => p.Estado);
            e.HasIndex(p => p.Eliminada);

            e.HasOne(p => p.Autor)
                .WithMany()
                .HasForeignKey(p => p.AutorId)
                .OnDelete(DeleteBehavior.SetNull);

            // No se permite borrar una compañía con publicaciones (regla de negocio).
            e.HasOne(p => p.Compania)
                .WithMany()
                .HasForeignKey(p => p.CompaniaId)
                .OnDelete(DeleteBehavior.Restrict);

            // Autor del borrado lógico. NoAction (no SetNull) para evitar el conflicto de
            // "múltiples rutas de cascada" de SQL Server: Publicaciones ya tiene una FK SetNull
            // a AspNetUsers por AutorId. Como los usuarios son baja lógica (nunca se borran
            // físicamente), NoAction no implica pérdida de integridad en la práctica.
            e.HasOne(p => p.EliminadaPor)
                .WithMany()
                .HasForeignKey(p => p.EliminadaPorId)
                .OnDelete(DeleteBehavior.NoAction);

            // Filtros globales CON NOMBRE (EF Core 10). Se aplican en TODAS las consultas
            // (portal, paneles, búsquedas, APIs, joins) salvo que se ignoren explícitamente:
            //  • SoftDelete: oculta las publicaciones en la papelera (borrado lógico).
            //  • CompaniaActiva: oculta las publicaciones cuya compañía está desactivada; al
            //    reactivar la compañía vuelven a mostrarse automáticamente en todo el sistema.
            // Las publicaciones sin compañía (CompaniaId null, registros legados) siguen visibles.
            e.HasQueryFilter(FiltroSoftDelete, p => !p.Eliminada);
            e.HasQueryFilter(FiltroCompaniaActiva, p => p.Compania == null || p.Compania.Activa);
        });

        builder.Entity<Categoria>(e =>
        {
            e.Property(c => c.Nombre).IsRequired().HasMaxLength(80);
            e.Property(c => c.Icono).HasMaxLength(40);
            e.Property(c => c.Color).IsRequired().HasMaxLength(10);
            e.HasIndex(c => c.Nombre).IsUnique();
        });

        builder.Entity<GrupoAcademico>(e =>
        {
            e.Property(g => g.Nombre).IsRequired().HasMaxLength(60);
            e.HasIndex(g => g.Nombre).IsUnique();
        });

        builder.Entity<NivelAcademico>(e =>
        {
            e.Property(n => n.Nombre).IsRequired().HasMaxLength(80);
            e.HasIndex(n => new { n.GrupoAcademicoId, n.Nombre }).IsUnique();

            e.HasOne(n => n.Grupo)
                .WithMany(g => g.Niveles)
                .HasForeignKey(n => n.GrupoAcademicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Compania>(e =>
        {
            e.Property(c => c.Nombre).IsRequired().HasMaxLength(150);
            e.Property(c => c.Codigo).IsRequired().HasMaxLength(30);
            e.Property(c => c.Descripcion).HasMaxLength(500);
            e.HasIndex(c => c.Codigo).IsUnique();
        });

        builder.Entity<UsuarioCompania>(e =>
        {
            e.HasKey(uc => new { uc.UsuarioId, uc.CompaniaId });

            e.HasOne(uc => uc.Usuario)
                .WithMany()
                .HasForeignKey(uc => uc.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(uc => uc.Compania)
                .WithMany(c => c.Usuarios)
                .HasForeignKey(uc => uc.CompaniaId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(uc => uc.CompaniaId);
        });

        builder.Entity<RegistroAuditoria>(e =>
        {
            e.Property(r => r.Accion).IsRequired().HasMaxLength(80);
            e.Property(r => r.Entidad).IsRequired().HasMaxLength(80);
            e.Property(r => r.EntidadId).HasMaxLength(450);
            e.Property(r => r.UsuarioId).HasMaxLength(450);
            e.Property(r => r.UsuarioNombre).HasMaxLength(256);
            e.Property(r => r.DireccionIp).HasMaxLength(45);

            e.HasIndex(r => r.Fecha);
            e.HasIndex(r => new { r.Entidad, r.EntidadId });
            e.HasIndex(r => r.UsuarioId);
        });

        builder.Entity<Comentario>(e =>
        {
            e.Property(c => c.Contenido).IsRequired().HasMaxLength(1000);
            e.Property(c => c.UsuarioId).IsRequired().HasMaxLength(450);
            e.Property(c => c.ModeradoPorId).HasMaxLength(450);
            e.Property(c => c.Estado).HasConversion<int>();

            e.HasIndex(c => new { c.PublicacionId, c.FechaCreacion });
            e.HasIndex(c => c.Estado);

            e.HasOne(c => c.Publicacion).WithMany().HasForeignKey(c => c.PublicacionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Usuario).WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Recurso>(e =>
        {
            e.Property(r => r.Nombre).IsRequired().HasMaxLength(200);
            e.Property(r => r.NombreArchivo).IsRequired().HasMaxLength(260);
            e.Property(r => r.RutaArchivo).IsRequired().HasMaxLength(400);
            e.Property(r => r.TipoMime).IsRequired().HasMaxLength(100);
            e.Property(r => r.SubidoPorId).HasMaxLength(450);
            e.Property(r => r.EliminadoPorId).HasMaxLength(450);

            e.HasIndex(r => r.CompaniaId);
            e.HasIndex(r => r.Activo);

            e.HasOne(r => r.Categoria).WithMany().HasForeignKey(r => r.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Nivel).WithMany().HasForeignKey(r => r.NivelAcademicoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Compania).WithMany().HasForeignKey(r => r.CompaniaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Publicacion).WithMany().HasForeignKey(r => r.PublicacionId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(r => r.SubidoPor).WithMany().HasForeignKey(r => r.SubidoPorId).OnDelete(DeleteBehavior.SetNull);
            // NoAction (no SetNull) para no crear múltiples rutas de cascada a AspNetUsers
            // (ya existe SubidoPor SetNull). Los usuarios son baja lógica, no se borran físicamente.
            e.HasOne(r => r.EliminadoPor).WithMany().HasForeignKey(r => r.EliminadoPorId).OnDelete(DeleteBehavior.NoAction);

            // Filtro global de borrado lógico: oculta los recursos en la papelera en TODAS las
            // consultas. La papelera del Admin usa IgnoreQueryFilters().
            e.HasQueryFilter(r => r.Activo);
        });

        builder.Entity<Descarga>(e =>
        {
            e.Property(d => d.UsuarioId).HasMaxLength(450);
            e.Property(d => d.DireccionIp).HasMaxLength(45);
            e.HasIndex(d => d.RecursoId);
            e.HasIndex(d => new { d.UsuarioId, d.Fecha });

            e.HasOne(d => d.Recurso).WithMany().HasForeignKey(d => d.RecursoId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RevisionPublicacion>(e =>
        {
            e.Property(r => r.Motivo).HasMaxLength(500);
            e.Property(r => r.RevisorId).HasMaxLength(450);
            e.Property(r => r.Accion).HasConversion<int>();
            e.Property(r => r.EstadoAnterior).HasConversion<int>();
            e.Property(r => r.EstadoNuevo).HasConversion<int>();

            e.HasIndex(r => new { r.PublicacionId, r.Fecha });

            e.HasOne(r => r.Publicacion)
                .WithMany()
                .HasForeignKey(r => r.PublicacionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.Revisor)
                .WithMany()
                .HasForeignKey(r => r.RevisorId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InvitacionActivacion>(e =>
        {
            e.Property(i => i.TokenHash).IsRequired().HasMaxLength(64);
            e.Property(i => i.EmitidaPorId).HasMaxLength(450);
            e.Property(i => i.Estado).HasConversion<int>();

            e.HasIndex(i => i.TokenHash);
            e.HasIndex(i => i.UsuarioId);
            e.HasIndex(i => i.FechaExpiracion);

            e.HasOne(i => i.Usuario)
                .WithMany()
                .HasForeignKey(i => i.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HistorialContrasena>(e =>
        {
            e.Property(h => h.PasswordHash).IsRequired();
            e.HasIndex(h => new { h.UsuarioId, h.FechaCambio });

            e.HasOne(h => h.Usuario)
                .WithMany()
                .HasForeignKey(h => h.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConfiguracionInstitucional>(e =>
        {
            e.Property(c => c.Clave).IsRequired().HasMaxLength(100);
            e.Property(c => c.Grupo).IsRequired().HasMaxLength(60);
            e.Property(c => c.Etiqueta).IsRequired().HasMaxLength(150);
            e.Property(c => c.Descripcion).HasMaxLength(400);
            e.Property(c => c.Tipo).HasConversion<int>();
            e.Property(c => c.ActualizadoPorId).HasMaxLength(450);
            // Valor sin longitud máxima (nvarchar(max)): admite SVG/JSON largos.

            e.HasIndex(c => c.Clave).IsUnique();

            e.HasOne(c => c.ActualizadoPor)
                .WithMany()
                .HasForeignKey(c => c.ActualizadoPorId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
