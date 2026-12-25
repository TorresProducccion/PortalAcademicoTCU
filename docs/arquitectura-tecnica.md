# Arquitectura Técnica
## Portal Académico "El Niño y la Bola" — ASP.NET Core MVC .NET 10

> Diseño técnico de implementación. **No contiene código**; define estructura de solución, capas, carpetas, responsabilidades y contratos.
> Deriva de `docs/arquitectura-funcional.md` y `docs/diseno-base-datos.md`.
> **Estado actual:** proyecto único `ProyectoTCU` (.NET 10, MVC mínimo, sin Identity ni EF Core). La §15 describe la ruta de migración.

---

## 1. Estilo arquitectónico

**Arquitectura por capas tipo Clean / Onion** con **regla de dependencia hacia el dominio**:

```
        ┌──────────────────────────────────────────────┐
        │                    Web (MVC)                  │  ← UI, Controllers, Views, ViewModels
        └───────────────┬───────────────┬──────────────┘
                        │               │ (solo en composición de DI)
                        ▼               ▼
        ┌──────────────────────┐   ┌──────────────────────┐
        │     Application       │   │    Infrastructure    │
        │ (casos de uso, DTOs,  │◄──│ (EF Core, Identity,  │
        │  interfaces, reglas)  │   │  Gmail, archivos,    │
        └──────────┬───────────┘   │  logging, auditoría) │
                   │               └──────────┬───────────┘
                   ▼                          │
        ┌──────────────────────┐             │
        │       Domain          │◄────────────┘
        │ (entidades, enums,    │
        │  contratos núcleo)    │
        └──────────────────────┘
```

**Regla de oro:** las dependencias apuntan **hacia adentro**. `Domain` no depende de nadie; `Application` depende solo de `Domain`; `Infrastructure` implementa interfaces de `Application`; `Web` orquesta y solo conoce `Infrastructure` en el **punto de composición** (Program.cs). Así el núcleo de negocio es testeable y agnóstico de EF Core, Identity o el motor de correo.

---

## 2. Solución y proyectos

```
ProyectoTCU.sln
├── src/
│   ├── ProyectoTCU.Domain            (biblioteca de clases)
│   ├── ProyectoTCU.Application       (biblioteca de clases)
│   ├── ProyectoTCU.Infrastructure    (biblioteca de clases)
│   └── ProyectoTCU.Web               (ASP.NET Core MVC — host)
└── tests/
    ├── ProyectoTCU.UnitTests
    └── ProyectoTCU.IntegrationTests
```

| Proyecto | Tipo | Depende de | Responsabilidad |
|---|---|---|---|
| **Domain** | Class Library | — | Entidades, enums, contratos núcleo, excepciones de dominio |
| **Application** | Class Library | Domain | Casos de uso, servicios de aplicación, DTOs, interfaces, validación, mapeo |
| **Infrastructure** | Class Library | Application, Domain | EF Core, Identity, JWT, Gmail API, almacenamiento de archivos, logging, auditoría |
| **Web** | MVC Host | Application, Infrastructure (solo DI) | Controllers, Views, ViewModels, áreas, middleware, filtros, composición |
| **UnitTests / IntegrationTests** | Test | según corresponda | Pruebas de servicios, validadores, repositorios, endpoints |

> **Alternativa pragmática (proyecto único):** si por simplicidad del TCU se prefiere un solo proyecto, las "capas" se representan como **carpetas raíz** (`/Domain`, `/Application`, `/Infrastructure`, `/Web`) dentro de `ProyectoTCU`. La separación lógica se mantiene; se pierde el aislamiento físico de referencias. **Recomendado:** la solución multi-proyecto (demuestra mejor arquitectura y es más testeable).

---

## 3. Capas y responsabilidades

| Capa | Contiene | NO contiene |
|---|---|---|
| **Domain** | Entidades, `BaseEntity`, marcadores `IAuditable`/`ISoftDelete`, enums de estado, excepciones de dominio | EF Core, atributos de UI, lógica de infraestructura |
| **Application** | Interfaces (`IRepository`, `IEmailSender`, `IFileStorageService`, `IAuditService`, `ICurrentUserService`, `IJwtTokenService`), servicios de aplicación, DTOs, validadores, perfiles de mapeo, `Result<T>`/`PagedResult<T>` | Implementaciones concretas, `DbContext` |
| **Infrastructure** | `ApplicationDbContext`, configuraciones EF, migraciones, repositorios, UnitOfWork, interceptores de auditoría, stores de Identity, JWT, Gmail, almacenamiento, Serilog | Controllers, Views |
| **Web** | Controllers, Areas, Views, ViewModels, ViewComponents, TagHelpers, filtros, middleware, `Program.cs`, `appsettings` | Reglas de negocio, acceso directo a `DbContext` |

---

## 4. Estructura de carpetas por proyecto

### 4.1 `ProyectoTCU.Domain`
```
Domain/
├── Common/
│   ├── BaseEntity.cs                 (Id, campos comunes)
│   ├── IAuditableEntity.cs           (CreadoEl, CreadoPor, ModificadoEl, ModificadoPor)
│   └── ISoftDelete.cs                (Activo / Estado)
├── Entities/
│   ├── Identity/  (ApplicationUser, ApplicationRole)
│   ├── Compania.cs  UsuarioCompania.cs
│   ├── Publicacion.cs  RevisionPublicacion.cs
│   ├── Categoria.cs  NivelAcademico.cs  GrupoAcademico.cs  Etiqueta.cs
│   ├── Recurso.cs  Descarga.cs  Comentario.cs
│   ├── InvitacionActivacion.cs  HistorialContrasena.cs
│   ├── Auditoria.cs  CorreoEnviado.cs  Notificacion.cs
│   └── (puentes: PublicacionEtiqueta, PublicacionRecurso, Favorito)
├── Enums/
│   ├── EstadoPublicacion.cs  EstadoCuenta.cs  EstadoComentario.cs
│   ├── AccionRevision.cs  EstadoInvitacion.cs  RolSistema.cs
└── Exceptions/
    └── DomainException.cs
```
**Justificación:** el dominio es el corazón estable del sistema; aislarlo permite que reglas y entidades no cambien aunque cambie EF Core, el almacenamiento o la UI.

### 4.2 `ProyectoTCU.Application`
```
Application/
├── Common/
│   ├── Interfaces/
│   │   ├── IUnitOfWork.cs  IRepository.cs
│   │   ├── ICurrentUserService.cs  IDateTimeService.cs
│   │   ├── IEmailSender.cs  IFileStorageService.cs
│   │   ├── IAuditService.cs  IJwtTokenService.cs
│   │   ├── IPasswordHistoryService.cs  ICompanyContext.cs
│   ├── Models/  (Result.cs, PagedResult.cs, FileUploadResult.cs)
│   ├── Mappings/  (perfiles AutoMapper)
│   ├── Behaviors/ (validación / logging — opcional)
│   └── Exceptions/ (ValidationException, NotFoundException, ForbiddenException)
├── Seguridad/
│   ├── DTOs/  (LoginDto, ActivarCuentaDto, CrearUsuarioDto, CambiarContrasenaDto)
│   ├── Interfaces/ (ICuentaService, IUsuarioService)
│   └── Services/   (CuentaService, UsuarioService, ActivacionService)
├── Companias/      (DTOs · Interfaces · Services)
├── Publicaciones/  (DTOs · Interfaces · Services · FlujoEditorialService)
├── Recursos/       (DTOs · Interfaces · Services)
├── Comentarios/    (DTOs · Interfaces · Services)
├── Taxonomias/     (DTOs · Interfaces · Services)
├── Auditoria/      (DTOs · Interfaces · QueryService)
└── Validators/     (FluentValidation por DTO)
```
**Justificación:** organización **por módulo funcional (vertical slices)**, espejo de los módulos M01–M12 de la arquitectura funcional. Cada módulo expone interfaces y DTOs; la implementación concreta de persistencia/correo vive en Infrastructure.

### 4.3 `ProyectoTCU.Infrastructure`
```
Infrastructure/
├── Persistence/
│   ├── ApplicationDbContext.cs
│   ├── Configurations/   (IEntityTypeConfiguration por entidad → Fluent API)
│   ├── Migrations/
│   ├── Repositories/     (Repository<T>, repositorios específicos)
│   ├── UnitOfWork.cs
│   ├── Interceptors/      (AuditableEntityInterceptor, SoftDeleteInterceptor)
│   └── Seed/             (DbInitializer: roles, admin, taxonomías)
├── Identity/
│   ├── IdentityConfig.cs  (opciones de contraseña, lockout)
│   ├── PasswordHistoryValidator.cs   (regla "últimas 3")
│   ├── AppClaimsPrincipalFactory.cs  (claims de compañía)
│   ├── JwtTokenService.cs            (emisión/validación de tokens)
│   └── RoleSeeder.cs
├── Services/
│   ├── GmailEmailSender.cs           (IEmailSender vía Gmail API)
│   ├── FileStorageService.cs         (IFileStorageService)
│   ├── CurrentUserService.cs         (lee HttpContext)
│   ├── DateTimeService.cs
│   └── AuditService.cs               (IAuditService → tabla Auditoria)
├── Files/
│   └── (proveedores: LocalDiskStorage / BlobStorage)
├── Logging/
│   └── SerilogConfiguration.cs
└── DependencyInjection.cs            (AddInfrastructure)
```
**Justificación:** concentra todo lo que depende de tecnología externa (BD, Identity, Google, disco). Si mañana se cambia Gmail API por SMTP, o disco local por Azure Blob, solo cambia esta capa.

### 4.4 `ProyectoTCU.Web`
```
Web/
├── Areas/
│   ├── Admin/         (Controllers · Views · ViewModels)
│   ├── Coordinador/   (Controllers · Views · ViewModels)
│   ├── Tutor/         (Controllers · Views · ViewModels)
│   └── Lector/        (Controllers · Views · ViewModels)
├── Controllers/       (HomeController, PublicacionesController, RecursosController, CuentaController)
├── Views/
│   ├── Shared/
│   │   ├── _LayoutPublico.cshtml  _LayoutPanel.cshtml
│   │   ├── Components/  (ViewComponents: MenuNiveles, MenuPanel, Populares, Breadcrumb)
│   │   └── Partials/    (_PublicacionCard, _RecursoCard, _Metric, _EstadoBadge, _Avatar, _Comentario, _Paginacion)
│   ├── Home/  Publicaciones/  Recursos/  Cuenta/
│   ├── _ViewImports.cshtml  _ViewStart.cshtml
├── ViewModels/        (por feature: PublicacionListadoVm, CrearPublicacionVm, LoginVm, ActivarCuentaVm…)
├── ViewComponents/
├── TagHelpers/        (EstadoBadgeTagHelper, etc.)
├── Filters/           (AuditActionFilter, ExceptionFilter, CompanyScopeFilter)
├── Middleware/        (ExceptionHandlingMiddleware, RequestLoggingMiddleware)
├── Authorization/     (policies y handlers: CompanyAuthorizationHandler)
├── Extensions/        (ServiceCollectionExtensions → AddWebServices)
├── wwwroot/
│   ├── css/site.css   js/  lib/ (LibMan)  uploads/ (recursos)
├── Program.cs         (composición de DI, pipeline)
└── appsettings*.json
```
**Justificación:** el host MVC. Las **Áreas** materializan los paneles por rol (M11) con `[Authorize(Roles=…)]` a nivel de área; los Controllers públicos quedan fuera de áreas. ViewModels y ViewComponents reutilizan el diseño heredado del prototipo.

---

## 5. Repositorios y Unit of Work

| Pieza | Ubicación | Rol |
|---|---|---|
| `IRepository<T>` | Application/Common/Interfaces | Contrato genérico (Get, List, Add, Update, Remove, consultas con especificación/paginación) |
| `Repository<T>` | Infrastructure/Persistence/Repositories | Implementación sobre `DbSet<T>` |
| Repositorios específicos (`IPublicacionRepository`, `IRecursoRepository`, `IAuditoriaRepository`) | Application (interfaz) + Infrastructure (impl) | Consultas complejas (filtrado por compañía, índice filtrado de publicadas, paginación) |
| `IUnitOfWork` / `UnitOfWork` | Application (interfaz) + Infrastructure (impl) | Coordina transacciones y `SaveChangesAsync` |

**Patrón:** repositorio **genérico** para CRUD simple + **repositorios específicos** solo donde haya consultas no triviales. El `DbContext` ya es un Unit of Work, pero se envuelve en `IUnitOfWork` para **desacoplar la capa de aplicación de EF Core** y facilitar pruebas con dobles.

**Justificación de la regla multi-tenant:** los repositorios específicos aplican el filtro por `CompaniaId` (o un **Global Query Filter** de EF Core) para que Coordinador/Tutor nunca vean datos de otra compañía, reforzado por la política de autorización (§8).

---

## 6. Servicios

### 6.1 Servicios de aplicación (orquestan casos de uso) — `Application/*/Services`
| Servicio | Módulo | Responsabilidad |
|---|---|---|
| `CuentaService` | Seguridad | Login, activación, restablecer/cambiar contraseña |
| `UsuarioService` | Usuarios | Alta por admin, asignación de rol/compañía, estados |
| `ActivacionService` | Seguridad | Emitir/validar/reenviar invitación (token 15 días) |
| `CompaniaService` | Compañías | CRUD + asignación de coordinadores |
| `PublicacionService` | Publicaciones | CRUD de contenido del tutor |
| `FlujoEditorialService` | Publicaciones | Enviar/aprobar/rechazar/archivar + registrar revisión |
| `RecursoService` | Recursos | Subida, catálogo, control de acceso |
| `ComentarioService` | Comentarios | Comentar + moderar |
| `TaxonomiaService` | Taxonomías | CRUD categorías/niveles |
| `AuditoriaQueryService` | Auditoría | Consulta y filtrado de la bitácora |

### 6.2 Servicios de infraestructura (técnicos / cross-cutting) — `Infrastructure/Services`
| Servicio | Interfaz (Application) | Rol |
|---|---|---|
| `GmailEmailSender` | `IEmailSender` | Envío de correos vía Gmail API + registro en `CorreoEnviado` |
| `FileStorageService` | `IFileStorageService` | Guardar/leer/eliminar archivos con validación |
| `JwtTokenService` | `IJwtTokenService` | Emisión/validación de JWT (activación y/o API) |
| `AuditService` | `IAuditService` | Escribe acciones sensibles en `Auditoria` |
| `CurrentUserService` | `ICurrentUserService` | Usuario/rol/compañía actuales desde `HttpContext` |
| `DateTimeService` | `IDateTimeService` | Hora UTC testeable |
| `PasswordHistoryValidator` | `IPasswordValidator<ApplicationUser>` | Bloquea reuso de últimas 3 |

**Justificación:** separar **servicios de negocio** (qué hace el sistema) de **servicios técnicos** (cómo se conecta al mundo) mantiene el núcleo limpio y permite sustituir proveedores sin tocar la lógica.

---

## 7. DTOs vs ViewModels

| | **DTO** | **ViewModel** |
|---|---|---|
| Capa | Application | Web |
| Propósito | Contrato de entrada/salida de los **servicios de aplicación** (y de la API JWT) | Modelo específico de **una vista Razor** |
| Contiene | Datos planos de negocio | Datos + concerns de presentación (SelectList, paginación, atributos de validación de UI, flags de visibilidad) |
| Ejemplos | `CrearPublicacionDto`, `PublicacionDto`, `ActivarCuentaDto`, `UsuarioDto` | `CrearPublicacionVm` (con listas de categorías/niveles), `PublicacionListadoVm` (con filtros + `PagedResult`), `LoginVm` |

**Flujo de mapeo:**
```
Vista (Razor) ── ViewModel ──► Controller ── DTO ──► Servicio (Application) ── Entidad ──► Repositorio/EF
                                   ▲                                              │
                                   └────────── DTO ◄── Servicio ◄── Entidad ◄─────┘
```
Mapeos **Entidad↔DTO** y **DTO↔ViewModel** con **AutoMapper** (perfiles en Application para el primero; en Web para el segundo). **Justificación:** evita exponer entidades de EF a la vista (sobre-posteo, ciclos de serialización) y mantiene cada capa con su propio modelo.

---

## 8. Identity, JWT y autorización

| Aspecto | Ubicación | Detalle |
|---|---|---|
| **ApplicationUser / ApplicationRole** | Domain/Entities/Identity | Extienden `IdentityUser`/`IdentityRole` con campos de negocio |
| **Stores y `DbContext`** | Infrastructure/Persistence | `ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>` |
| **Configuración de Identity** | Infrastructure/Identity | Opciones de contraseña, lockout, `RequireConfirmedAccount` |
| **Validador de historial** | Infrastructure/Identity | `IPasswordValidator` que consulta `HistorialContrasena` (últimas 3) |
| **Claims de compañía** | Infrastructure/Identity | `AppClaimsPrincipalFactory` agrega claim(s) de compañías asignadas |
| **JWT** | Infrastructure/Identity | `JwtTokenService` firma tokens (link de activación y/o API); validación en pipeline |
| **Esquemas de auth** | Web/Program.cs | **Cookies** para la web MVC + **JWT Bearer** para endpoints de API |
| **UI de Identity** | Web/Areas/Identity | Scaffolding personalizado (Login, EstablecerContrasena, RestablecerContrasena) con el diseño del template |
| **Autorización por rol** | Web/Areas | `[Authorize(Roles="Administrador")]`, etc., a nivel de área |
| **Autorización por compañía** | Web/Authorization | `CompanyAuthorizationHandler` + policy `PerteneceACompania` (valida la compañía activa contra las asignadas) |

**Justificación:** Identity resuelve credenciales/roles/claims de forma probada; JWT cubre el token de activación seguro (de un solo uso, 15 días) y una eventual API; las **policies de compañía** son el cerrojo del multi-tenant.

---

## 9. Auditoría (doble mecanismo)

| Mecanismo | Implementación | Captura |
|---|---|---|
| **Auditoría de fila** | `AuditableEntityInterceptor` (EF Core `SaveChangesInterceptor`) | Rellena `CreadoEl/Por`, `ModificadoEl/Por` automáticamente en cada guardado, usando `ICurrentUserService` |
| **Bitácora de negocio** | `AuditService` invocado por los servicios de aplicación | Escribe en `Auditoria` las acciones sensibles (alta de usuario, aprobación/rechazo, moderación, activación) con detalle JSON antes/después |

**Justificación:** el interceptor garantiza trazabilidad **uniforme y sin olvidos** a nivel de fila; el `AuditService` documenta **eventos de negocio** legibles para el panel de Auditoría del Admin. Son complementarios y no se confunden con el logging técnico.

---

## 10. Logging

| Tema | Decisión |
|---|---|
| **Librería** | **Serilog** (structured logging) sobre `Microsoft.Extensions.Logging` |
| **Sinks** | Consola (dev), archivo rotativo (`/logs`), y opcional SQL/Seq |
| **Enriquecimiento** | `CorrelationId`, usuario, ruta, compañía activa |
| **Middleware** | `RequestLoggingMiddleware` (método, ruta, status, duración) |
| **Niveles** | `Information` en prod, `Debug` en dev; `Warning+` para terceros |
| **Manejo de errores** | `ExceptionHandlingMiddleware` central → log + página/JSON de error sin filtrar detalles |
| **Configuración** | Sección `Serilog` en `appsettings` por entorno |

**Distinción clave — Logging ≠ Auditoría:**
- **Logging** = diagnóstico técnico (excepciones, rendimiento, trazas). Va a archivo/consola.
- **Auditoría** = evidencia de negocio (quién hizo qué). Va a la tabla `Auditoria`, consultable por el Admin.

---

## 11. Manejo de archivos (recursos PDF)

| Aspecto | Decisión |
|---|---|
| **Abstracción** | `IFileStorageService` (Application) con impl `LocalDiskStorage`/`BlobStorage` (Infrastructure) |
| **Ubicación física** | Recursos **públicos** en `wwwroot/uploads`; recursos **"Acceso autorizado" fuera del webroot** (p. ej. `App_Data/protegidos`) para que no se sirvan por URL directa |
| **Validación** | Tipo MIME (`application/pdf`), extensión, **tamaño máximo** configurable, nombre saneado |
| **Nombrado** | Nombre físico = `GUID` + extensión; el nombre original se guarda en `Recurso.NombreArchivo` |
| **Descarga pública** | Enlace directo o `FileResult` |
| **Descarga protegida** | Acción de controller con `[Authorize]` que **transmite** el archivo (`FileStreamResult`) tras validar permiso y **registrar la descarga** (`Descarga`) |
| **Configuración** | `FileStorageOptions` (Options pattern): ruta base, tamaño máx., tipos permitidos |
| **Seguridad adicional (opcional)** | Escaneo antivirus y verificación de cabeceras del archivo |

**Justificación:** la abstracción permite cambiar de disco local a la nube sin tocar la lógica; separar públicos/protegidos hace cumplir la regla "Acceso autorizado" del diseño funcional con autorización real, no por ocultamiento de URL.

---

## 12. Cross-cutting (transversales)

| Preocupación | Solución | Ubicación |
|---|---|---|
| **Configuración** | **Options pattern** tipado (`GmailOptions`, `JwtOptions`, `FileStorageOptions`) + `appsettings.{Environment}.json` + **User Secrets** para credenciales | Web/Program.cs + Infrastructure |
| **Validación** | **FluentValidation** sobre DTOs/ViewModels + `ModelState` | Application/Validators · Web |
| **Mapeo** | **AutoMapper** (Entidad↔DTO↔ViewModel) | Application/Common/Mappings · Web |
| **Resultados** | Patrón `Result<T>` / `PagedResult<T>` para respuestas uniformes | Application/Common/Models |
| **Errores** | Middleware central + filtro de excepción; excepciones tipadas (`NotFound`, `Forbidden`, `Validation`) | Web/Middleware · Application/Common/Exceptions |
| **Inyección de dependencias** | Extensiones `AddApplication()`, `AddInfrastructure()`, `AddWebServices()` invocadas en `Program.cs` | cada capa |
| **Secretos** | Gmail API y claves JWT vía User Secrets (dev) / variables de entorno (prod) | — |

---

## 13. Mapa módulo funcional → ubicación en capas

| Módulo funcional | Domain | Application | Infrastructure | Web |
|---|---|---|---|---|
| M02 Seguridad | ApplicationUser, enums | CuentaService, ActivacionService, DTOs | Identity, JWT, PasswordHistory, Gmail | Areas/Identity, CuentaController |
| M03 Usuarios | — | UsuarioService | Repos, AuditService | Areas/Admin |
| M04 Compañías | Compania, UsuarioCompania | CompaniaService | Repos, query filter | Areas/Admin |
| M05 Publicaciones | Publicacion, Revision | Publicacion/FlujoEditorial | PublicacionRepository | Areas/Tutor, Coordinador + público |
| M06 Recursos | Recurso, Descarga | RecursoService | FileStorageService | Areas + RecursosController |
| M07 Taxonomías | Categoria, Nivel, Grupo | TaxonomiaService | Repos, Seed | Areas/Admin |
| M08 Comentarios | Comentario | ComentarioService | Repo | público + Areas |
| M09 Notificaciones | CorreoEnviado, Notificacion | (disparado por servicios) | GmailEmailSender | — |
| M10 Auditoría | Auditoria | AuditoriaQueryService | AuditService, Interceptor | Areas/Admin |
| M11 Dashboards | — | servicios de métricas | — | Areas (todas) |
| M12 Perfil | — | UsuarioService | — | Areas/Lector, Cuenta |

---

## 14. Ciclo de vida de una petición (pipeline)

```
Request
  → Middleware (HTTPS, RequestLogging, Exception, Authentication[Cookie/JWT], Authorization)
  → Routing (Area/Controller/Action)
  → Filtros (CompanyScopeFilter, AuditActionFilter, ValidateAntiForgery)
  → Controller (recibe ViewModel/DTO)
  → Servicio de Aplicación (regla de negocio, Result<T>)
  → Repositorio / UnitOfWork (EF Core, Global Query Filter por compañía)
  → SaveChanges → Interceptor de auditoría de fila
  ← DTO → ViewModel (AutoMapper)
  ← Vista Razor (_LayoutPublico / _LayoutPanel)
Response
```

---

## 15. Ruta de migración desde el proyecto actual

El estado actual es un MVC mínimo de proyecto único. Migración incremental sugerida (cuando se autorice a desarrollar):

1. Crear la solución y extraer **Domain** y **Application** (sin lógica aún, solo contratos).
2. Crear **Infrastructure**: `ApplicationDbContext` + Identity + primera migración (las 28 tablas del diseño de BD).
3. Mover `HomeController`/Views actuales al nuevo **Web** y montar `_LayoutPublico`/`_LayoutPanel` desde el prototipo.
4. Configurar DI (`AddApplication`/`AddInfrastructure`), Serilog, Options, autenticación dual.
5. Implementar por módulos, empezando por **Seguridad (M02)** y **Taxonomías/Seed (M07)**, luego **Publicaciones (M05)**.

> Alternativa mínima: mantener `ProyectoTCU` como proyecto único con carpetas `/Domain /Application /Infrastructure` y la app MVC en la raíz. Misma separación lógica, menor ceremonia.

---

## 16. Paquetes previstos (referencia, no instalación aún)

| Área | Paquete |
|---|---|
| ORM | `Microsoft.EntityFrameworkCore.SqlServer`, `...Tools` |
| Identity | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` |
| JWT | `Microsoft.AspNetCore.Authentication.JwtBearer` |
| Validación | `FluentValidation.AspNetCore` |
| Mapeo | `AutoMapper.Extensions.Microsoft.DependencyInjection` |
| Logging | `Serilog.AspNetCore`, sinks (Console/File) |
| Correo | `Google.Apis.Gmail.v1` |
| Front local | LibMan (Bootstrap, Bootstrap Icons, fuentes) |

---

*Fin de la arquitectura técnica. Próximo entregable sugerido (sin código): plan de implementación por iteraciones (sprints) priorizando el módulo de Seguridad, o el diseño detallado de DI y configuración (Program.cs conceptual + secciones de appsettings).*
