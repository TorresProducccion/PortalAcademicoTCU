using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Data;

/// <summary>
/// Aplica migraciones pendientes y siembra los datos mínimos para operar:
/// los 4 roles del sistema y una cuenta de Administrador inicial.
/// </summary>
public static class DbSeeder
{
    public static readonly (string Nombre, string Descripcion)[] Roles =
    {
        ("Administrador", "Acceso global al sistema."),
        ("Coordinador",   "Gestiona el contenido de sus compañías asignadas."),
        ("Tutor",         "Crea y edita contenido académico."),
        ("Lector",        "Consulta contenido, comenta y descarga recursos.")
    };

    public const string AdminEmail = "admin@elninoylabola.cr";

    /// <summary>
    /// Contraseña por defecto del Administrador SOLO para Development cuando no se
    /// configuró 'Seed:AdminPassword'. En producción la contraseña es obligatoria por
    /// configuración (User Secrets / variable de entorno); el llamador (Program.cs) lo exige.
    /// </summary>
    public const string DevDefaultAdminPassword = "Admin123$";

    /// <param name="incluirDatosDePrueba">
    /// Si es true (solo en Development), crea un usuario Coordinador de prueba
    /// asignado a la compañía por defecto, para verificar el acceso por compañía.
    /// </param>
    /// <param name="adminPassword">
    /// Contraseña con la que se crea el Administrador inicial. Si viene vacía se usa
    /// <see cref="DevDefaultAdminPassword"/> (respaldo de desarrollo). Solo se aplica al
    /// CREAR la cuenta por primera vez; nunca reescribe una cuenta existente.
    /// </param>
    public static async Task SeedAsync(IServiceProvider services, bool incluirDatosDePrueba = false, string? adminPassword = null)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var (nombre, descripcion) in Roles)
        {
            if (!await roleManager.RoleExistsAsync(nombre))
            {
                await roleManager.CreateAsync(new ApplicationRole(nombre) { Descripcion = descripcion });
            }
        }

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                NombreCompleto = "Administrador General",
                Estado = EstadoCuenta.Activo,
                FechaActivacion = DateTime.UtcNow
            };

            var clave = string.IsNullOrWhiteSpace(adminPassword) ? DevDefaultAdminPassword : adminPassword;
            var result = await userManager.CreateAsync(admin, clave);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Administrador");
            }
        }

        // Compañía por defecto del proyecto.
        var companiaPorDefecto = await db.Companias.FirstOrDefaultAsync(c => c.Codigo == "ENB");
        if (companiaPorDefecto is null)
        {
            companiaPorDefecto = new Compania
            {
                Nombre = "El Niño y la Bola",
                Codigo = "ENB",
                Descripcion = "Organización académica de Calle Blancos, Guadalupe.",
                Activa = true
            };
            db.Companias.Add(companiaPorDefecto);
            await db.SaveChangesAsync();
        }

        await SeedConfiguracionInstitucionalAsync(db);

        if (incluirDatosDePrueba)
        {
            await SeedCoordinadorDePruebaAsync(db, userManager, companiaPorDefecto);
        }
    }

    /// <summary>
    /// Siembra las claves de configuración institucional que aún no existan.
    /// Es idempotente: solo agrega las claves faltantes, sin tocar las ya editadas.
    /// </summary>
    private static async Task SeedConfiguracionInstitucionalAsync(ApplicationDbContext db)
    {
        var clavesValidas = Services.ConfiguracionInstitucionalService.Predeterminados
            .Select(p => p.Clave)
            .ToHashSet();

        var existentes = await db.ConfiguracionesInstitucionales.ToListAsync();

        // Agrega las claves válidas que falten.
        var faltantes = Services.ConfiguracionInstitucionalService.Predeterminados
            .Where(p => existentes.All(e => e.Clave != p.Clave))
            .ToList();
        if (faltantes.Count > 0) db.ConfiguracionesInstitucionales.AddRange(faltantes);

        // Elimina claves obsoletas/sin uso (nombre, correo, teléfono, dirección, redes, mensaje…).
        var obsoletas = existentes.Where(e => !clavesValidas.Contains(e.Clave)).ToList();
        if (obsoletas.Count > 0) db.ConfiguracionesInstitucionales.RemoveRange(obsoletas);

        if (faltantes.Count > 0 || obsoletas.Count > 0) await db.SaveChangesAsync();
    }

    /// <summary>
    /// Usuario de prueba (solo Development): coordinador@elninoylabola.cr / Coordinador123$,
    /// rol Coordinador, asignado a la compañía ENB.
    /// </summary>
    private static async Task SeedCoordinadorDePruebaAsync(
        ApplicationDbContext db, UserManager<ApplicationUser> userManager, Compania compania)
    {
        const string email = "coordinador@elninoylabola.cr";

        var coordinador = await userManager.FindByEmailAsync(email);
        if (coordinador is null)
        {
            coordinador = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NombreCompleto = "Coordinador de Prueba",
                Estado = EstadoCuenta.Activo,
                FechaActivacion = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(coordinador, "Coordinador123$");
            if (!result.Succeeded) return;

            await userManager.AddToRoleAsync(coordinador, "Coordinador");
        }

        var asignado = await db.UsuarioCompanias.AnyAsync(
            uc => uc.UsuarioId == coordinador.Id && uc.CompaniaId == compania.Id);
        if (!asignado)
        {
            db.UsuarioCompanias.Add(new UsuarioCompania
            {
                UsuarioId = coordinador.Id,
                CompaniaId = compania.Id
            });
            await db.SaveChangesAsync();
        }
    }
}
