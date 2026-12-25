using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProyectoTCU.API.Servicios;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Repositories;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Backend.Services.Correo;
using ProyectoTCU.Contracts.Configuracion;

var builder = WebApplication.CreateBuilder(args);

// User Secrets compartidos con el MVC (mismo Id): sección "Gmail" para el correo de
// aprobación de registros (Fase 3). Sin secretos, el canal de correo cae a modo
// desarrollo (solo log), igual que en el MVC.
builder.Configuration.AddUserSecrets("1fa63cb1-ca3a-4efb-b055-376b87136c21");

// Diagnóstico de User Secrets (solo Development): ruta del archivo, si existe y si las claves
// se cargaron. No imprime valores secretos. Ayuda a detectar si VS no carga los secretos.
if (builder.Environment.IsDevelopment())
{
    var rutaSecretos = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Microsoft", "UserSecrets", "1fa63cb1-ca3a-4efb-b055-376b87136c21", "secrets.json");
    Console.WriteLine($"[DIAG User Secrets · API] archivo='{rutaSecretos}' EXISTE={File.Exists(rutaSecretos)} " +
        $"Jwt:Key={(string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]) ? "FALTA" : "OK")} " +
        $"Gmail:ClientId={(string.IsNullOrWhiteSpace(builder.Configuration["Gmail:ClientId"]) ? "FALTA" : "OK")}");
}

// =====================================================================================
// ProyectoTCU.API — Fase 1 (primer módulo: Categorías).
// Host de la API: controllers, OpenAPI, autenticación JWT y autorización + acceso a
// datos (DbContext) y los servicios de dominio necesarios para el módulo migrado.
// La API NO emite tokens (los emite el MVC, D3); solo los valida.
// =====================================================================================

// --- Configuración JWT (clave/Issuer/Audience compartidos con el MVC) ---
// La clave vive en User Secrets (uso normal) o en variable de entorno (producción). Si falta:
//   • en Development se usa la clave de respaldo COMPARTIDA con el MVC (JwtOptions.DevFallbackKey),
//     para que arranque aunque el IDE no cargue User Secrets;
//   • en producción se falla al arrancar. Debe ser la MISMA clave que el MVC (MVC firma, API valida).
if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
{
    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration["Jwt:Key"] = JwtOptions.DevFallbackKey;
        Console.WriteLine("[ADVERTENCIA] 'Jwt:Key' no está en la configuración (¿User Secrets sin cargar?); " +
            "usando la clave de respaldo de Development (debe coincidir con la del MVC).");
    }
    else
    {
        throw new InvalidOperationException(
            "Falta 'Jwt:Key'. Configúrala en User Secrets: " +
            "dotnet user-secrets set \"Jwt:Key\" \"<clave de 32+ caracteres>\" --project ProyectoTCU.API " +
            "(o por variable de entorno en producción). Debe coincidir con la del MVC.");
    }
}

var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));

// --- Acceso a datos (mismo DbContext/SQL Server que el MVC, de forma transitoria) ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // EnableRetryOnFailure: resiliencia ante fallos transitorios de Azure SQL (reconexiones,
    // auto-pausa de tiers serverless). Seguro porque la app no usa transacciones explícitas.
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

builder.Services.AddControllers();

// OpenAPI nativo de .NET 10 (D4): expone el documento en /openapi/v1.json.
builder.Services.AddOpenApi();

// --- DI de dominio necesaria para los módulos migrados (Categorías Fase 1, Niveles Fase 2) ---
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualApi>();   // lee la identidad del JWT
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<ICategoriaService, CategoriaService>();
builder.Services.AddScoped<INivelAcademicoService, NivelAcademicoService>();

// --- Módulo de Usuarios (Fase 3): Identity + correo + invitaciones ---
// AddIdentityCore (NO AddIdentity): registra UserManager/RoleManager SIN el esquema de
// cookie, porque la API autentica por JWT. Reutiliza el mismo DbContext/SQL que el MVC.
// No se agregan token providers de Identity: las invitaciones usan un token SHA-256
// propio (InvitacionService) y las operaciones admin no requieren providers.
builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Canal de correo: Gmail si hay credenciales (User Secrets), si no, modo desarrollo (log).
// Lo necesita IInvitacionService (dependencia del ctor) y el correo de aprobación.
builder.Services.Configure<OpcionesGmail>(builder.Configuration.GetSection(OpcionesGmail.Seccion));
var opcionesGmail = builder.Configuration.GetSection(OpcionesGmail.Seccion).Get<OpcionesGmail>() ?? new OpcionesGmail();
if (opcionesGmail.EstaConfigurado)
{
    builder.Services.AddScoped<IServicioCorreo, CorreoGmailService>();
}
else
{
    builder.Services.AddScoped<IServicioCorreo, CorreoDesarrolloService>();
}

builder.Services.AddScoped<IInvitacionService, InvitacionService>();
builder.Services.AddScoped<IUsuarioAdminService, UsuarioAdminService>();

// --- Módulo de Compañías (Fase 4): CRUD + borrado lógico + miembros N:N ---
builder.Services.AddScoped<ICompaniaRepository, CompaniaRepository>();
builder.Services.AddScoped<ICompaniaService, CompaniaService>();

// --- Módulo de Recursos (Fase 5): metadatos + archivo PDF ---
// La ruta del almacén se lee de la sección "Almacenamiento" (igual que en el MVC). Si NO
// se configura, cae a la MISMA carpeta App_Data/recursos del MVC por ruta relativa (disco
// compartido en local, para no perder archivos ni duplicar storage).
// ⚠️ En producción son DOS App Services con discos separados: montar un Azure File Share
// en AMBAS apps en la misma carpeta y setear el App Setting `Almacenamiento__RutaBase` a ese
// punto de montaje (la API escribe; el MVC sirve la descarga leyendo el mismo share).
builder.Services.Configure<OpcionesAlmacenamiento>(builder.Configuration.GetSection(OpcionesAlmacenamiento.Seccion));
builder.Services.PostConfigure<OpcionesAlmacenamiento>(o =>
{
    if (string.IsNullOrWhiteSpace(o.RutaBase))
    {
        o.RutaBase = Path.GetFullPath(Path.Combine(
            builder.Environment.ContentRootPath, "..", "ProyectoTCU.Frontend", "App_Data", "recursos"));
    }
});
builder.Services.AddScoped<IAlmacenArchivos, AlmacenArchivosLocal>();
builder.Services.AddScoped<IRecursoService, RecursoService>();

// --- Módulo de Publicaciones (Fase 6): metadatos + portada/PDF (mismo almacén compartido) + slug ---
builder.Services.AddScoped<IPublicacionRepository, PublicacionRepository>();
builder.Services.AddScoped<IPublicacionService, PublicacionService>();

// --- Módulo de Comentarios (Fase 7): moderación (listar + ocultar/mostrar) ---
builder.Services.AddScoped<IComentarioService, ComentarioService>();

// --- Flujo editorial / Aprobaciones (Fase 8): bandeja + aprobar/rechazar (correo) + historial + enviar ---
builder.Services.AddScoped<IFlujoEditorialService, FlujoEditorialService>();

// --- Autenticación: solo validación de JWT Bearer (la API no hace sign-in) ---
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // No remapear los tipos de claim: el MVC emite NameIdentifier/Role tal cual.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Defensa en profundidad: todo endpoint exige autenticación salvo los marcados
    // explícitamente [AllowAnonymous] (/health, /openapi). Un controlador nuevo nace protegido.
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Diagnóstico: deja claro en el log qué canal de correo quedó activo (módulo Usuarios).
app.Logger.LogInformation("Canal de correo activo (API): {Canal}",
    opcionesGmail.EstaConfigurado ? "Gmail API (envío real)" : "Desarrollo (solo log, Gmail sin configurar)");

if (app.Environment.IsDevelopment())
{
    // Documento OpenAPI en /openapi/v1.json (solo en desarrollo). Anónimo (la FallbackPolicy
    // exigiría auth si no se marca).
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Endpoint mínimo de salud (anónimo) para verificar que la API arranca en la Fase 0.
// No es un módulo de negocio; se reemplazará/eliminará al migrar los controladores reales.
app.MapGet("/health", () => Results.Ok(new { status = "ok", phase = "Fase 0" }))
   .AllowAnonymous();

app.MapControllers();

app.Run();
