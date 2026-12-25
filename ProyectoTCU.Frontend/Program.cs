using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Frontend.Middleware;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Identity;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Repositories;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Backend.Services.Correo;
using ProyectoTCU.Frontend.Authorization;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Servicios;
using ProyectoTCU.Frontend.Servicios.Api;
using ProyectoTCU.Contracts.Configuracion;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Carga EXPLÍCITA de User Secrets por Id (sección "Gmail", etc.).
// Normalmente basta el UserSecretsId del csproj, pero esta llamada garantiza
// que los secretos carguen aunque el IDE compile con un csproj desactualizado.
builder.Configuration.AddUserSecrets("1fa63cb1-ca3a-4efb-b055-376b87136c21");

// Diagnóstico de User Secrets (solo Development): muestra dónde se buscan los secretos, si el
// archivo existe y si las claves se cargaron. Útil porque Visual Studio a veces no los carga.
// No imprime ningún valor secreto. Si dice EXISTE=False → la ruta/perfil no es el esperado;
// si EXISTE=True pero FALTA → el archivo está pero no se leyó (revisar el UserSecretsId).
if (builder.Environment.IsDevelopment())
{
    var rutaSecretos = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Microsoft", "UserSecrets", "1fa63cb1-ca3a-4efb-b055-376b87136c21", "secrets.json");
    Console.WriteLine($"[DIAG User Secrets · MVC] archivo='{rutaSecretos}' EXISTE={File.Exists(rutaSecretos)} " +
        $"Jwt:Key={(string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]) ? "FALTA" : "OK")} " +
        $"Gmail:ClientId={(string.IsNullOrWhiteSpace(builder.Configuration["Gmail:ClientId"]) ? "FALTA" : "OK")}");
}

// --- Logging técnico (Serilog: consola + archivo rotativo, ver appsettings) ---
builder.Host.UseSerilog((contexto, configuracion) =>
    configuracion.ReadFrom.Configuration(contexto.Configuration));

// --- Cadena de conexión y EF Core (SQL Server) ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // EnableRetryOnFailure: resiliencia ante fallos transitorios de Azure SQL (reconexiones,
    // auto-pausa de tiers serverless). Seguro porque la app no usa transacciones explícitas.
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

// --- ASP.NET Identity (usuarios y roles) ---
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        // Política de contraseñas
        options.Password.RequiredLength = 8;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;

        // Bloqueo por intentos fallidos
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        // Usuarios
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<FabricaClaimsCompania>()
    .AddPasswordValidator<ValidadorHistorialContrasena>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Error/403";   // página amigable de acceso denegado
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    // Endurecimiento de la cookie de sesión (OWASP):
    //  • HttpOnly: no accesible por JavaScript (mitiga robo por XSS).
    //  • SameSite=Lax: no se envía en POST cross-site (defensa CSRF adicional).
    //  • Secure=Always en producción (solo por HTTPS); en Development se permite HTTP.
    options.Cookie.Name = "ProyectoTCU.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    // Login separado: si la ruta solicitada es del panel admin (/Admin/...), el usuario
    // no autenticado va al login ADMINISTRATIVO; el resto, al login de lectores. Se conserva
    // el ReturnUrl. (No cambia el esquema de cookie ni las sesiones existentes.)
    options.Events.OnRedirectToLogin = context =>
    {
        var esPanel = context.Request.Path.StartsWithSegments("/Admin");
        var loginPath = esPanel ? "/Account/LoginAdmin" : "/Account/Login";
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect($"{loginPath}?returnUrl={Uri.EscapeDataString(returnUrl)}");
        return Task.CompletedTask;
    };
});

// --- Sesión única ---
// El SecurityStampValidator (cableado por AddIdentity en la cookie) revalida el
// "sello de seguridad" de la cookie contra la BD. Con intervalo cero la validación
// ocurre en CADA petición, de modo que al rotar el sello en el login (ver
// AccountController) la sesión del dispositivo anterior se cierra de inmediato y
// solo sobrevive la más reciente.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// --- Policies de autorización ---
builder.Services.AddAuthorization(options =>
{
    // PLATAFORMA PRIVADA: por defecto, todo endpoint exige autenticación.
    // Las excepciones se marcan explícitamente con [AllowAnonymous]
    // (login, activación de cuenta, acceso denegado y página de error).
    // Esto también cubre el "authorization por defecto en todos los endpoints":
    // cualquier controlador nuevo nace protegido sin tener que recordar [Authorize].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(PoliticasAcceso.PanelGestion, policy =>
        policy.RequireRole("Administrador", "Coordinador", "Tutor"));

    options.AddPolicy(PoliticasAcceso.AccesoCompania, policy =>
        policy.Requirements.Add(new RequisitoAccesoCompania()));
});
builder.Services.AddSingleton<IAuthorizationHandler, ManejadorAccesoCompania>();

// --- Servicios transversales ---
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<IConfiguracionInstitucionalService, ConfiguracionInstitucionalService>();

// --- Módulo de Publicaciones ---
builder.Services.AddScoped<IPublicacionRepository, PublicacionRepository>();
builder.Services.AddScoped<IPublicacionService, PublicacionService>();
builder.Services.AddScoped<IFlujoEditorialService, FlujoEditorialService>();
builder.Services.AddScoped<IPortalPublicoService, PortalPublicoService>();

// --- Módulo de Recursos (archivos fuera del webroot) ---
builder.Services.Configure<OpcionesAlmacenamiento>(builder.Configuration.GetSection(OpcionesAlmacenamiento.Seccion));
builder.Services.PostConfigure<OpcionesAlmacenamiento>(o =>
{
    if (string.IsNullOrWhiteSpace(o.RutaBase))
    {
        o.RutaBase = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "recursos");
    }
});
builder.Services.AddScoped<IAlmacenArchivos, AlmacenArchivosLocal>();
builder.Services.AddScoped<IRecursoService, RecursoService>();

// --- Módulo de Comentarios ---
builder.Services.AddScoped<IComentarioService, ComentarioService>();
builder.Services.AddScoped<IMiCuentaService, MiCuentaService>();

// --- Módulo de Compañías ---
builder.Services.AddScoped<ICompaniaRepository, CompaniaRepository>();
builder.Services.AddScoped<ICompaniaService, CompaniaService>();

// --- Catálogos: Categorías y Niveles académicos ---
builder.Services.AddScoped<ICategoriaService, CategoriaService>();
builder.Services.AddScoped<INivelAcademicoService, NivelAcademicoService>();

// --- Módulo de Usuarios (invitaciones, correo, historial de contraseñas) ---
builder.Services.Configure<OpcionesGmail>(builder.Configuration.GetSection(OpcionesGmail.Seccion));
var opcionesGmail = builder.Configuration.GetSection(OpcionesGmail.Seccion).Get<OpcionesGmail>() ?? new OpcionesGmail();
if (opcionesGmail.EstaConfigurado)
{
    builder.Services.AddScoped<IServicioCorreo, CorreoGmailService>();
}
else
{
    // Sin credenciales de Gmail: el correo se escribe en el log (modo desarrollo).
    builder.Services.AddScoped<IServicioCorreo, CorreoDesarrolloService>();
}
builder.Services.AddScoped<IInvitacionService, InvitacionService>();
builder.Services.AddScoped<IHistorialContrasenaService, HistorialContrasenaService>();
builder.Services.AddScoped<IUsuarioAdminService, UsuarioAdminService>();

// --- Cliente de la API (BFF): el MVC emite un JWT del usuario actual y consume
//     ProyectoTCU.API. Módulos migrados: Categorías (1), Niveles (2), Usuarios (3),
//     Compañías (4), Recursos (5), Publicaciones (6), Comentarios (7), Aprobaciones (8)
//     y Auditoría (9) — panel admin 100% por API. ---
// La clave JWT vive en User Secrets (uso normal) o en variable de entorno / gestor de secretos
// (producción), nunca en appsettings versionado. Si falta:
//   • en Development se usa una clave de respaldo COMPARTIDA con la API (JwtOptions.DevFallbackKey),
//     para que el sistema arranque aunque el IDE no cargue User Secrets (gotcha conocido de VS);
//   • en producción se falla al arrancar (no firmar con una clave débil conocida).
if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
{
    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration["Jwt:Key"] = JwtOptions.DevFallbackKey;
        Console.WriteLine("[ADVERTENCIA] 'Jwt:Key' no está en la configuración (¿User Secrets sin cargar?); " +
            "usando la clave de respaldo de Development. Configúrala en User Secrets para envío/validación reales en producción.");
    }
    else
    {
        throw new InvalidOperationException(
            "Falta 'Jwt:Key'. Configúrala en User Secrets: " +
            "dotnet user-secrets set \"Jwt:Key\" \"<clave de 32+ caracteres>\" --project ProyectoTCU.Frontend " +
            "(o por variable de entorno en producción). Debe coincidir con la de la API.");
    }
}
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));
builder.Services.AddScoped<IEmisorJwt, EmisorJwt>();
builder.Services.AddTransient<JwtBearerDelegatingHandler>();
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5100";
builder.Services
    .AddHttpClient<ICategoriaApiService, CategoriaApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<INivelApiService, NivelApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IUsuarioApiService, UsuarioApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<ICompaniaApiService, CompaniaApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IRecursoApiService, RecursoApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IPublicacionApiService, PublicacionApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IComentarioApiService, ComentarioApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IAprobacionApiService, AprobacionApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();
builder.Services
    .AddHttpClient<IAuditoriaApiService, AuditoriaApiService>(c => c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<JwtBearerDelegatingHandler>();

builder.Services.AddControllersWithViews(options =>
{
    // Defensa en profundidad contra CSRF: TODO método mutante (POST/PUT/DELETE/PATCH)
    // exige token antiforgery automáticamente, aunque se olvide [ValidateAntiForgeryToken]
    // en una acción nueva. Los GET/HEAD/OPTIONS/TRACE quedan exentos.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Endurecimiento de la cookie antiforgery (espejo de la cookie de sesión).
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

// --- Rate limiting (OWASP: fuerza bruta / abuso) ---
// Política "auth" para los endpoints de autenticación (login/registro/recuperación):
// ventana fija por IP. Complementa el lockout de Identity (5 intentos/15 min) cubriendo
// también registro y recuperación, y limita ráfagas. El rechazo (429) lo muestra la página
// de error amigable (UseStatusCodePagesWithReExecute capta el 429).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// Diagnóstico: deja claro en el log qué canal de correo quedó activo.
app.Logger.LogInformation("Canal de correo activo: {Canal}",
    opcionesGmail.EstaConfigurado ? "Gmail API (envío real)" : "Desarrollo (solo log, Gmail sin configurar)");

// --- Pipeline HTTP ---
// Manejo de errores amigable en TODOS los entornos: cualquier excepción no controlada
// (API caída, BD caída, etc.) se enruta a /Home/Error, que clasifica el problema y muestra
// una página amigable SIN exponer detalles técnicos al usuario. El detalle completo queda en
// los logs (Serilog). Si necesitas la página de desarrollador para depurar, comenta esta línea
// temporalmente en Development.
app.UseExceptionHandler("/Home/Error");
// Páginas amigables para códigos HTTP de error (400/401/403/404/429…): re-ejecuta a
// /Error/{code} conservando el código de estado. Las excepciones (500) las maneja
// UseExceptionHandler de arriba.
app.UseStatusCodePagesWithReExecute("/Error/{0}");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Encabezados de seguridad HTTP en todas las respuestas (incluye estáticos).
app.UseEncabezadosSeguridad();

app.UseHttpsRedirection();
app.UseSerilogRequestLogging();
app.UseRouting();

// Rate limiting (después de routing para conocer el endpoint/política).
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Los archivos estáticos (site.css, jQuery, imágenes, fuentes locales) quedan
// accesibles sin sesión; de lo contrario la FallbackPolicy bloquearía el CSS/JS
// y la página de login se vería rota.
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// --- Migraciones + datos iniciales (roles, admin, compañía por defecto) ---
// La contraseña del Administrador inicial proviene de configuración ('Seed:AdminPassword',
// en User Secrets o variable de entorno). En Development se permite un respaldo conocido;
// en producción es obligatoria (fallamos al arrancar si falta, para no sembrar una clave débil).
var adminPassword = app.Configuration["Seed:AdminPassword"];
if (string.IsNullOrWhiteSpace(adminPassword))
{
    adminPassword = app.Environment.IsDevelopment()
        ? DbSeeder.DevDefaultAdminPassword
        : throw new InvalidOperationException(
            "Falta 'Seed:AdminPassword'. Configúrala en User Secrets o por variable de entorno " +
            "antes de arrancar en un entorno que no sea Development.");
}
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(
        scope.ServiceProvider,
        incluirDatosDePrueba: app.Environment.IsDevelopment(),
        adminPassword: adminPassword);
}

app.Run();
