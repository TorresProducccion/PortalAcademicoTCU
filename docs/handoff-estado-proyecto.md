# 📦 Documento de transferencia de contexto
# Portal Académico "El Niño y la Bola"

> **Propósito:** este documento permite continuar el desarrollo en una nueva sesión (incluida una nueva sesión de Claude Code) **sin reanalizar el proyecto completo**. Estado actual: permisos del Tutor por propietario, borrado lógico, Dashboard real, DataTables, loaders, sesión única, antiforgery global, Configuración Institucional (logo+colores), Recursos privados, modo oscuro, correcciones de integridad histórica + búsqueda en vivo, **separación MVC + API (Cambio 16) COMPLETA — Fases 0–9 migradas al patrón BFF (panel admin 100% por API, incluida Auditoría)**, y el **lote de correcciones del 20 jun** (ver "Cambios de la sesión 20 jun" abajo): papeleras de publicaciones y recursos, visibilidad por nivel/compañía inactivos, acceso por compañía actual, correos de registro/aprobación/rechazo verificados, y fix del canal Gmail en la API. **Además, sesión del 22 jun (ver «Cambios de la sesión 22 jun (1)/(2)/(3)»):** higiene de secretos + admin/JWT configurables, regla del Tutor (Opción A) verificada, fix de correos caídos, login admin completamente separado, **auditoría de seguridad + hardening** (rate limiting, encabezados HTTP, cookies, anti-enumeración, validación de archivos), **manejo global de errores con páginas amigables** y **SweetAlert2** en todo el sistema.
>
> **Última actualización:** 23 jun 2026 (migración a **Azure SQL** verificada + **consolidación de config en `appsettings.json`** — ver «Cambios de la sesión 23 jun» (1) y (2)) · **Estado de build:** Compilación correcta, 0 advertencias, 0 errores (**4 proyectos**) · **2 migraciones nuevas tras `AddConfiguracionInstitucional`**: `AddBorradoLogicoPublicaciones`, `AddBorradoLogicoRecursos` (Auditoría, login admin y recuperación de contraseña NO requirieron migración). · **Sesión 21 jun:** login administrativo separado + recuperación de contraseña iniciada por el Admin (ver "Cambios de la sesión 21 jun"). · **✅ Correos validados end-to-end desde el Frontend** (registro, aprobación, rechazo de usuarios; aprobación/rechazo de publicaciones) por **Gmail API real** (HTTP 200 + message Id + auditoría). · Fases 1–8 por API/BFF ya estaban validadas e2e; **Fase 9 (Auditoría) también validada e2e el 20 jun** (login admin → `GET /Admin/Auditoria` 200, consumiendo `api/auditoria`, con datos reales) → **Cambio 16 100% completo y validado**.
>
> **🗓️ Sesión 22 jun 2026 (3 bloques; build 0/0; QA en vivo por curl/sqlcmd) — detalle en «Cambios de la sesión 22 jun (1)/(2)/(3)»:**
> 1. **Higiene de secretos + regla del Tutor:** `Jwt:Key` y contraseña admin **configurables** (User Secrets / variable de entorno, con respaldo dev); `borrar-usuario.cmd` **FK-safe** (limpia las FK `NoAction`); **regla del Tutor (Opción A = propiedad + compañía actual)** confirmada como única vigente y **verificada en vivo** (no se tocó lógica, solo se alineó documentación).
> 2. **Correos + login:** los correos estaban caídos porque al sacar Gmail de `appsettings*.json` (VS no carga User Secrets) el canal caía a "Desarrollo" → **restaurados en `appsettings*.json`**; **7 tipos de correo validados** por Gmail real (Message Id + auditoría). **Login administrativo completamente separado del público** (se quitaron los enlaces cruzados; admin solo por su URL).
> 3. **Seguridad + errores + UI:** **hardening** (rate limiting, encabezados de seguridad, cookies endurecidas, anti-enumeración de login, validación de firma de imagen, API con FallbackPolicy); **manejo global de errores** con páginas amigables para 400/401/403/404/429/500 (sin stack traces); **SweetAlert2** en todo el proyecto (toasts de TempData + confirmaciones).
>
> **Archivos/middleware nuevos (22 jun):** `Middleware/EncabezadosSeguridadMiddleware.cs`, `Helpers/ErroresHelper.cs`, `Controllers/ErrorController.cs`, `Views/Shared/{_LayoutError,_SweetAlert}.cshtml`, `wwwroot/js/notificaciones.js`. **Sin migraciones nuevas.** ⚠️ **Acción pendiente del usuario:** regenerar el ClientSecret de Gmail (expuesto) y no versionar `appsettings*.json` con secretos.

---

## 🗓️ Cambios de la sesión 20 jun 2026 (leer primero)

Lote grande de correcciones + cierre del Cambio 16. Resumen para una nueva sesión:

1. **Fase 9 — Auditoría migrada a la API (cierra Cambio 16).** `AuditoriaDto` (Contracts) → `AuditoriaController` (`GET api/auditoria`, solo Admin) que reusa `IAuditoriaService.ListarAsync` → `IAuditoriaApiService` (HttpClient) → flip del `AuditoriaController` del MVC (reconstruye `PagedResult`). **Sin migración.** El **panel admin queda 100% por API**. `IAuditoriaService` sigue registrado en el MVC porque los servicios de dominio lo usan para *escribir* la bitácora. **Validada e2e el 20 jun** (`GET /Admin/Auditoria` 200 + consumo de `api/auditoria` confirmado en el log + datos reales).

2. **Req 1 — Correos de registro de usuario.** Se agregó **correo de confirmación de solicitud** (`EnviarCorreoRegistroRecibidoAsync` en `RegistrarLectorAsync`) y **correo de rechazo** (`EnviarCorreoRechazoAsync` en `RechazarRegistroAsync`), ambos best-effort (try/catch + log `Error` + auditoría del resultado "enviado/no enviado"). Además el Admin puede **re-aprobar un registro Rechazado** (`AprobarRegistroAsync` acepta `PendienteAprobacion` o `Rechazado`; botón "Aprobar" en la vista para rechazados).

3. **Req 2 — Endurecimiento de activación.** `Activar` (GET/POST) exige `Estado == PendienteActivacion` (responde genérico si no, sin enumeración) y audita intentos inválidos. `InvitacionService.MarcarUsadaAsync` ahora **revoca las demás invitaciones pendientes** del usuario en la misma transacción.

4. **Req 3 — Correos de publicaciones.** El envío ya existía; se mejoró la **observabilidad**: fallo a log `Error` + auditoría (`NotificarAutor` / `NotificarAutorFallido` / `NotificarAutorOmitido`), y mensajes de UI honestos (no afirman "se notificó" si pudo fallar).

5. **Req 4 — Papelera de PUBLICACIONES (borrado lógico).** `Publicacion` += `Eliminada`/`FechaEliminacion`/`EliminadaPorId` (FK `NoAction`). Tutor/Coordinador "Eliminar" = lógico (desaparece de su panel y del muro); el **Admin la ve inline con badge "En papelera"** y puede **Restaurar** / **Eliminar definitivamente** (físico + archivos). Endpoints API `POST {id}/restaurar` y `DELETE {id}/definitivo` (solo Admin). Migración **`AddBorradoLogicoPublicaciones`**.

6. **Req 5 — Niveles inactivos.** `PortalPublicoService.Publicadas()` y `ObtenerPorSlugAsync` ahora filtran `(p.Nivel == null || p.Nivel.Activo)` (espejo de la regla de categoría). Solo afecta el **portal**; el panel admin sigue viéndolas. Sin migración.

7. **Req 6a — Acceso por COMPAÑÍA ACTUAL (revierte la decisión #14).** Modificar/ver publicaciones y recursos exige ahora que el usuario tenga la **compañía actual** del contenido (Coordinador por compañía; Tutor por compañía actual **Y** propiedad). Si pierde la compañía, deja de acceder. Aplicado a **AMBOS módulos** (`ManejadorAccesoCompania` + réplicas en `API/PublicacionesController` y `API/RecursosController`; el alcance del Tutor pasó a `(CompaniaIds, UsuarioId)`). El `CompaniaId` se sigue almacenando inmutable (integridad histórica de datos intacta). **⚠️ Esto contradice lo que dice §8 #14 más abajo.**

8. **Req 6b — Papelera de RECURSOS (borrado lógico).** Reusa `Recurso.Activo` + nuevos `FechaEliminacion`/`EliminadoPorId` (FK `NoAction`). Misma mecánica que publicaciones (Tutor/Coord lógico; Admin restaura/elimina definitivo). Migración **`AddBorradoLogicoRecursos`**.

9. **Compañía desactivada oculta sus publicaciones (en todo el sistema).** Filtros globales **con nombre (EF Core 10)** en `Publicacion`: `Publicacion_SoftDelete` (`!Eliminada`) y `Publicacion_CompaniaActiva` (`Compania == null || Compania.Activa`). La papelera del Admin ignora **solo** el de soft-delete (`IgnoreQueryFilters(["Publicacion_SoftDelete"])`), así ni el Admin ve publicaciones de compañías inactivas; al reactivar la compañía reaparecen. `Recurso` usa un filtro global simple `r.Activo`. `OnConfiguring` suprime `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`.

10. **Fix del canal de correo en la API (¡clave!).** La API caía a **canal "Desarrollo" (solo log, no envía)** cuando se lanzaba desde **Visual Studio**, porque solo tenía las credenciales Gmail en User Secrets y su csproj **no tenía `UserSecretsId`**. Por eso llegaban los correos del Frontend (confirmación) pero **no** los de la API (aprobación/rechazo de usuarios y publicaciones). **Fix:** se agregó la sección `Gmail` a `ProyectoTCU.API/appsettings.Development.json` (espejo del Frontend) y `<UserSecretsId>` al `ProyectoTCU.API.csproj`. Ahora la config de correo es **simétrica** Frontend↔API y la API queda en Gmail real sin importar cómo se lance.

> **Pendiente tras el lote del 20 jun:** higiene de secretos (Gmail ahora en **dos** `appsettings.Development.json`, `Jwt:Key`, admin sembrado); `borrar-usuario.cmd` quedó desactualizado (no limpia `Publicaciones.EliminadaPorId`); UX pendientes (#2 navbar, #7 footer). (Fase 9 Auditoría ya validada e2e.)

### 🗓️ Cambios de la sesión 21 jun 2026 (login admin + recuperación de contraseña)

> **Restricción respetada:** NO se tocó ninguna credencial de Gmail. Las dos features reúsan `IServicioCorreo`. **Sin migraciones.** Validado e2e por HTTP; correos reales por Gmail; build 0/0.

11. **Login separado para administración.** Nuevo **`Account/LoginAdmin` (GET/POST)** exclusivo para Administrador/Coordinador/Tutor: tras validar credenciales, **exige rol de gestión** y rechaza Lectores (mensaje + auditoría `InicioSesionDenegado`), sin emitir cookie. El `Account/Login` existente queda como **acceso de lectores** (sigue funcionando para todos; enlaces cruzados entre ambos). La lógica común se extrajo a `AccountController.ProcesarLoginAsync(model, returnUrl, soloStaff, vista)`. En `Program.cs`, `ConfigureApplicationCookie` → `OnRedirectToLogin`: las rutas `/Admin/*` redirigen al login administrativo y el resto al de lectores (conserva `returnUrl`). **No cambia el esquema de cookie → no rompe sesiones.** El panel `Areas/Admin` ya bloqueaba Lectores por autorización; esto separa además el punto de entrada. Vistas: `LoginAdmin.cshtml` (nueva) + enlace en `Login.cshtml`.

12. **Recuperación de contraseña iniciada por el Admin.** Botón 🔑 en `Usuarios/Index` (cuentas Activo/Inactivo). Flujo: `UsuarioAdminService.EnviarRecuperacionAsync(id)` (valida correo + estado; **reusa `InvitacionService.EmitirAsync`** → token SHA-256, 15 días, un solo uso; **audita `EnviarRecuperacion`** con quién [admin del JWT] y cuándo) → API `POST api/usuarios/{id}/enviar-recuperacion` → `UsuarioApiService.EnviarRecuperacionAsync` → acción MVC `Usuarios/EnviarRecuperacion` arma la URL y envía con **`InvitacionService.EnviarCorreoRecuperacionAsync`** (mismo canal Gmail, plantilla nueva, best-effort). La nueva página **`Account/Restablecer` (GET/POST)** valida el token y fija la contraseña con **`ResetPasswordAsync`** (atómico + corre el validador de historial de últimas 3), **marca el token usado** (`MarcarUsadaAsync`), rota el SecurityStamp (mata sesiones previas) y audita `RestablecerContrasena`. Vista `Restablecer.cshtml` (nueva). **Sin migración** (reusa `InvitacionActivacion`). No existe recuperación pública (solo desde administración), por diseño.

---

### 🗓️ Cambios de la sesión 22 jun 2026 (pendientes técnicos; build 0/0; verificado en vivo)

> Lote de pendientes técnicos. **No se tocó lógica funcional que ya operaba.** Verificación en vivo por **curl/sqlcmd** (JWT, regla del Tutor, script) + arranque real del MVC/API (Gmail, errores). Build 0/0 en cada fase.

13. **Higiene de secretos.** `Jwt:Key` movida a **User Secrets** (id compartido `1fa63cb1…`; un `dotnet user-secrets set --project ProyectoTCU.Frontend` cubre la API por el mismo `UserSecretsId`). Se **eliminó** el bloque `Gmail` de **ambos** `appsettings.Development.json` (ya vivía en User Secrets, que gana por precedencia) y la `Key` placeholder de **ambos** `appsettings.json` (quedan `Issuer`/`Audience`). **Guard de arranque** en ambos `Program.cs`: si falta `Jwt:Key`, en **Development** usa una **clave de respaldo compartida** (`JwtOptions.DevFallbackKey`, igual en MVC y API → las firmas coinciden) y avisa por consola; en **producción** falla con mensaje claro. Esto evita el crash si el IDE (Visual Studio) no carga User Secrets o en una máquina recién clonada; la clave real de User Secrets sigue teniendo prioridad cuando está presente. **Nota:** si User Secrets no carga, el **correo Gmail** también cae al canal "Desarrollo" (no envía); verificar la línea de log `Canal de correo activo`. Ambos `Program.cs` imprimen al arrancar (solo Development) una línea **`[DIAG User Secrets · MVC|API]`** con la ruta del `secrets.json`, si `EXISTE`, y si `Jwt:Key`/`Gmail:ClientId` cargaron (OK/FALTA) — para diagnosticar de un vistazo si el IDE carga los secretos. **Contraseña admin configurable**: `DbSeeder.SeedAsync(..., adminPassword)` recibe `Seed:AdminPassword` (resuelto en `Frontend/Program.cs`); en Development cae al respaldo `DbSeeder.DevDefaultAdminPassword` (`Admin123$`), en producción **lanza** si falta (solo afecta la creación inicial; no resetea cuentas existentes). **Acción pendiente del usuario:** regenerar el **ClientSecret de Gmail** en Google Cloud (quedó expuesto) y re-`set` en User Secrets. **Verificado:** ambos procesos arrancan y loguean `Canal de correo activo: Gmail API (envío real)`; JWT firmado con la clave de User Secrets → API 200 (clave incorrecta → 401).

14. **`borrar-usuario.cmd` con integridad referencial.** Reescrito dentro de una **transacción** (TRY/CATCH + ROLLBACK ante error). Antes de borrar el usuario hace `UPDATE … = NULL` de las **3 FK `NoAction`** confirmadas en `sys.foreign_keys` (`Publicaciones.EliminadaPorId`, `Recursos.EliminadoPorId`, `Comentarios.ModeradoPorId`); conserva los `DELETE` previos. El resto lo maneja la BD: `SetNull` (AutorId, SubidoPorId, RevisorId, ActualizadoPorId) y `Cascade` (UsuarioCompanias, Historial, Invitaciones, Roles/Claims/Logins/Tokens). **Verificado** con una prueba controlada con ROLLBACK (usuario con publicación en papelera + recurso eliminado → borra sin error de FK, sin persistir).

15. **Regla del Tutor — Opción A confirmada como ÚNICA vigente.** **El código YA era correcto** (propiedad **Y** compañía actual) en `ManejadorAccesoCompania`, `API/{Publicaciones,Recursos}Controller.Autorizado()/Alcance()` y los repos (companiaIds **AND** autorId). **No se modificó lógica.** Se **alineó la documentación** que aún describía la regla vieja (§5, §9, §12) y se anotó el punto histórico revertido en «Detalle del lote de correcciones». **Verificado en vivo por curl** (publicaciones y recursos): dueño + compañía actual → **200**; dueño que perdió la compañía → **403**; en la compañía pero no dueño → **403**; sin token → **401**; clave JWT incorrecta → **401**; el alcance del listado solo incluye lo propio dentro de la compañía vigente. *(Gotcha de pruebas con JWT a mano: `ClaimTypes.NameIdentifier` usa la URI `…xmlsoap.org/ws/2005/05/…`, no la de `Role` `…microsoft.com/ws/2008/06/…`.)*

16. **Manejo de errores amigable (API o SQL caída).** `UseExceptionHandler("/Home/Error")` activo en **todos** los entornos. `HomeController.Error` clasifica la excepción (sin exponer tecnicismos) → **Api** (`HttpRequestException`/`SocketException`, 503), **BaseDatos** (`DbException`/EF, 503) o **General** (500); loguea el detalle con Serilog. Vista `Error.cshtml` reescrita en español sobre un **nuevo `_LayoutError.cshtml` SIN consultas a BD** (usa `TemaPorDefecto` + Bootstrap CDN) — necesario porque los layouts normales consultan `ObtenerTemaAsync` y fallarían con SQL caído. `ErrorViewModel` += `Tipo`/`Titulo`/`Mensaje`. **Verificado en vivo:** login admin por cookie → `/Admin/Usuarios` con la API detenida → **503** amigable, 0 fugas técnicas. *(SQL caído: mismo mecanismo + layout sin BD por construcción; no se detuvo el servicio SQL del usuario.)*

17. **Navbar mega-menú + firma en footer.** Nuevo `MegaMenuViewComponent` (+ `Views/Shared/Components/MegaMenu/Default.cshtml`): **Niveles** (agrupados por Grupo académico, solo niveles activos) y **Categorías** activas → enlaces a `Explorar?nivelId=|categoriaId=`. Integrado en `_LayoutPublico`; estilos `.mega-menu*` responsive + modo oscuro en `site.css`. **Firma "Desarrollado por Ingeniero Alexander Torres H."** en el footer del portal y nuevo `.dash-foot` en `_LayoutPanel`. **Verificado por HTML** (19 enlaces de nivel + 2 de categoría renderizados desde BD; firma presente). Cierra los pendientes UX #2 y #7.

### 🗓️ Cambios de la sesión 22 jun 2026 (2) — correos caídos + login separado

18. **TODOS los correos estaban caídos — causa raíz y fix.** **Causa:** en la higiene de secretos (#13) quité el bloque `Gmail` de ambos `appsettings.Development.json`; como **Visual Studio no carga User Secrets** de forma confiable, `OpcionesGmail.EstaConfigurado` daba `false` y `Program.cs` registraba **`CorreoDesarrolloService`** (solo log) en vez de `CorreoGmailService` → ningún correo salía (excepción "silenciosa" por el envío best-effort). **Comparación vs versión V6 funcional:** `CorreoGmailService.cs` idéntico; la única diferencia eran las credenciales en `appsettings.Development.json`. **OAuth/RefreshToken probado contra `oauth2.googleapis.com/token` → VÁLIDO** (no era el token). **Fix:** restauré el bloque `Gmail` en ambos `appsettings.Development.json` (User Secrets mantiene prioridad). **QA real con ambas cuentas (alexander9824 y darasheincr):** los **7 tipos** de correo enviados por Gmail API con **Message Id** real y auditoría: registro recibido (×2), aprobación de registro, rechazo de registro, recuperación de contraseña, aprobación de publicación, rechazo de publicación. Asuntos/HTML/enlaces verificados en código. *(Falta solo la confirmación visual de recepción en las bandejas del usuario.)*

19. **Login administrativo completamente separado del público.** Se eliminó el enlace «Personal administrativo: acceso al panel» de `Views/Account/Login.cshtml` y, para desacople total, el enlace inverso «¿Sos lector?» de `Views/Account/LoginAdmin.cshtml`. El login admin sigue en su ruta/vista propias (`/Account/LoginAdmin`), accesible **solo por su URL** (o por el redirect de `OnRedirectToLogin` al tocar `/Admin/*`). **Validado:** público sin referencias a admin (0); admin sin enlace a lectores (0); accesos cruzados → Lector en `/Account/Login` 302+cookie; **Lector en `/Account/LoginAdmin` 200 sin cookie (rechazado + auditoría `InicioSesionDenegado`)**; Administrador/Coordinador/Tutor en `/Account/LoginAdmin` 302+cookie. La lógica de roles (`ProcesarLoginAsync(soloStaff)`) no cambió; solo se quitaron los enlaces de las vistas.

### 🗓️ Cambios de la sesión 22 jun 2026 (3) — Seguridad/Hardening + manejo global de errores (Lote 1)

> Auditoría OWASP + endurecimiento + manejo global de errores. **Lote 1** (SweetAlert2 queda para el Lote 2). Build 0/0; QA en vivo por curl. Estado base ya sólido (EF parametrizado, antiforgery global, Razor auto-encode, control de acceso Opción A, sesión única + lockout).

20. **Rate limiting** (built-in .NET 10, sin paquete): política `"auth"` (ventana fija 8/min por IP) en los POST de `Login/LoginAdmin/Registro/Restablecer` (`[EnableRateLimiting("auth")]`). El 429 se muestra con la página de error amigable. `Program.cs` (`AddRateLimiter` + `UseRateLimiter`). **Verificado:** ráfaga → 429.

21. **Encabezados de seguridad HTTP** (nuevo `Middleware/EncabezadosSeguridadMiddleware.cs`): `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`, y un **CSP base no rompedor** (`object-src 'none'; base-uri 'self'; frame-ancestors 'none'`, dejando https/inline por los CDN + scripts inline actuales; el CSP estricto requiere refactor de inline — pendiente). Verificado por `curl -I`.

22. **Hardening de cookies:** sesión y antiforgery con `HttpOnly`, `SameSite=Lax` y `Secure=Always` en producción (`SameAsRequest` en Development); cookie de sesión renombrada `ProyectoTCU.Auth`.

23. **Anti-enumeración de usuarios** (`AccountController.ProcesarLoginAsync`): se valida la contraseña **primero**; el estado de la cuenta (pendiente/rechazada/inactiva) solo se revela si la clave es correcta; correo inexistente o clave incorrecta → mensaje genérico. **Verificado:** inactivo+clave correcta→"desactivada"; inactivo+clave incorrecta→"incorrectos"; inexistente→"incorrectos".

24. **Validación de firma de imagen** (`PublicacionesController.EsImagenValida`, magic bytes JPEG/PNG/GIF/WEBP), espejo del check `%PDF-`. **Verificado:** .png falso (texto) → rechazado, no se crea la publicación.

25. **Manejo global de errores + páginas amigables:** `UseStatusCodePagesWithReExecute("/Error/{0}")` (400/401/403/404/429) + `UseExceptionHandler` (500/no controladas, ya existente). Nuevo `Controllers/ErrorController.HttpStatus(code)` + helper **`Helpers/ErroresHelper.cs`** (clasificación de excepción + contenido por código/tipo, DRY) + `ErrorViewModel` ampliado (CodigoHttp/Icono) + **una sola vista parametrizada** `Views/Shared/Error.cshtml` (sobre `_LayoutError` sin BD) para 400/401/403/404/429/500/excepción, con botón Volver/Inicio, código de referencia (RequestId) y firma del desarrollador. `AccessDeniedPath = "/Error/403"`. **Verificado:** páginas con título/firma/0 fugas; 404 autenticado conserva el código; Coordinador en ruta solo-Admin → /Error/403.

26. **API (defensa en profundidad):** `FallbackPolicy = RequireAuthenticatedUser` en `ProyectoTCU.API` (endpoint nuevo nace protegido; `/health` y `/openapi` quedan `AllowAnonymous`).

27. **SweetAlert2 en todo el proyecto (Lote 2).** Integración centralizada (DRY): nuevo `Views/Shared/_SweetAlert.cshtml` (carga el CDN + inyecta los mensajes de TempData en `window.__notif` con `@Json.Serialize`, XSS-safe) + `wwwroot/js/notificaciones.js`, incluidos en ambos layouts **antes** de `_Loader` (para que el handler de confirmación se registre antes que el del loader). **Toasts:** los mensajes `TempData["Exito"]/["Error"]/["Advertencia"]/["Info"]` se muestran como toasts SweetAlert; se **eliminaron los bloques `<div class="alert">` de ~17 vistas** (ahora centralizados). **Confirmaciones:** los `confirm()` nativos (~15 en 6 vistas: Usuarios, Recursos, Categorías, Compañías, Publicaciones, Niveles) se reemplazaron por `data-confirmar="mensaje"` (+ `data-confirmar-tipo="peligro"` en las destructivas); `notificaciones.js` intercepta el submit (preventDefault + stopImmediatePropagation) y, al confirmar, reenvía con `requestSubmit()` (así el loader global actúa normal). Modo oscuro de SweetAlert en `site.css`. **Verificado:** CDN cargado, orden correcto, `window.__notif` inyectado (toast del registro), 0 `confirm()` / 0 bloques alert restantes, 17 `data-confirmar` solo en Usuarios; build 0/0. *(El render visual del toast/diálogo se confirma en navegador.)*

> **Mejora futura:** CSP estricto (mover scripts inline a archivos + nonces).

### 🗓️ Cambios de la sesión 23 jun 2026 — Migración a Azure SQL Database

> Migración de la BD local (SQL Server `localhost`) a **Azure SQL**. **Sin cambios de lógica/entidades/repos/DbContext.** Verificado en vivo contra Azure.

28. **Azure SQL.** Servidor `elninoylabola.database.windows.net`, BD `bdelninoylabola`, usuario admin `AdminNinoylaBola`. Azure SQL **es** SQL Server → el provider `Microsoft.EntityFrameworkCore.SqlServer` y las **12 migraciones son 100% compatibles** (índices, FKs Cascade/SetNull/NoAction/Restrict, filtros globales EF; **no hay procedimientos almacenados**). La BD ya estaba **importada con datos** (22 tablas, migraciones aplicadas) → `dotnet ef database update` fue *no-op*. **Único cambio de código:** `EnableRetryOnFailure()` en ambos `Program.cs` (resiliencia ante fallos transitorios de Azure; seguro porque la app **no usa transacciones explícitas** — grep `BeginTransaction` = 0).
29. **Cadena de conexión.** De Windows Auth (`Trusted_Connection`) → **SQL Auth** con los flags pedidos: `Server=tcp:…,1433;Initial Catalog=bdelninoylabola;Persist Security Info=False;User ID=…;Password=…;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;`. Vive en **User Secrets** (dev; el `set` de `ConnectionStrings:DefaultConnection` cubre Frontend **y** API por el `UserSecretsId` compartido y **gana** sobre el `localhost` de `appsettings.json`, que queda de respaldo) y en **App Service → Connection strings** (prod, tipo *SQLAzure*). Volver a local: `dotnet user-secrets remove "ConnectionStrings:DefaultConnection" --project ProyectoTCU.Frontend`.
30. **Verificado contra Azure (en vivo):** login (admin/coordinador) 302; panel admin **10 módulos** 200 → el **Frontend y el API conectan a Azure**; datos reales (13 usuarios, 7 publicaciones, 5 recursos, 9 categorías, 19 niveles, 3 compañías); **correo real** por Gmail (nuevo remitente `elninoylabolaservicioestudian@gmail.com`, Message Id) leyendo/escribiendo en Azure; **auditoría** escrita y leída en Azure. **0 errores de conexión** en los logs.

> **Pendiente del DESPLIEGUE (no de la BD):** la arquitectura son **2 procesos** (MVC + API) → en Azure necesitan **2 App Services** y, sobre todo, **storage compartido para los archivos** de Recursos/Publicaciones (hoy en disco local `App_Data/recursos`; entre dos App Services hay que usar **Azure Files/Blob**). En prod, setear como App Settings: `Jwt__Key`, `Gmail__Remitente/ClientId/ClientSecret/RefreshToken`, `Seed__AdminPassword`, `Api__BaseUrl`, `ASPNETCORE_ENVIRONMENT=Production`.

### 🗓️ Cambios de la sesión 23 jun 2026 (2) — Config consolidada en `appsettings.json`

31. **Cadena de Azure y Gmail nuevo movidos a `appsettings.json`.** Se puso la cadena de **Azure SQL** directamente en **ambos `appsettings.json`** (Frontend y API) y se **quitó el respaldo `localhost`** → ya no se puede caer a la BD local en silencio si User Secrets no carga (el `?? throw` ya no aplica porque appsettings siempre trae Azure). El bloque **Gmail** de appsettings quedó con el remitente nuevo **`elninoylabolaservicioestudian@gmail.com`** (+ credenciales nuevas) y se **espejó en User Secrets** (las 4 claves `Gmail:*` actualizadas a esos mismos valores) para que coincidan en ambas fuentes sin importar la precedencia. **`Jwt:Key` sigue SOLO en User Secrets** (en appsettings solo viven `Issuer`/`Audience`); si algún día se limpia User Secrets, pasarla también a appsettings o el JWT caerá a la clave de respaldo de Development. ⚠️ Ahora el **password de Azure y el ClientSecret de Gmail están en texto plano en `appsettings.json`** → **no versionar estos archivos en repo público**; en prod, App Settings / variables de entorno. Sin migraciones, sin cambios de lógica.

---

## 1. Objetivo general
Portal académico **multi-tenant** (varias "Compañías"/organizaciones) para **El Niño y la Bola** (Calle Blancos, Guadalupe, Costa Rica). Permite publicar y consultar contenido académico (publicaciones por nivel/categoría), gestionar recursos PDF, comentar y administrar usuarios con un **flujo editorial de aprobación**. La plataforma es **privada** (requiere autenticación para todo el contenido). Es un proyecto académico (TCU).

---

## 2. Arquitectura actual
**Solución `.slnx` con 4 proyectos** (patrón por capas; la dependencia apunta hacia el dominio):

- **`ProyectoTCU.Backend`** (Class Library, .NET 10) → dominio + datos + lógica.
  - Entidades, enums, `ApplicationDbContext` (EF Core), migraciones, `DbSeeder`, repositorios, **servicios** (negocio + infraestructura), Identity (claims factory, validador de contraseñas) y correo (Gmail).
- **`ProyectoTCU.Contracts`** (Class Library, .NET 10, **nuevo**) → contratos compartidos MVC↔API: DTOs, Requests, Responses, Enums y opciones de configuración. Hoy: `Configuracion/JwtOptions`, `Dtos/{CategoriaDto, NivelAcademicoDto, GrupoAcademicoDto, UsuarioDto, CompaniaDto, CompaniaMiembrosDto (+MiembroDto, UsuarioDisponibleDto), RecursoDto, PublicacionDto, ComentarioDto, RevisionDto}`, `Requests/{CategoriaRequest, NivelAcademicoRequest, UsuarioRequest, CompaniaRequest, RecursoRequest, PublicacionRequest, ResolucionRequest}`, `Responses/InvitacionResponse`.
- **`ProyectoTCU.API`** (ASP.NET Core Web API, .NET 10, **nuevo**) → REST + **JWT (validación)** + **OpenAPI nativo** (`/openapi/v1.json`). Hoy expone `CategoriasController` (`api/categorias`), `NivelesController` (`api/niveles`), `UsuariosController` (`api/usuarios`), `CompaniasController` (`api/companias`), `RecursosController` (`api/recursos`), `PublicacionesController` (`api/publicaciones`, incl. `/historial` y `/enviar-aprobacion`), `ComentariosController` (`api/comentarios`) y `AprobacionesController` (`api/aprobaciones`). Para Usuarios la API configura **`AddIdentityCore`** (UserManager/RoleManager, sin cookie) + canal de correo (Gmail vía los mismos User Secrets que el MVC). Para Recursos y Publicaciones la API maneja los **archivos (PDF + portada)** vía `IAlmacenArchivos` apuntando a la **MISMA carpeta `App_Data/recursos` del MVC** (disco compartido); los binarios llegan como multipart. Referencia → Backend + Contracts. La API **no** emite tokens JWT (D3), solo los valida.
- **`ProyectoTCU.Frontend`** (ASP.NET Core MVC, .NET 10) → presentación + **BFF**.
  - Controllers (públicos + área `Admin`), Vistas Razor, ViewModels, `Authorization` (policy + handler), `Servicios/UsuarioActual`, `Servicios/Api` (emisor JWT + `DelegatingHandler`), `ConsumoServices` (clientes HTTP de la API), `Program.cs`.

**Modelo de la migración (BFF):** el navegador habla **solo** con el MVC (cookie + antiforgery). El MVC **emite un JWT** del usuario actual (clave compartida) y consume la API por HTTP; la API valida el JWT y **reutiliza los servicios de dominio** del Backend. Migración **incremental por módulo**: hoy **Categorías**, **Niveles**, **Usuarios**, **Compañías**, **Recursos (admin)**, **Publicaciones (admin completo, incl. flujo editorial)**, **Comentarios (moderación)** y **Aprobaciones** pasan por la API; el resto (Auditoría, portal público, auto-registro/activación, comentar del portal y descarga/servido de archivos) sigue consumiendo el Backend directamente.

**Referencias:** `API → {Backend, Contracts}` · `Frontend → {Backend, Contracts}`.

**Patrones usados:** Repositorio + Servicio con DI; ViewModels; Areas MVC; autorización por **policies** + **resource-based handler**; Options pattern; soft-delete por estado; claims de negocio en cookie (MVC) y en JWT (API); correo con canal intercambiable.

> **Cambio 16 CASI COMPLETO.** Ejemplo de referencia del usuario: `C:\Users\Alexander Torres\Desktop\Proyecto ejemplo\TodoFrenos-main`. Decisiones aprobadas D1–D5 en §8. Fases 0–8 (andamiaje, Categorías, Niveles, Usuarios, Compañías, Recursos, Publicaciones, Comentarios, Flujo editorial/Aprobaciones) hechas y validadas e2e; **solo falta Auditoría**.

---

## 3. Tecnologías y versiones
| Tecnología | Versión |
|---|---|
| .NET SDK | 10.0.300 / 10.0.301 |
| ASP.NET Core MVC | net10.0 |
| Entity Framework Core (SqlServer/Design/Tools) | 10.0.9 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.9 |
| Serilog.AspNetCore | 10.0.0 |
| Serilog.Sinks.File | 7.0.0 |
| Google.Apis.Gmail.v1 | 1.74.0.4162 |
| Bootstrap | 5.3.3 (CDN) |
| Bootstrap Icons | 1.11.3 (CDN) |
| DataTables (integración Bootstrap 5) | 2.1.8 (CDN) |
| Microsoft.AspNetCore.Authentication.JwtBearer (API) | 10.0.9 |
| Microsoft.AspNetCore.OpenApi (API, OpenAPI nativo) | 10.0.9 |
| System.IdentityModel.Tokens.Jwt (MVC, emisión JWT) | 8.0.1 |
| Fuentes | Outfit + Inter (Google Fonts, CDN) |
| jQuery + jQuery Validation | local (`wwwroot/lib`) |
| SQL Server | instancia **por defecto `MSSQLSERVER`** (NO LocalDB) |
| dotnet-ef | global tool |

> **No** se usan Angular/React/Vue (requisito). Todo es Razor + Bootstrap 5.

---

## 4. Estructura de carpetas y archivos importantes
```
ProyectoTCU.slnx
├── docs/   (análisis previos + este handoff)
│   ├── handoff-estado-proyecto.md   ← ESTE documento
│   ├── analisis-reutilizacion-template.md
│   ├── arquitectura-funcional.md
│   ├── diseno-base-datos.md
│   └── arquitectura-tecnica.md
├── borrar-usuario.cmd   (utilidad: borra un usuario de prueba por correo)
├── ProyectoTCU.Backend/
│   ├── Common/  IUsuarioActual.cs, PagedResult.cs
│   ├── Data/  ApplicationDbContext.cs, DbSeeder.cs, Migrations/
│   ├── Identity/  FabricaClaimsCompania.cs, ValidadorHistorialContrasena.cs
│   ├── Models/
│   │   ├── Entities/  (Compania, UsuarioCompania, Categoria, GrupoAcademico,
│   │   │     NivelAcademico, Publicacion, RevisionPublicacion, Recurso(+Descarga, SIN EsPublico),
│   │   │     Comentario, RegistroAuditoria, InvitacionActivacion, HistorialContrasena,
│   │   │     ConfiguracionInstitucional)
│   │   ├── Enums/  (EstadoCuenta, EstadoPublicacion, EstadoInvitacion, AccionRevision, EstadoComentario, TipoConfiguracion)
│   │   └── Identity/  ApplicationUser.cs, ApplicationRole.cs
│   ├── Repositories/  IPublicacionRepository, ICompaniaRepository (+impl)
│   └── Services/  (Publicacion, FlujoEditorial, PortalPublico, Compania, Categoria,
│         NivelAcademico, Usuario(Admin), Invitacion, HistorialContrasena, Recurso,
│         AlmacenArchivos, Comentario, MiCuenta, Auditoria, ConfiguracionInstitucional)
│         + Correo/ (Gmail, Desarrollo, Opciones)
├── ProyectoTCU.Contracts/   (NUEVO — contratos compartidos MVC↔API)
│   ├── Configuracion/  JwtOptions.cs
│   ├── Dtos/  CategoriaDto, NivelAcademicoDto, GrupoAcademicoDto, UsuarioDto, CompaniaDto,
│   │     CompaniaMiembrosDto (+MiembroDto, UsuarioDisponibleDto), RecursoDto, PublicacionDto,
│   │     ComentarioDto, RevisionDto
│   ├── Requests/  CategoriaRequest, NivelAcademicoRequest, UsuarioRequest, CompaniaRequest,
│   │     RecursoRequest, PublicacionRequest, ResolucionRequest
│   └── Responses/  InvitacionResponse
├── ProyectoTCU.API/   (NUEVO — Web API: JWT + OpenAPI nativo)
│   ├── Program.cs   (controllers, OpenAPI, JWT bearer, DbContext, AddIdentityCore, correo Gmail,
│   │     almacén compartido, DI de TODOS los módulos migrados; User Secrets compartidos)
│   ├── appsettings.json (ConnectionString + Jwt)
│   ├── Servicios/  UsuarioActualApi.cs (IUsuarioActual desde el JWT)
│   └── Controllers/  Categorias, Niveles, Usuarios, Companias, Recursos, Publicaciones,
│         Comentarios, Aprobaciones (api/<modulo>)
└── ProyectoTCU.Frontend/
    ├── Program.cs   (DI, Identity, policies, pipeline, seed, cliente API)
    ├── appsettings.json / appsettings.Development.json  (+ Jwt + Api:BaseUrl)
    ├── App_Data/recursos/   (archivos PDF e imágenes, FUERA del webroot)
    ├── Authorization/  PoliticasAcceso, RequisitoAccesoCompania, ManejadorAccesoCompania
    ├── Servicios/  UsuarioActual.cs + Api/ (EmisorJwt, JwtBearerDelegatingHandler)
    ├── ConsumoServices/  clientes HTTP tipados de la API: Categoria, Nivel, Usuario, Compania,
    │     Recurso, Publicacion, Comentario, Aprobacion (+ApiService)
    ├── Controllers/  Home, Account, Explorar, Recursos(público), Contenido
    ├── Areas/Admin/Controllers/  Dashboard, Usuarios, Companias, Categorias, Niveles,
    │     Publicaciones, Aprobaciones, Recursos, Comentarios, Auditoria, Configuracion
    ├── Models/ErrorViewModel.cs + Models/ViewModels/  (Login, Usuario, Catalogo, Portal,
    │     PublicacionForm, PublicacionIndex, PublicacionDetalle, CompaniaForm/Miembros, Auditoria, Recurso, Configuracion)
    ├── Views/  Home, Account, Explorar, Recursos, Shared (layouts/partials: _Loader, _DataTablesScripts,
    │     _LogoDefs, _TemaInstitucional, _ThemeToggle), Areas/Admin/Views/* (incl. Configuracion/Index)
    └── wwwroot/  css/site.css, js/loader.js, js/theme.js, lib/ (bootstrap, jquery), logs/  (Serilog)
```
**Archivos clave:** `Program.cs`, `ApplicationDbContext.cs`, `DbSeeder.cs`, `PoliticasAcceso.cs`/`ManejadorAccesoCompania.cs` (incluye la regla de propiedad del Tutor), `FabricaClaimsCompania.cs`, `ConfiguracionInstitucionalService.cs` (logo/colores/tema), `Areas/Admin/Controllers/ConfiguracionController.cs`, `Views/Shared/_LayoutPublico.cshtml` y `_LayoutPanel.cshtml`, `_SidebarAdmin.cshtml`, `_LogoDefs.cshtml`/`_TemaInstitucional.cshtml`/`_ThemeToggle.cshtml`, `wwwroot/js/{loader,theme}.js`, `_DataTablesScripts.cshtml`.

---

## 5. Funcionalidades implementadas (terminadas y verificadas e2e)
- **Identidad y Login** (Identity + cookie), logout, redirección por rol.
- **Plataforma privada** (todo requiere login — *FallbackPolicy*).
- **Gestión de Usuarios** (Admin): CRUD, asignación de rol y compañías, **invitación por correo** (Gmail API) con token de 15 días, activación con establecimiento de contraseña, **historial de contraseñas (últimas 3)**, desactivar/reactivar, reenviar invitación.
- **Auto-registro público con aprobación** (solo rol **Lector**): registro → `PendienteAprobacion` → Admin aprueba (correo) o rechaza.
- **Compañías** (multi-tenant): CRUD + asignación de miembros; **control de acceso por compañía** (Coordinador/Tutor acotados; Admin global); **borrado lógico** (Activar/Inactivar, sin eliminación física).
- **Catálogos**: Categorías y Niveles académicos (CRUD Admin; grupos académicos sembrados). Categorías con **borrado lógico**.
- **Publicaciones**: CRUD con FK a Categoría/Nivel/Compañía, autor, slug único, **imagen de portada opcional** y **PDF opcional** (subir/reemplazar/quitar/descargar). **El Tutor ve/edita/elimina las propias por PROPIEDAD + COMPAÑÍA ACTUAL** (`AutorId`): **solo mientras siga perteneciendo a la compañía de la publicación**; si deja de pertenecer, pierde el acceso aunque sea el autor (Opción A). Coordinador por compañía actual; Admin global. **La compañía se fija al crear y NO cambia al editar** (dato histórico inmutable; en edición se muestra solo lectura).
- **Flujo editorial**: Tutor envía a aprobación → Coordinador/Admin aprueba/rechaza (con motivo) → historial de revisiones → **correo al autor**.
- **Portal público** (privado tras login): home (destacadas/recientes/categorías), **explorar con búsqueda en vivo** (filtra mientras se escribe, sin Enter ni recarga; vía `fetch` a `Explorar/Buscar` + paginación AJAX), detalle por slug (contador de lecturas), relacionadas.
- **Recursos** (PDF): subida y **edición** (metadatos + reemplazo de PDF) validadas (tipo+tamaño+firma `%PDF-`), almacenamiento fuera del webroot, descarga registrada. **El Tutor ve/edita/elimina los propios por PROPIEDAD + COMPAÑÍA ACTUAL** (`SubidoPorId`): **solo mientras siga en la compañía del recurso** (Opción A); la **compañía es inmutable al editar** (dato histórico), pero el acceso depende de la membresía vigente. Al **asociar** un recurso, solo a publicaciones **propias y de su compañía actual** (validado server-side). **Todos los recursos exigen autenticación** (ya no existe `EsPublico`/"descarga pública").
- **Comentarios**: comentar publicaciones publicadas (autenticado), moderación (ocultar/mostrar) por Coordinador/Admin de su compañía.
- **Mi cuenta** (Lector y todos): perfil, mis comentarios, mis descargas, cambiar contraseña.
- **Auditoría**: bitácora de negocio (`RegistroAuditoria`) consultable por Admin.
- **Dashboard Admin real**: métricas reales (publicaciones, usuarios, **comentarios**, **usuarios pendientes de aprobación**) + listas de **publicaciones recientes** y **aprobaciones pendientes**.
- **DataTables (Bootstrap 5)** en los 7 listados del panel (Usuarios, Compañías, Categorías, Publicaciones, Recursos, Comentarios, Auditoría): **búsqueda en vivo**, orden y paginación en cliente.
- **Loader global** (overlay + spinner Bootstrap 5): al navegar y al enviar formularios (crear/actualizar/eliminar), con spinner en el botón y anti-doble-envío.
- **Sesión única**: iniciar sesión desde otro dispositivo invalida la sesión anterior (rotación del SecurityStamp + `ValidationInterval = 0`).
- **Configuración Institucional** (Admin): módulo clave-valor escalable. Administra el **logo SVG** (subir/reemplazar, vista previa, valida solo `.svg`, fecha + usuario del cambio) y los **colores institucionales** (principal/secundario). La tabla "Configuraciones activas" muestra **solo logo + colores**; las claves sin uso (nombre, favicon, contacto, redes, mensaje) se **eliminaron** y el `DbSeeder` limpia las obsoletas. La estructura clave-valor sigue lista para agregar nuevas configuraciones a futuro.
- **Logo institucional dinámico**: el SVG cargado se aplica en **todo el sistema** (navbar, login, index, footer, sidebar) sin tocar código; si no hay logo, usa el por defecto.
- **Colores institucionales dinámicos**: principal/secundario inyectados como variables CSS → navbar, botones, enlaces y elementos destacados.
- **Modo claro/oscuro**: toggle en el navbar (Bootstrap 5.3 `data-bs-theme`); preferencia persistida en `localStorage` (sobrevive a cambio de página, logout y re-ingreso en el mismo navegador); aplica a portal, panel, tablas/DataTables, formularios y modales.
- **Logging técnico**: Serilog (consola + archivo rotativo en `wwwroot/logs`).
- **Correo Gmail real**: configurado y enviando (con fallback a log si no hay credenciales).

### Detalle de las últimas fases entregadas (sin migraciones nuevas)
- **Cambio 9 — Tutor por propietario (Publicaciones):** el listado se filtra por `AutorId` para el Tutor; el handler `ManejadorAccesoCompania` exige autoría al Tutor (no al Coordinador) en Details/Edit/Delete/EnviarAprobación; `ContenidoController` no sirve portada/PDF de borradores ajenos. Nuevo `IUsuarioActual.EsCoordinador`.
- **Cambio 10 — Tutor por propietario (Recursos) + edición:** `ListarGestionAsync` admite `subidoPorId`; el handler exige autoría también sobre `Recurso` (por `SubidoPorId`); se agregó **Edit** (acción + vista `Recursos/Edit.cshtml`, reemplazo opcional del PDF); el desplegable de asociación muestra solo publicaciones del propio Tutor. Validación de PDF extraída a `ValidarPdfAsync` (reutilizada por subir y editar).
- **Cambios 12/13 — Borrado lógico:** Compañías y Categorías pasan de `Delete` físico a `Desactivar`/`Reactivar` (togglean `Activa`). Se eliminó del repositorio de Compañías la capacidad `Remove`/`TienePublicacionesAsync`. La vista `Companias/Delete.cshtml` se eliminó. Los inactivos no aparecen en desplegables ni en el portal, pero sí en el panel para reactivarlos.
- **Cambio 14 — Dashboard real:** nuevo `IComentarioService.ContarAsync`; el `DashboardController` arma 4 indicadores reales + listas (recientes / aprobaciones pendientes). "Pendientes" = usuarios `PendienteAprobacion`; "Aprobaciones pendientes" = publicaciones `Pendiente`.
- **Cambio 5 — DataTables:** CSS en `_LayoutPanel`; partial `_DataTablesScripts.cshtml` (jQuery local + DataTables CDN + init en español) incluido vía `@section Scripts` en los 7 Index (tablas con clase `js-datatable`, columna Acciones `no-sort`). Los 3 listados que paginaban en servidor (Usuarios, Publicaciones, Auditoría) ahora cargan todo (cliente). Comentarios pasó de `list-group` a tabla.
- **Cambio 8 — Loaders:** `wwwroot/js/loader.js` + partial `_Loader.cshtml` + estilos `.app-loader` en `site.css`, incluidos en ambos layouts. Excluye descargas/externos/anclas/togglers; respeta validación de cliente y `confirm()`; timeout de seguridad de 8 s.
- **Cambio 6 — Sesión única:** `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero` en `Program.cs`; en el login se valida con `CheckPasswordSignInAsync` → `UpdateSecurityStampAsync` → `SignInAsync` (la cookie nueva lleva el sello nuevo; las anteriores quedan inválidas).

### Detalle del último lote (Configuración Institucional, Recursos privados, modo oscuro)
- **Antiforgery global:** `AutoValidateAntiforgeryTokenAttribute` registrado en `AddControllersWithViews` → todo POST/PUT/DELETE/PATCH valida antiforgery automáticamente (los `[ValidateAntiForgeryToken]` por acción quedan redundantes pero inocuos).
- **Configuración Institucional (Cambios 1/3):** entidad clave-valor `ConfiguracionInstitucional` (+ enum `TipoConfiguracion`), `IConfiguracionInstitucionalService` con **caché en memoria** (`IMemoryCache`, 30 min, invalidada al guardar), `Areas/Admin/ConfiguracionController` (solo Administrador). El `DbSeeder` siembra las claves faltantes (idempotente). **Migración `AddConfiguracionInstitucional`** (también dropea `EsPublico`).
- **Logo SVG dinámico (Cambio 2):** el SVG se guarda como texto en BD; `ObtenerLogoSymbolAsync` lo transforma a `<symbol id="logo">` y `_LogoDefs.cshtml` lo renderiza (o el default). Se **sanea** el SVG (se quitan `<script>`, `on*`, `javascript:`). Vista previa cliente con `FileReader`.
- **Colores (Cambio 6):** `_TemaInstitucional.cshtml` (en el `<head>` de ambos layouts) inyecta `--azul`/`--verde`/`--bs-primary(-rgb)` desde BD, derivando tonos con `color-mix`.
- **Recursos privados (Cambio 4):** se eliminó `EsPublico` de entidad, índice, servicio, inputs, controladores y vistas; la descarga ya exige auth por `FallbackPolicy`.
- **Modo oscuro (Cambio 5):** `data-bs-theme` aplicado temprano en el `<head>` (sin parpadeo) desde `localStorage`; `wwwroot/js/theme.js` (toggle + persistencia) + partial `_ThemeToggle.cshtml`; overrides `[data-bs-theme=dark]` en `site.css`.

### Detalle del lote de correcciones (sin migraciones)
> **Diagnóstico clave:** el modelo de datos YA era correcto (`Publicacion.CompaniaId`/`Recurso.CompaniaId` almacenan la compañía de creación). Los fallos eran de **lógica**, no de datos → no se requirió migración ni cambiar entidades.
- **Tutor que cambia de compañía (integridad histórica):** (1) ⚠️ **[REVERTIDO el 20 jun — ver §8 #14 y «Cambios 20 jun» #7; regla vigente: Opción A = propiedad + compañía actual]** el handler `ManejadorAccesoCompania` daba acceso al Tutor **por PROPIEDAD** (`AutorId`/`SubidoPorId`) **sin exigir su compañía actual**; (2) `ActualizarAsync` (Publicación y Recurso) **ya no reasigna `CompaniaId`** → la compañía es inmutable (se conserva la de creación). En las vistas de edición la compañía es **solo lectura** (`CompaniaNombre`).
- **Asociación de recursos:** un Tutor solo asocia recursos a publicaciones **propias y de su compañía actual**. Validado **server-side** (`RecursosController.PublicacionAsociableAsync`) en Create y Edit, y el desplegable se filtra a (compañía actual + autor).
- **Búsqueda en vivo en Explorar:** nueva acción `Explorar/Buscar` que devuelve el partial `_ResultadosExplorar`; la vista hace `fetch` debounced (250 ms) al escribir/cambiar filtros y reemplaza la grilla; paginación AJAX por `data-page`. Sin Enter, sin recargar.
- **Configuración reducida (Correcciones 4/5 + favicon):** se eliminaron las claves sin uso (nombre, correo, teléfono, dirección, redes, mensaje **y favicon**) del seed, su UI (`GuardarGenerales`) y los campos del VM; el nombre institucional vuelve a ser **constante** (`TemaPorDefecto.Nombre`). El `DbSeeder` borra las filas obsoletas al arrancar.

### Migración MVC + API — Cambio 16 (EN PROGRESO)
**Fase 0 (andamiaje):** se crearon `ProyectoTCU.Contracts` y `ProyectoTCU.API` y se integraron a la `.slnx`. La API configura controllers, **OpenAPI nativo de .NET 10**, **JWT bearer (validación)** y autorización. `JwtOptions` (Contracts) es la config compartida. Verificado: `/health` 200 + `/openapi/v1.json`.
**Fase 1 (módulo Categorías, patrón BFF):**
- **Contracts:** `CategoriaDto`, `CategoriaRequest`.
- **API:** `CategoriasController` (`api/categorias`, `[Authorize(Roles="Administrador")]`) que reutiliza `ICategoriaService`; `UsuarioActualApi` implementa `IUsuarioActual` leyendo los claims del JWT; `Program.cs` registra `DbContext` + `IAuditoriaService` + `ICategoriaService` y fija `MapInboundClaims=false`, `NameClaimType=NameIdentifier`, `RoleClaimType=Role`.
- **MVC (BFF):** `EmisorJwt` acuña un JWT del principal de la cookie (claims NameIdentifier/Role/`compania_id`/`nombre_completo`, con `OutboundClaimTypeMap` limpio para escribirlos tal cual); `JwtBearerDelegatingHandler` lo adjunta a cada llamada; `CategoriaApiService` (HttpClient tipado, base `Api:BaseUrl`) consume la API; el **`CategoriasController` del MVC pasó a inyectar `ICategoriaApiService`** (mapea DTO↔vista → **vistas/ViewModels sin cambios**).
- **Clave:** la migración es **aditiva e incremental**; el resto de módulos sigue usando el Backend directo. **✅ Validado end-to-end** por el usuario (API + MVC + SQL): el CRUD de Categorías y la autorización por rol (mapeo de claims del JWT) funcionan. Ver §16 para cómo ejecutar los 2 procesos.

**Fase 2 (módulo Niveles académicos, patrón BFF):**
- **Contracts:** `NivelAcademicoDto`, `GrupoAcademicoDto` (grupo con sus niveles), `NivelAcademicoRequest`.
- **API:** `NivelesController` (`api/niveles`, `[Authorize(Roles="Administrador")]`) que reutiliza `INivelAcademicoService`. Endpoints: `GET /grupos` (grupos + niveles, alimenta el listado agrupado y el desplegable), `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` (borrado físico con guard "tiene publicaciones"). `Program.cs` registra `INivelAcademicoService` (sus dependencias `DbContext`/`IAuditoriaService`/`IUsuarioActual→UsuarioActualApi` ya estaban de la Fase 1).
- **MVC (BFF):** `NivelApiService` (HttpClient tipado) consume la API; el **`NivelesController` del MVC pasó a inyectar `INivelApiService`** y reconstruye las entidades de dominio (`GrupoAcademico` con sus `Niveles`) que la vista esperaba → **vistas/ViewModels sin cambios**.
- **Aditivo:** `INivelAcademicoService` **sigue registrado** en el MVC porque Explorar (portal), Publicaciones y Recursos lo usan directo (no migrados). **✅ Validado end-to-end** por el usuario.

**Fase 3 (módulo Usuarios, patrón BFF):**
- **Contracts:** `UsuarioDto` (Estado como `int`, para no acoplar Contracts al dominio), `UsuarioRequest`, `Responses/InvitacionResponse` (token + datos para el correo).
- **API:** `UsuariosController` (`api/usuarios`, `[Authorize(Roles="Administrador")]`) que reutiliza `IUsuarioAdminService`. Endpoints: `GET /` (listado), `GET /{id}`, `POST /` (crea y **devuelve el token** de invitación), `PUT /{id}`, `POST /{id}/{desactivar|reactivar|aprobar|rechazar}`, `POST /{id}/reenviar-invitacion`. `Program.cs` configura **`AddIdentityCore<ApplicationUser>().AddRoles().AddEntityFrameworkStores()`** (UserManager/RoleManager SIN cookie — la API usa JWT), el canal de correo (Gmail/Desarrollo) cargando los **mismos User Secrets** que el MVC, `IInvitacionService` y `IUsuarioAdminService`.
- **MVC (BFF):** `UsuarioApiService` (HttpClient tipado) consume la API; el **`UsuariosController` del MVC pasó a inyectar `IUsuarioApiService`**. Reconstruye `PagedResult<UsuarioListadoDto>`/`ApplicationUser` para no tocar vistas/ViewModels.
- **Reparto del correo:** el correo de **INVITACIÓN** lo envía el MVC (el enlace de activación es ruta MVC): la API devuelve el token y el controlador arma la URL y manda el correo. El de **APROBACIÓN** (sin URL) lo envía la API dentro del servicio.
- **Robustez:** el envío de correo es **best-effort** — un fallo (p. ej. token de Gmail caducado) ya **no tumba la operación**: el usuario se crea/aprueba igual y se muestra aviso/log (`UsuariosController.EnviarInvitacionAsync` try/catch + bool; `UsuarioAdminService.AprobarRegistroAsync` try/catch + `ILogger`). **✅ Validado e2e** con los 10 escenarios y con correo Gmail real (invitación + reenvío a una bandeja, aprobación a otra).
- **Aditivo:** `IUsuarioAdminService` **sigue registrado** en el MVC porque el auto-registro público (`AccountController.RegistrarLectorAsync`) lo usa directo (no migrado). Los desplegables de roles (Identity `RoleManager`) y compañías (`ICompaniaService`) los arma el MVC localmente.

**Fase 4 (módulo Compañías, patrón BFF):**
- **Contracts:** `CompaniaDto` (+ conteo `Miembros`), `CompaniaRequest`, y el composite `CompaniaMiembrosDto` (con `MiembroDto` y `UsuarioDisponibleDto`) para la pantalla de miembros.
- **API:** `CompaniasController` (`api/companias`, `[Authorize(Roles="Administrador")]`) que reutiliza `ICompaniaService`. Endpoints: `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `POST /{id}/{desactivar|reactivar}`, **`GET /{id}/miembros`** (composite), **`POST /{id}/miembros`** (asignar, body = usuarioId), **`DELETE /{id}/miembros/{usuarioId}`** (quitar). `Program.cs` registra `ICompaniaRepository` + `ICompaniaService`.
- **MVC (BFF):** `CompaniaApiService` (HttpClient tipado) consume la API; el **`CompaniasController` del MVC pasó a inyectar `ICompaniaApiService`**. Reconstruye entidades `Compania`/`UsuarioCompania` (incluida una colección `Usuarios` del tamaño del conteo para que `Usuarios.Count` funcione en el Index) → vistas/ViewModels sin cambios.
- **Aditivo:** `ICompaniaService` **sigue registrado** en el MVC porque Publicaciones, Recursos y Usuarios lo usan para sus desplegables (no migrados). **✅ Validado e2e** (CRUD + borrado lógico + miembros + rechazos de código/miembro duplicados), verificado contra la BD.

**Fase 5 (módulo Recursos — admin, patrón BFF + archivos):** primer módulo "pesado" (autorización resource-based + archivos fuera del webroot).
- **Contracts:** `RecursoDto` (metadatos; el binario NO viaja aquí), `RecursoRequest` (metadatos para crear/actualizar).
- **API:** `RecursosController` (`api/recursos`, `[Authorize(Roles="Administrador,Coordinador,Tutor")]` = PanelGestion) que reutiliza `IRecursoService`. Endpoints: `GET /` (alcance por rol), `GET /{id}`, `POST /` (multipart), `PUT /{id}` (multipart, archivo opcional), `DELETE /{id}`. **Autorización resource-based reimplementada en el controlador** (réplica de `ManejadorAccesoCompania`: Admin siempre; Tutor puro por `SubidoPorId`; Coordinador por compañía → 403 si no). El **archivo** se maneja vía `IAlmacenArchivos` apuntando a la carpeta `App_Data/recursos` del MVC (config `RutaBase` absoluta a `../ProyectoTCU.Frontend/App_Data/recursos`). `Program.cs` registra `OpcionesAlmacenamiento` (RutaBase compartida) + `IAlmacenArchivos` + `IRecursoService`.
- **MVC (BFF):** `RecursoApiService` (HttpClient) **arma el multipart** (metadatos + `IFormFile`) y mapea 200/400/403/404 a `EstadoRecurso`; el **`RecursosController` del MVC pasó a inyectar `IRecursoApiService`** y reconstruye `Recurso` para el Index. Sigue armando los desplegables (compañías/categorías/niveles/publicaciones) y validando **server-side la asociación a publicación** (`PublicacionAsociableAsync`, con `IPublicacionService`).
- **Archivos:** la **descarga pública** y el **listado público** (`Controllers/RecursosController`) se quedan en el MVC usando `IRecursoService`+`IAlmacenArchivos` (leen el **mismo disco compartido** donde la API guardó el archivo). Por eso ambos servicios **siguen registrados** en el MVC.
- **✅ Validado e2e** con PDF real: subir→archivo en disco, listar, descarga del MVC sirve el PDF, editar reemplaza+borra el viejo, eliminar borra fila+archivo; y la autorización por rol (admin/tutor-ajeno/coordinador/sin-token) devolvió 200/403/200/401 según corresponde.

**Fase 6 (módulo Publicaciones — admin CRUD, patrón BFF + archivos):** el módulo central; **misma plantilla que Recursos** pero con **dos archivos (portada + PDF)**, **slug** autogenerado, alcance por rol y estado por rol.
- **Contracts:** `PublicacionDto` (metadatos + `TienePortada`/`PdfNombreOriginal`; `Estado` como int), `PublicacionRequest` (metadatos + `QuitarPortada`/`QuitarPdf`).
- **API:** `PublicacionesController` (`api/publicaciones`, `[Authorize(Roles="Administrador,Coordinador,Tutor")]`) que reutiliza `IPublicacionService` (incluye el slug). Endpoints: `GET /` (alcance por rol), `GET /{id}`, `POST /` (multipart), `PUT /{id}` (multipart), `DELETE /{id}`. **Autorización resource-based replicada** (Admin; Tutor puro por `AutorId`; Coordinador por compañía → 403). La API fija `AutorId` desde el JWT, fuerza `Estado=Borrador` a no-admin al crear y **conserva** el estado al editar (las transiciones pasan por el flujo editorial); compañía inmutable al editar (servicio). `Program.cs` registra `IPublicacionRepository` + `IPublicacionService` (el almacén ya está de la Fase 5).
- **MVC (BFF):** `PublicacionApiService` (HttpClient) arma el multipart (metadatos + portada + PDF). El **`PublicacionesController` del MVC** quedó **híbrido**: **Index/Create/Edit/Delete por la API**; **Details y EnviarAprobacion siguen por Backend directo** (usan `IFlujoEditorialService` — flujo editorial / módulo Aprobaciones, no migrado). Conserva la **validación de archivos** (`ValidarArchivos`, portada+PDF) y los desplegables.
- **Archivos:** `ContenidoController` (sirve portada/PDF) y el portal público siguen en el MVC leyendo el **disco compartido**. Por eso `IPublicacionService`+`IAlmacenArchivos` **siguen registrados** en el MVC.
- **✅ Validado e2e** con archivos reales: crear con portada+PDF (slug autogenerado, Estado Publicado), `ContenidoController` sirve portada (image/png) y PDF, editar quita portada + reemplaza PDF (borra los viejos), eliminar borra fila+archivos; autorización por rol 200/403/200/403/401; `AutorId` tomado del JWT.

**Fase 7 (módulo Comentarios — moderación, patrón BFF):** módulo simple (sin archivos), solo **Admin/Coordinador**.
- **Contracts:** `ComentarioDto` (Id, UsuarioNombre, PublicacionTitulo, Contenido, FechaCreacion, Estado int).
- **API:** `ComentariosController` (`api/comentarios`, `[Authorize(Roles="Administrador,Coordinador")]`) que reutiliza `IComentarioService`. Endpoints: `GET /` (alcance por compañía: Admin todo, Coordinador sus compañías), `POST /{id}/ocultar`, `POST /{id}/mostrar`. **Autorización resource-based** sobre la **publicación del comentario** (Admin; Coordinador por la compañía de la publicación → 403). `Program.cs` registra `IComentarioService`.
- **MVC (BFF):** `ComentarioApiService` (HttpClient) + el **`ComentariosController` del MVC pasó a inyectar `IComentarioApiService`**; reconstruye `Comentario` para la vista. Mapea 403→Forbid, 404→NotFound, error→TempData. La vista NO cambia.
- **Aditivo:** `IComentarioService` **sigue registrado** en el MVC porque el portal (`ExplorarController`: comentar/listar) y el Dashboard (métricas, `ContarAsync`) lo usan directo.
- **✅ Validado e2e**: Index lista; Ocultar→Oculto y Mostrar→Visible (por MVC); autorización por rol verificada (admin 200, coordinador de la compañía de la publicación 200, coordinador de otra 403, tutor 403 (rol no permitido), sin token 401).

**Fase 8 (Flujo editorial / Aprobaciones, patrón BFF):** completa el flujo editorial y deja Publicaciones 100% por API.
- **Contracts:** `RevisionDto` (historial; Accion/Estados como int), `ResolucionRequest` (Motivo + UrlDetalle para aprobar/rechazar).
- **API:** **`AprobacionesController`** (`api/aprobaciones`, `[Authorize(Roles="Administrador,Coordinador")]`): `GET /` (bandeja, alcance por compañía), `POST /{id}/aprobar`, `POST /{id}/rechazar` (cuerpo `ResolucionRequest`). Además, en **`PublicacionesController`** se agregaron `GET /{id}/historial` y `POST /{id}/enviar-aprobacion` (PanelGestion, incluye Tutor; auth resource-based). Reutilizan `IFlujoEditorialService` (registrado en `Program.cs`). El **correo al autor** lo envía el servicio con la `UrlDetalle` que arma el MVC; es **best-effort** (try/catch + `ILogger` en `FlujoEditorialService.NotificarAutorAsync` — un token de Gmail caído ya no tumba aprobar/rechazar).
- **MVC (BFF):** `AprobacionApiService` (bandeja/aprobar/rechazar) + se extendió `PublicacionApiService` (`ObtenerHistorialAsync`, `EnviarAprobacionAsync`). El **`AprobacionesController` del MVC** hizo flip a `IAprobacionApiService`; el **`PublicacionesController` del MVC dejó de ser híbrido**: Details y EnviarAprobacion ahora van por la API → se quitaron `IPublicacionService`/`IFlujoEditorialService`/`IAuthorizationService` de ese controlador.
- **Aditivo:** `IFlujoEditorialService` **sigue registrado** en el MVC porque el `DashboardController` usa `ContarPendientesAsync` (métrica). Las vistas NO cambian.
- **Gotcha de prueba:** `RevisionPublicacion.RevisorId` es FK a `AspNetUsers`; al probar con un JWT de usuario inexistente, insertar la revisión da 500 (FK). Con un usuario real funciona (200). No es un bug del código.
- **✅ Validado e2e** (por MVC): ciclo enviar→bandeja→rechazar (motivo, +revisión)→ver historial→reenviar→aprobar→Publicado; autorización (coordinador de otra compañía 403, tutor 403, sin token 401; coordinador real de la compañía 200 con revisor correcto).

---

## 6. Funcionalidades en desarrollo
**Migración MVC + API (Cambio 16)** — casi completa: Fases 0–8 (andamiaje, Categorías, Niveles, Usuarios, Compañías, Recursos, Publicaciones, Comentarios, Flujo editorial/Aprobaciones) entregadas, compilando y **validadas end-to-end** por el usuario. **Solo falta Auditoría.** No hay otro código parcial pendiente.

---

## 7. Funcionalidades pendientes (Cambios del plan maestro NO ejecutados)
| # | Pendiente | Notas |
|---|---|---|
| 2 | ✅ **Navbar con mega-menú** | **HECHO 22 jun** (#17): `MegaMenuViewComponent` con Niveles (por Grupo) + Categorías → Explorar con filtros. |
| 7 | ✅ **Firma en footer** | **HECHO 22 jun** (#17): "Desarrollado por Ingeniero Alexander Torres H." en footer del portal y del panel. |
| 16 | **Separación MVC + API** | **COMPLETA y validada e2e (20 jun).** Fases 0–9 por API/BFF (Categorías, Niveles, Usuarios, Compañías, Recursos, Publicaciones, Comentarios, Flujo editorial/Aprobaciones **y Auditoría**). Panel admin 100% por API. |

> **Ya ejecutados:** 9 y 10 (Tutor por propietario en Publicaciones y Recursos + edición de recursos), 12 y 13 (borrado lógico Compañías/Categorías), 14 (Dashboard real), 5 (DataTables), 8 (loaders), 6 (sesión única), **11 (Recursos privados: `EsPublico` eliminado)**, **Configuración Institucional + logo SVG + colores**, **modo oscuro** y **antiforgery global**. Detalle en §5.

> **Configuración Institucional:** hoy solo se administran **logo + colores** (las claves de nombre, favicon, contacto, redes y mensajes se **eliminaron** por no tener uso). La estructura clave-valor permite re-agregar configuraciones a futuro sin migración.

---

## 8. Decisiones técnicas importantes (y sus motivos)
1. **2 proyectos (Backend classlib + Frontend MVC)** en vez de proyecto único o 4 capas → equilibrio entre separación y simplicidad para un TCU.
2. **Cookie auth (no JWT)** para la web MVC → idiomático; JWT se reserva para la futura API.
3. **`FallbackPolicy = RequireAuthenticatedUser`** → "privado por defecto"; cualquier endpoint nuevo nace protegido (cubre el requisito de autorización en todos los endpoints).
4. **Archivos fuera del webroot** (`App_Data/recursos`) servidos por controlador (`ContenidoController`, `RecursosController`) → permite autorización real y evita fugas por URL directa. Por eso **`MapStaticAssets().AllowAnonymous()`** (si no, la *FallbackPolicy* rompía el CSS/JS del login).
5. **Multi-tenant por `Compania`** con claims `compania_id` y **policy resource-based `AccesoCompania`** → Admin global; Coordinador/Tutor acotados. Los cambios de compañía/rol **requieren re-login** (viajan en la cookie).
6. **Enums persistidos como `int`** → agregar valores (p. ej. `PendienteAprobacion`, `Rechazado`) **no requiere migración**.
7. **Catálogos sembrados en la migración** `AddCatalogosCategoriaNivel` (editada a mano: crea tablas → siembra → mapea los textos existentes a FK → elimina columnas de texto), evitando pérdida de datos.
8. **Soft-delete por estado** en Usuarios (`Estado`), **Compañías y Categorías** (`Activa`, vía `Desactivar`/`Reactivar`). **No hay eliminación física** en esos módulos (se quitó `Remove` del repo de Compañías). Publicaciones y Recursos sí conservan borrado físico.
9. **Gmail con canal intercambiable**: `CorreoGmailService` si hay credenciales, si no `CorreoDesarrolloService` (escribe el correo en el log). `Program.cs` registra uno u otro al arrancar y loguea **"Canal de correo activo"**.
10. **`ApplicationName` del GmailService debe ser ASCII** ("ElNinoYLaBola") → la "ñ" rompía el header `User-Agent` (FormatException).
11. **Carga explícita de User Secrets por Id** en `Program.cs` (`AddUserSecrets("1fa63cb1-…")`) + secretos también en `appsettings.Development.json` → porque Visual Studio compilaba un csproj en memoria sin el `UserSecretsId` y caía en modo desarrollo.
12. **Imagen + PDF de publicaciones reutilizan `IAlmacenArchivos`** (infra), **sin tocar el módulo Recursos**; columnas nuevas nullable para compatibilidad.
13. **Registro solo crea Lector** (rol forzado en servidor); la invitación del Admin se mantiene para Tutor/Coordinador/Admin.
14. **⚠️ REVERTIDA el 20 jun (ver "Cambios 20 jun" #7).** ~~Permisos del Tutor por PROPIEDAD, desacoplados de la compañía actual~~. **Regla vigente ahora:** modificar/ver publicaciones y recursos **exige la compañía ACTUAL** del contenido — Coordinador por compañía; **Tutor por compañía actual Y propiedad** (`AutorId`/`SubidoPorId`); Admin global. Si el Tutor pierde la compañía, **deja de acceder** a ese contenido (el `CompaniaId` se conserva inmutable en datos, pero el acceso depende de la membresía vigente). El alcance del listado del Tutor pasó a `(CompaniaIds, UsuarioId)`. Implementado en `ManejadorAccesoCompania` + réplicas de `API/PublicacionesController` y `API/RecursosController`.
15. **DataTables en cliente para los 7 listados** (decisión del usuario): los listados que paginaban en servidor se pasaron a carga completa (`pageSize = int.MaxValue`) para que la búsqueda en vivo cubra todo el conjunto. Auditoría también es cliente (anotado: si la bitácora crece mucho, migrar a *server-side processing*).
16. **Loader global desacoplado** (un solo `loader.js` sin jQuery, listeners delegados en `document`): cubre navegación y envío de formularios; se carga en ambos layouts. Las descargas se excluyen por ruta (`/Recursos/Descargar`, `/contenido/pdf|portada`) para que el overlay no quede pegado.
17. **Sesión única con SecurityStamp** (ASP.NET Identity, sin librerías externas): rotar el sello en cada login + `ValidationInterval = 0` invalida la sesión previa en su siguiente petición. Costo: una consulta por request autenticado (aceptable a escala TCU; relajable subiendo el intervalo).
18. **Configuración Institucional clave-valor** (1 tabla `Clave/Valor/Tipo/Grupo/…`): agregar nuevas opciones (favicon, contacto, redes…) **no requiere migración**; escalable. Caché en memoria para no consultar la BD en cada página.
19. **Logo SVG en BD (no solo archivo físico)**: se inyecta como `<symbol id="logo">` en `_LogoDefs`, de modo que **todo `<use href="#logo">` se actualiza solo**. Se sanea el SVG por XSS (inline). Fallback al logo por defecto si no hay carga.
20. **Tema (colores) por variables CSS inyectadas desde BD** + **modo oscuro nativo de Bootstrap 5.3** (`data-bs-theme`): los colores de marca persisten en ambos temas; las superficies cambian con `[data-bs-theme=dark]`. Preferencia de tema en `localStorage` (por navegador, no por usuario en BD).
21. **Antiforgery global** (`AutoValidateAntiforgeryTokenAttribute` en MVC): garantía estructural anti-CSRF en todo método mutante; no depende de recordar `[ValidateAntiForgeryToken]` por acción.
22. **`CompaniaId` inmutable al editar** publicaciones/recursos: `ActualizarAsync` **no** cambia la compañía (se fija al crear). Garantiza la integridad histórica **sin confiar en la UI** (la compañía se muestra solo lectura en edición; aunque se fuerce por POST, el servicio la ignora).
23. **Asociación de recursos validada server-side** (`PublicacionAsociableAsync`): el Tutor solo asocia a publicaciones propias **y** de su compañía actual; el desplegable se filtra igual. No se confía en la UI.
24. **Búsqueda en vivo en Explorar por partial** (`Explorar/Buscar` → `_ResultadosExplorar`): se eligió render server-side + `fetch`/swap (lo más eficiente en Razor) en vez de JSON + plantillas en cliente; reutiliza la card existente y la paginación va por AJAX.
25. **Configuración Institucional reducida a logo + colores:** se quitaron las claves sin uso (nombre/favicon/contacto/redes/mensaje); el nombre vuelve a constante y el `DbSeeder` limpia claves obsoletas.

**Decisiones de la migración MVC + API (Cambio 16, aprobadas D1–D5):**
26. **D1 nombre `ProyectoTCU.API`** y **D2 proyecto `ProyectoTCU.Contracts`** (DTOs/Requests/Responses/Enums + `JwtOptions` compartidos MVC↔API).
27. **D3 JWT emitido por el MVC** con clave compartida (no hay endpoint `/auth/token`). El MVC es **BFF**: el navegador usa cookie; el MVC acuña un JWT corto del usuario y llama a la API; la API solo **valida**. Esto preserva antiforgery, cookie y **sesión única** en el MVC.
28. **D4 OpenAPI nativo de .NET 10** (`Microsoft.AspNetCore.OpenApi`), sin Swashbuckle.
29. **Migración incremental por módulo y aditiva:** la API **reutiliza los servicios de dominio** del Backend (no se reescribe la lógica); solo se agrega la capa REST + DTOs. El MVC cambia un controlador a la vez (hoy solo Categorías); los demás siguen con el Backend directo. **Mapeo DTO↔vista en el controlador MVC para no tocar vistas/ViewModels.**
30. **Mapeo de claims JWT explícito:** el MVC emite con `OutboundClaimTypeMap` limpio (escribe `NameIdentifier`/`Role`/`compania_id`/`nombre_completo` verbatim) y la API valida con `MapInboundClaims=false` + `NameClaimType=NameIdentifier` + `RoleClaimType=Role`. Así `[Authorize(Roles=…)]` y `IUsuarioActual` funcionan igual que en la cookie. **✅ Confirmado en la validación e2e.**

---

## 9. Reglas de negocio implementadas
- Alta de cuentas Tutor/Coordinador/Admin **solo por el Administrador** (invitación + correo). **Auto-registro solo crea Lector** y queda **PendienteAprobacion** hasta que el Admin lo apruebe.
- **Token de invitación**: hasheado (SHA-256), un solo uso, **expira a los 15 días**, emitir uno nuevo revoca los anteriores.
- **Contraseñas**: 8+ con mayúscula/minúscula/dígito/símbolo; **no se puede reutilizar ninguna de las últimas 3**; bloqueo tras 5 intentos por 15 min.
- **Login bloqueado** para estados no activos (PendienteActivacion, Inactivo, PendienteAprobacion, Rechazado), cada uno con mensaje específico.
- **Acceso por rol al contenido de gestión (Opción A — regla vigente):** Admin global; **Coordinador** por compañía actual; **Tutor por PROPIEDAD Y COMPAÑÍA ACTUAL** — ve/edita/elimina/gestiona las publicaciones que creó (`AutorId`) y los recursos que subió (`SubidoPorId`) **solo mientras siga perteneciendo a la compañía del contenido**. Si deja de pertenecer a esa compañía **pierde el acceso aunque sea el creador** (el `CompaniaId` del contenido permanece inmutable en los datos, pero el acceso depende de la membresía vigente).
- **Compañía del contenido inmutable:** la compañía de una publicación/recurso se fija al crear y **no cambia al editar** (se conserva el historial; el cambio de compañía del usuario no mueve su contenido).
- **Asociación de recursos:** un Tutor solo asocia recursos a publicaciones **propias y de su compañía actual** (validado en backend, no solo en la UI).
- **Recursos privados:** **todos** los recursos exigen autenticación para descargarse (ya no existe `EsPublico`/"descarga pública"); la descarga pasa siempre por controlador autorizado.
- **Configuración Institucional:** solo el Administrador la edita. El logo solo acepta `.svg` (validado y saneado); los colores deben ser hex `#RRGGBB`.
- **Borrado lógico**: Compañías y Categorías no se eliminan físicamente; se marcan Inactivas (Desactivar/Reactivar). Las inactivas desaparecen de los desplegables y del portal, pero siguen en el panel. **Al desactivar una Categoría, sus publicaciones dejan de verse en todo el portal público** (Explorar, destacadas/recientes del home, relacionadas y el detalle por slug → 404); las publicaciones sin categoría asignada (`CategoriaId` null, registros legados) siguen visibles. Reactivar la categoría las vuelve a mostrar.
- **Sesión única**: un usuario mantiene **una sola sesión activa**; iniciar sesión en otro dispositivo cierra la anterior.
- **Flujo editorial**: Borrador→(enviar)→Pendiente→(aprobar)→Publicado / (rechazar, motivo obligatorio)→Rechazado→(reeditar)→Borrador. Solo el Admin fija el estado directamente; los demás roles pasan por el flujo.
- **Comentarios**: solo sobre publicaciones **Publicadas**; visibles solo si `Estado=Visible`; moderación acotada por compañía.
- **Portal**: solo contenido en estado **Publicado** es visible; el detalle por slug incrementa lecturas.
- **Archivos**: PDF validado por firma `%PDF-` (10 MB máx); imagen jpg/png/webp/gif (4 MB máx). Reemplazar borra el anterior.

---

## 10. Modelos, entidades y relaciones
**Identity:** `ApplicationUser` (NombreCompleto, **Estado**:EstadoCuenta, FechaCreacion, FechaActivacion, UltimoAcceso) · `ApplicationRole` (Descripcion).

**Dominio:**
- `Compania` (Nombre, Codigo único, **Activa**) — N:N con usuarios vía `UsuarioCompania` (PK compuesta UsuarioId+CompaniaId).
- `Categoria` (Nombre único, Icono, Color, **Activa**).
- `GrupoAcademico` (Primaria/Secundaria/Universidad/Idiomas) → 1:N `NivelAcademico` (Nombre, Orden, **Activo**).
- `Publicacion` (Titulo, **Slug único**, Resumen, Contenido, **Estado**:EstadoPublicacion, Destacada, Lecturas, FK **CategoriaId/NivelAcademicoId/CompaniaId/AutorId**, fechas, **PortadaArchivo/PdfArchivo/PdfNombreOriginal** nullable).
- `RevisionPublicacion` (PublicacionId, RevisorId, Accion, EstadoAnterior/Nuevo, Motivo, Fecha) — historial editorial.
- `Recurso` (Nombre, NombreArchivo, RutaArchivo, TipoMime, TamanoBytes, FK Categoria/Nivel/Compania/Publicacion/SubidoPor, Activo — **sin `EsPublico`**) · `Descarga` (RecursoId, UsuarioId?, Fecha, IP).
- `Comentario` (PublicacionId, UsuarioId, Contenido, **Estado**:EstadoComentario, ModeradoPorId, fechas).
- `RegistroAuditoria` (Fecha, UsuarioId, UsuarioNombre, Accion, Entidad, EntidadId, Detalle, IP).
- `InvitacionActivacion` (UsuarioId, **TokenHash**, FechaEmision/Expiracion/Uso, **Estado**:EstadoInvitacion, EmitidaPorId).
- `HistorialContrasena` (UsuarioId, PasswordHash, FechaCambio).
- `ConfiguracionInstitucional` (**Clave única**, Valor `nvarchar(max)`, **Tipo**:TipoConfiguracion, Grupo, Etiqueta, Descripcion, Orden, FechaActualizacion, ActualizadoPorId→AspNetUsers) — clave-valor para la configuración del sistema.

**Enums:** `EstadoCuenta`{PendienteActivacion=0,Activo=1,Inactivo=2,PendienteAprobacion=3,Rechazado=4} · `EstadoPublicacion`{Borrador,Pendiente,Publicado,Rechazado,Archivado} · `EstadoInvitacion`{Pendiente,Usada,Expirada,Revocada} · `AccionRevision`{Enviada,Aprobada,Rechazada} · `EstadoComentario`{Visible,Oculto} · `TipoConfiguracion`{Texto,TextoLargo,Color,Svg,Imagen,Email,Telefono,Url,Json,Booleano}.

**Migraciones aplicadas (en orden):** `InitialIdentity` → `AddPublicaciones` → `AddCompaniasYAuditoria` → `AddInvitacionesYHistorial` → `AddCatalogosCategoriaNivel` (editada a mano) → `AddRevisionesPublicacion` → `AddRecursos` → `AddComentarios` → `AddPublicacionArchivos` → **`AddConfiguracionInstitucional`** (crea la tabla de config **y** dropea la columna+índice `EsPublico` de `Recursos`) → **`AddBorradoLogicoPublicaciones`** (20 jun: `Publicacion` += `Eliminada` bit, `FechaEliminacion`, `EliminadaPorId` FK `NoAction` + índices) → **`AddBorradoLogicoRecursos`** (20 jun: `Recurso` += `FechaEliminacion`, `EliminadoPorId` FK `NoAction` + índice en `Activo`; `Activo` ya existía).

> **Filtros globales de consulta (EF Core 10, agregados el 20 jun):** `Publicacion` tiene **dos filtros con nombre** — `Publicacion_SoftDelete` (`!Eliminada`) y `Publicacion_CompaniaActiva` (`Compania == null || Compania.Activa`). `Recurso` tiene uno simple (`Activo`). El Admin usa `IgnoreQueryFilters(...)` para ver las papeleras (en Publicaciones ignora **solo** el de soft-delete). `ApplicationDbContext.OnConfiguring` suprime `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`. Las constantes de las claves viven en `ApplicationDbContext` (`FiltroSoftDelete`, `FiltroCompaniaActiva`).

> Los Cambios 9, 10, 12, 13, 14, 5, 8 y 6 no agregaron migraciones (lógica/UI/configuración). El último lote sí agregó **una** migración (`AddConfiguracionInstitucional`). El modo oscuro, los colores y el logo no tocan esquema más allá de la tabla de config.

---

## 11. Endpoints existentes y su propósito
**Públicos / autenticados (raíz):**
| Endpoint | Auth | Propósito |
|---|---|---|
| `Home/Index` | Auth | Portal (destacadas/recientes/categorías) |
| `Home/Error` | **Anónimo** | Página de error |
| `Account/Login` (GET/POST) | **Anónimo** | Inicio de sesión de **lectores** (sigue funcionando para todos) |
| `Account/LoginAdmin` (GET/POST) | **Anónimo** | Inicio de sesión **administrativo** (solo Admin/Coordinador/Tutor; rechaza Lectores). 21 jun |
| `Account/Registro` (GET/POST) | **Anónimo** | Auto-registro de Lector |
| `Account/Activar` (GET/POST) | **Anónimo** | Activar cuenta (token de invitación) |
| `Account/Restablecer` (GET/POST) | **Anónimo** | Restablecer contraseña con token de recuperación (enlace generado por el Admin). 21 jun |
| `Account/Logout` (POST) | Auth | Cerrar sesión |
| `Account/CambiarContrasena` (GET/POST) | Auth | Cambiar contraseña (historial 3) |
| `Account/MiCuenta` | Auth | Perfil + mis comentarios/descargas |
| `Account/AccessDenied` | **Anónimo** | Acceso denegado |
| `Explorar/Index` | Auth | Listado con filtros (categoría/nivel/búsqueda) |
| `Explorar/Buscar` | Auth | Grilla de resultados (partial) para la **búsqueda en vivo** (AJAX) |
| `Explorar/Detalle` (`/publicacion/{slug}`) | Auth | Detalle de publicación + comentarios |
| `Explorar/Comentar` (POST) | Auth | Publicar comentario |
| `Recursos/Index`, `Recursos/Descargar/{id}` | Auth | Catálogo y descarga de recursos |
| `contenido/portada/{id}`, `contenido/pdf/{id}` | Auth | Imagen/PDF de publicaciones (Publicada→todos; borrador→gestión, y el Tutor solo de las propias) |

**Área Admin** (todas requieren rol/policy):
| Controlador | Autorización | Acciones |
|---|---|---|
| `Dashboard` | Administrador | Index (métricas), EnConstruccion |
| `Usuarios` | Administrador | Index, Create, Edit, Desactivar, Reactivar, ReenviarInvitacion, **Aprobar, Rechazar** |
| `Companias` | Administrador | Index, Create, Edit, **Desactivar, Reactivar**, Miembros, AsignarUsuario, QuitarUsuario |
| `Categorias` | Administrador | Index, Create, Edit, **Desactivar, Reactivar** |
| `Niveles` | Administrador | Index, Create, Edit, Delete |
| `Auditoria` | Administrador | Index (**DataTables en cliente**) |
| `Publicaciones` | Policy `PanelGestion` (Admin/Coord/Tutor) | Index (alcance por rol: Tutor→propias), Details, Create, Edit, Delete, EnviarAprobacion |
| `Recursos` | Policy `PanelGestion` | Index (alcance por rol: Tutor→propios), Create, **Edit**, Delete |
| `Aprobaciones` | Administrador,Coordinador | Index, Aprobar, Rechazar |
| `Comentarios` | Administrador,Coordinador | Index, Ocultar, Mostrar |
| `Configuracion` | Administrador | Index, SubirLogo, GuardarColores |

> **Antiforgery global:** `AutoValidateAntiforgeryTokenAttribute` valida todo POST/PUT/DELETE/PATCH automáticamente (además de los `[ValidateAntiForgeryToken]` por acción).

**`ProyectoTCU.API`** (REST, **JWT bearer**; el MVC la consume como BFF):
| Endpoint | Auth | Propósito |
|---|---|---|
| `GET /health` | **Anónimo** | Salud (andamiaje Fase 0; temporal) |
| `GET /openapi/v1.json` | Development | Documento OpenAPI nativo |
| `GET /api/categorias` | JWT Rol Administrador | Listar (DTO) |
| `GET /api/categorias/{id}` | JWT Rol Administrador | Obtener |
| `POST /api/categorias` | JWT Rol Administrador | Crear |
| `PUT /api/categorias/{id}` | JWT Rol Administrador | Actualizar |
| `POST /api/categorias/{id}/desactivar` · `/reactivar` | JWT Rol Administrador | Borrado lógico |
| `GET /api/niveles/grupos` | JWT Rol Administrador | Grupos con sus niveles (listado agrupado + desplegable) |
| `GET /api/niveles/{id}` | JWT Rol Administrador | Obtener nivel |
| `POST /api/niveles` | JWT Rol Administrador | Crear |
| `PUT /api/niveles/{id}` | JWT Rol Administrador | Actualizar |
| `DELETE /api/niveles/{id}` | JWT Rol Administrador | Eliminar (físico; guard si hay publicaciones) |
| `GET /api/usuarios` | JWT Rol Administrador | Listar usuarios (DTO) |
| `GET /api/usuarios/{id}` | JWT Rol Administrador | Obtener (para edición) |
| `POST /api/usuarios` | JWT Rol Administrador | Crear (sin contraseña) → devuelve token de invitación |
| `PUT /api/usuarios/{id}` | JWT Rol Administrador | Actualizar nombre/rol/compañías |
| `POST /api/usuarios/{id}/desactivar` · `/reactivar` | JWT Rol Administrador | Soft-delete (estado) + rota SecurityStamp al desactivar |
| `POST /api/usuarios/{id}/aprobar` · `/rechazar` | JWT Rol Administrador | Aprobar/Rechazar auto-registro (aprobar envía correo) |
| `POST /api/usuarios/{id}/reenviar-invitacion` | JWT Rol Administrador | Reemite token (devuelve token para el correo del MVC) |
| `POST /api/usuarios/{id}/enviar-recuperacion` | JWT Rol Administrador | Genera token de recuperación (reusa invitación) + audita; devuelve token para el correo del MVC. 21 jun |
| `GET /api/companias` · `GET /api/companias/{id}` | JWT Rol Administrador | Listar (con conteo de miembros) / Obtener |
| `POST /api/companias` · `PUT /api/companias/{id}` | JWT Rol Administrador | Crear / Actualizar (código único) |
| `POST /api/companias/{id}/desactivar` · `/reactivar` | JWT Rol Administrador | Borrado lógico |
| `GET /api/companias/{id}/miembros` | JWT Rol Administrador | Composite: compañía + miembros + usuarios disponibles |
| `POST /api/companias/{id}/miembros` (body: usuarioId) | JWT Rol Administrador | Asignar usuario |
| `DELETE /api/companias/{id}/miembros/{usuarioId}` | JWT Rol Administrador | Quitar usuario |
| `GET /api/recursos` · `GET /api/recursos/{id}` | JWT PanelGestion + resource-based | Listar (alcance por rol) / Obtener (403 si no autorizado) |
| `POST /api/recursos` (multipart) | JWT PanelGestion | Subir (metadatos + PDF; valida compañía propia + firma %PDF-) |
| `PUT /api/recursos/{id}` (multipart) | JWT PanelGestion + resource-based | Actualizar metadatos (+ reemplazo opcional de PDF) |
| `DELETE /api/recursos/{id}` | JWT PanelGestion + resource-based | Eliminar (borra fila + archivo del disco compartido) |
| `GET /api/publicaciones` · `GET /api/publicaciones/{id}` | JWT PanelGestion + resource-based | Listar (alcance por rol) / Obtener (403 si no autorizado) |
| `POST /api/publicaciones` (multipart) | JWT PanelGestion | Crear (metadatos + portada/PDF; fija AutorId del JWT; slug; no-admin→Borrador) |
| `PUT /api/publicaciones/{id}` (multipart) | JWT PanelGestion + resource-based | Actualizar (+ reemplazo/quita de portada/PDF; estado conservado para no-admin) |
| `DELETE /api/publicaciones/{id}` | JWT PanelGestion + resource-based | Eliminar (borra fila + portada/PDF del disco compartido) |
| `GET /api/comentarios` | JWT Admin/Coordinador | Listar para moderación (alcance por compañía) |
| `POST /api/comentarios/{id}/ocultar` · `/mostrar` | JWT Admin/Coordinador + resource-based | Moderar (auth por compañía de la publicación) |
| `GET /api/publicaciones/{id}/historial` | JWT PanelGestion + resource-based | Historial editorial (para el detalle) |
| `POST /api/publicaciones/{id}/enviar-aprobacion` | JWT PanelGestion + resource-based | Borrador/Rechazado → Pendiente |
| `GET /api/aprobaciones` | JWT Admin/Coordinador | Bandeja de pendientes (alcance por compañía) |
| `POST /api/aprobaciones/{id}/aprobar` · `/rechazar` | JWT Admin/Coordinador + resource-based | Aprobar/Rechazar (correo al autor, best-effort; rechazar exige motivo) |

> El MVC sigue exponiendo `Admin/{Categorias,Niveles,Usuarios,Companias,Recursos,Publicaciones,Comentarios,Aprobaciones}` (vistas); sus controladores ahora **consumen** las respectivas APIs. **Publicaciones ya NO es híbrido** (Details/EnviarAprobacion van por la API). Siguen por Backend: el **comentar** y el portal público, el **auto-registro/activación**, la **descarga/servido de archivos** (Recursos público, `ContenidoController`) y **Auditoría**.

---

## 12. Autenticación, autorización y seguridad
- **Autenticación (MVC):** ASP.NET Identity + **cookie** (expira 8h, sliding). Login/Logout en `AccountController`. Bloqueo por intentos (5/15min). `RequireUniqueEmail`.
- **Autenticación (API):** **JWT bearer** (la API solo valida). El MVC actúa de **BFF**: acuña un JWT corto del usuario de la cookie (`EmisorJwt`) y lo adjunta a cada llamada (`JwtBearerDelegatingHandler`). Clave/Issuer/Audience compartidos (`Jwt` en config; **mover la clave a User Secrets**). El navegador nunca ve el JWT.
- **Sesión única:** el `SecurityStampValidator` revalida el sello en cada petición (`ValidationInterval = TimeSpan.Zero`); el login rota el sello (`UpdateSecurityStampAsync`) y reemite la cookie, así la sesión del dispositivo anterior cae en su siguiente request. (La API usa JWT de vida corta emitidos por la sesión del MVC, así que la invalidación sigue gobernada por la cookie del MVC.)
- **Claims:** `FabricaClaimsCompania` agrega `compania_id` (uno por compañía) y `nombre_completo` al iniciar sesión.
- **Autorización:**
  - **FallbackPolicy** = `RequireAuthenticatedUser` (privado por defecto).
  - **Policies:** `PanelGestion` (roles Admin/Coordinador/Tutor) y `AccesoCompania` (handler **resource-based** `ManejadorAccesoCompania`, Opción A): Admin siempre; **todo no-admin exige la compañía ACTUAL del contenido** (claim `compania_id`); **el Tutor (no Coordinador) además debe ser el propietario** (`AutorId`/`SubidoPorId`); **Coordinador y la asignación de compañía (`int`): por `compania_id`** del recurso; recurso sin compañía/propietario → solo Admin.
  - Áreas con `[Authorize(Roles=…)]` o `[Authorize(Policy=…)]`.
  - **`[AllowAnonymous]`** únicamente en: Login, Registro, Activar, AccessDenied, Home/Error, y **estáticos** (`MapStaticAssets().AllowAnonymous()`).
- **Antiforgery** en todos los POST (`[ValidateAntiForgeryToken]`) **+ filtro global** `AutoValidateAntiforgeryTokenAttribute` (defensa en profundidad CSRF).
- **Logo SVG saneado** antes de inyectarse inline (se quitan `<script>`, `on*`, `javascript:`); solo el Administrador lo sube.
- **Validador de contraseña** personalizado (historial últimas 3) enchufado a Identity.
- **Sin open redirect** (login valida `Url.IsLocalUrl`).
- **Archivos sensibles fuera del webroot**; descargas siempre por controlador autorizado.
- **Roles sembrados:** Administrador, Coordinador, Tutor, Lector.

---

## 13. Problemas conocidos / bugs pendientes
1. 🟡 **Secretos de Gmail:** viven en **User Secrets** (prioridad) **y** en `appsettings.Development.json` de Frontend y API. ⚠️ **Se restauraron en `appsettings.Development.json` el 22 jun** porque Visual Studio no carga User Secrets de forma confiable y eso había **tumbado TODOS los correos** (canal caía a "Desarrollo"); ver «Cambios 22 jun (2)». Pendientes del usuario: NO versionar `appsettings.Development.json` en repo público, **regenerar el ClientSecret de Gmail** (quedó expuesto) y usar variables de entorno / gestor de secretos en producción.
   - ✅ **RESUELTO 22 jun (#14):** `borrar-usuario.cmd` ahora limpia `Publicaciones.EliminadaPorId`, `Recursos.EliminadoPorId` y `Comentarios.ModeradoPorId` (FK `NoAction`) en una transacción antes de borrar.
2. 🟡 **Contraseña de admin sembrada** (`Admin123$`): ✅ **mitigado 22 jun (#13)** — ahora es configurable por `Seed:AdminPassword` (User Secrets / variable de entorno); en Development cae al respaldo `Admin123$`, en producción es obligatoria. Definir una fuerte para producción.
3. 🟡 **Refresh token de Gmail caduca/revoca seguido** (síntoma: `invalid_grant: Token has been expired or revoked`) — la pantalla OAuth está en "Testing" (vence a los 7 días) y/o se generó con credenciales del OAuth Playground (revoca a las 24 h). **Solución durable: publicar la app OAuth + usar credenciales propias.** Para renovar: OAuth Playground → *Use your own OAuth credentials* → scope `gmail.send` → `dotnet user-secrets set "Gmail:RefreshToken" "…" --project ProyectoTCU.Frontend`. **⚠️ Gotcha de precedencia (resuelto 18 jun):** `Program.cs` llama `AddUserSecrets()` **después** de cargar appsettings → **User Secrets gana**; tener el token en `appsettings.Development.json` y otro distinto en User Secrets hace que la app use el de User Secrets e ignore el de appsettings. **El token vive en User Secrets** (la API carga los mismos por id). Mitigación de impacto: un fallo de correo **ya no tumba** crear/aprobar usuarios (best-effort con aviso + log; ver Fase 3 en §5).
4. 🟡 **HTTPS solo en producción** (`launchSettings` solo tiene perfil http:5002); falta cookie `Secure`/HTTPS para prod.
5. 🟡 **DataTables y Bootstrap por CDN:** sin internet los listados degradan a tablas simples (sin búsqueda en vivo). Opción: vendorizar en `wwwroot/lib`.
6. 🟡 **Sesión única con `ValidationInterval = 0`** revalida el sello en cada request autenticado (una consulta a BD por petición). Aceptable a escala TCU; relajable a unos segundos/minutos.
7. 🟡 **Logo SVG inline = XSS potencial**: se sanea (script/`on*`/`javascript:`) y solo el Admin sube; riesgo residual bajo. La preferencia de **tema es por navegador** (`localStorage`), no por usuario en BD. **`color-mix`** requiere navegador moderno (si no, cae a los colores base de `site.css`).
8. 🟡 **La página de Error y los layouts consultan `ConfiguracionInstitucional`** (logo y colores) en cada página; mitigado con caché en memoria. Si la BD está caída, las vistas podrían fallar.
9. 🟠 **Acoplamiento operativo:** el admin de **Categorías, Niveles, Usuarios, Compañías, Recursos, Publicaciones, Comentarios y Aprobaciones** (todo el panel salvo Auditoría) ahora exige que `ProyectoTCU.API` (puerto 5100) esté **corriendo** + SQL. Si la API está caída, esas páginas fallan (las demás siguen igual). Reversible: volver a inyectar el servicio de dominio correspondiente en su controlador del MVC. **Nota archivos (Fases 5–6):** la API y el MVC comparten la carpeta física `App_Data/recursos` (la API guarda; el MVC sirve vía descarga / `ContenidoController`). Si se despliegan en máquinas distintas habría que usar storage compartido real (hoy se asume el mismo disco vía ruta relativa `../ProyectoTCU.Frontend/App_Data/recursos`).
10. ✅ **RESUELTO 22 jun (#13):** `Jwt:Key` movida a **User Secrets** (misma clave en API y MVC por `UserSecretsId` compartido); se quitó la `Key` placeholder de ambos `appsettings.json`. Guard de arranque si falta. En producción, inyectarla por variable de entorno / gestor de secretos.
11. ℹ️ **Artefacto de prueba (no bug):** probar POST autenticados con `curl` da **400** por el manejo de antiforgery tras login; en navegador funciona. Para smoke-tests por curl se usa `[IgnoreAntiforgeryToken]` temporal y **se revierte siempre** (verificar 0 ocurrencias antes de cerrar).

> **Resueltos en estas fases:** Tutor por compañía→propietario (9/10), borrado físico en Compañías/Categorías (12/13), Dashboard con métricas en 0 (14), `SecurityStampValidator` sin configurar (6), `EsPublico`/descarga pública en Recursos (11), el **lote de correcciones** (Tutor histórico, asociación, Explorar live, limpieza de config), y **la validación e2e de las Fases 1 (Categorías) y 2 (Niveles) por API/BFF: mapeo de claims/rol del JWT confirmado**.

---

## 14. Archivos modificados recientemente
**Cambio 9 (Tutor en Publicaciones):** `Backend/Common/IUsuarioActual.cs`, `Frontend/Servicios/UsuarioActual.cs`, `Backend/Repositories/{I,}PublicacionRepository.cs`, `Backend/Services/{I,}PublicacionService.cs`, `Frontend/Authorization/ManejadorAccesoCompania.cs`, `Frontend/Areas/Admin/Controllers/PublicacionesController.cs`, `Frontend/Controllers/ContenidoController.cs`.

**Cambio 10 (Tutor en Recursos + edición):** `Backend/Services/RecursoService.cs` (+`RecursoUpdateInput`, `ValidarPdfAsync`), `ManejadorAccesoCompania.cs`, `Frontend/Models/ViewModels/RecursoViewModels.cs`, `Areas/Admin/Controllers/RecursosController.cs`, **`Areas/Admin/Views/Recursos/Edit.cshtml` (nuevo)**, `Recursos/Index.cshtml`.

**Cambios 12/13 (borrado lógico):** `Backend/Services/{I,}CompaniaService.cs`, `Backend/Repositories/{I,}CompaniaRepository.cs` (sin `Remove`/`TienePublicacionesAsync`), `Backend/Services/CategoriaService.cs`, `Areas/Admin/Controllers/{Companias,Categorias}Controller.cs`, `Areas/Admin/Views/{Companias,Categorias}/Index.cshtml`, **`Companias/Delete.cshtml` eliminada**.

**Cambio 14 (Dashboard):** `Backend/Services/ComentarioService.cs` (+`ContarAsync`), `Frontend/Models/ViewModels/AdminDashboardViewModel.cs`, `Areas/Admin/Controllers/DashboardController.cs`, `Areas/Admin/Views/Dashboard/Index.cshtml`.

**Cambio 5 (DataTables):** `Views/Shared/_LayoutPanel.cshtml`, **`Views/Shared/_DataTablesScripts.cshtml` (nuevo)**, los 7 `Areas/Admin/Views/*/Index.cshtml` (Usuarios, Companias, Categorias, Publicaciones, Recursos, Comentarios, Auditoria) y los controladores de Usuarios/Publicaciones/Auditoría (carga completa).

**Cambio 8 (loaders):** **`wwwroot/js/loader.js` y `Views/Shared/_Loader.cshtml` (nuevos)**, `wwwroot/css/site.css`, `Views/Shared/_LayoutPanel.cshtml` y `_LayoutPublico.cshtml`.

**Cambio 6 (sesión única):** `Frontend/Program.cs` (`SecurityStampValidatorOptions`), `Frontend/Controllers/AccountController.cs` (flujo de login).

**Auditoría de endpoints (antiforgery global):** `Frontend/Program.cs` (`AutoValidateAntiforgeryTokenAttribute`).

**Configuración Institucional + logo + colores (Cambios 1/2/3/6):** **nuevos** `Backend/Models/Enums/TipoConfiguracion.cs`, `Backend/Models/Entities/ConfiguracionInstitucional.cs`, `Backend/Services/ConfiguracionInstitucionalService.cs`, `Backend/Data/Migrations/*_AddConfiguracionInstitucional.cs`, `Frontend/Areas/Admin/Controllers/ConfiguracionController.cs`, `Frontend/Models/ViewModels/ConfiguracionViewModels.cs`, `Frontend/Areas/Admin/Views/Configuracion/Index.cshtml`, `Views/Shared/_TemaInstitucional.cshtml`, `Views/Shared/_ThemeToggle.cshtml`, `wwwroot/js/theme.js`. **Modificados:** `Backend/Data/ApplicationDbContext.cs`, `Backend/Data/DbSeeder.cs`, `Frontend/Program.cs` (DI + MemoryCache), `Views/Shared/_LogoDefs.cshtml`, `_LayoutPublico.cshtml`, `_LayoutPanel.cshtml`, `_SidebarAdmin.cshtml`, `wwwroot/css/site.css` (modo oscuro).

**Recursos privados (Cambio 4):** `Backend/Models/Entities/Recurso.cs`, `Backend/Data/ApplicationDbContext.cs`, `Backend/Services/RecursoService.cs`, `Frontend/Models/ViewModels/RecursoViewModels.cs`, admin `RecursosController.cs` + `Recursos/{Create,Edit,Index}.cshtml`, público `RecursosController.cs` + `Views/Recursos/Index.cshtml`, `Views/Explorar/Detalle.cshtml`.

**Lote de correcciones (Tutor histórico, asociación, Explorar live, config):**
- **Tutor/historial:** `Frontend/Authorization/ManejadorAccesoCompania.cs` (acceso por propiedad), `Backend/Services/PublicacionService.cs` y `Backend/Services/RecursoService.cs` (`CompaniaId` inmutable en `ActualizarAsync`), `Frontend/Areas/Admin/Controllers/PublicacionesController.cs` y `RecursosController.cs` (Edit sin validar compañía; `CompaniaNombre`), `Models/ViewModels/{PublicacionFormViewModel,RecursoViewModels}.cs` (`CompaniaNombre`), `Areas/Admin/Views/Publicaciones/_Formulario.cshtml` y `Recursos/Edit.cshtml` (compañía solo lectura).
- **Asociación:** `RecursosController.cs` (`PublicacionAsociableAsync` + desplegable filtrado, validado en Create/Edit).
- **Explorar live search:** `Frontend/Controllers/ExplorarController.cs` (acción `Buscar`), **`Views/Explorar/_ResultadosExplorar.cshtml` (nuevo)**, `Views/Explorar/Index.cshtml`.
- **Config reducida + favicon eliminado:** `Backend/Services/ConfiguracionInstitucionalService.cs` (claves/predeterminados/tema), `Backend/Data/DbSeeder.cs` (limpieza de obsoletas), `Frontend/Areas/Admin/Controllers/ConfiguracionController.cs` (sin `GuardarGenerales`), `Models/ViewModels/ConfiguracionViewModels.cs`, `Areas/Admin/Views/Configuracion/Index.cshtml`, `Views/Shared/_SidebarAdmin.cshtml` (nombre constante).

**Migración MVC + API — Fase 0 (andamiaje):** **nuevos** `ProyectoTCU.Contracts/{ProyectoTCU.Contracts.csproj, Configuracion/JwtOptions.cs}`, `ProyectoTCU.API/{ProyectoTCU.API.csproj, Program.cs, appsettings(.Development).json, Properties/launchSettings.json}`. **Modificados** `ProyectoTCU.slnx` (integra Contracts + API), `ProyectoTCU.Frontend.csproj` (ref → Contracts).

**Migración MVC + API — Fase 1 (Categorías):** **nuevos** `Contracts/{Dtos/CategoriaDto.cs, Requests/CategoriaRequest.cs}`, `API/{Servicios/UsuarioActualApi.cs, Controllers/CategoriasController.cs}`, `Frontend/{Servicios/Api/EmisorJwt.cs, Servicios/Api/JwtBearerDelegatingHandler.cs, ConsumoServices/CategoriaApiService.cs}`. **Modificados** `API/{Program.cs, appsettings.json}`, `Frontend/{Program.cs, appsettings.json, ProyectoTCU.Frontend.csproj}`, `Frontend/Areas/Admin/Controllers/CategoriasController.cs` (**flip a `ICategoriaApiService`**).

**Migración MVC + API — Fase 2 (Niveles):** **nuevos** `Contracts/{Dtos/NivelAcademicoDto.cs, Dtos/GrupoAcademicoDto.cs, Requests/NivelAcademicoRequest.cs}`, `API/Controllers/NivelesController.cs`, `Frontend/ConsumoServices/NivelApiService.cs`. **Modificados** `API/Program.cs` (DI `INivelAcademicoService`), `Frontend/Program.cs` (HttpClient `INivelApiService`), `Frontend/Areas/Admin/Controllers/NivelesController.cs` (**flip a `INivelApiService`**). Sin cambios en vistas/ViewModels. **No hubo migración** (catálogo existente).

**Migración MVC + API — Fase 3 (Usuarios):** **nuevos** `Contracts/{Dtos/UsuarioDto.cs, Requests/UsuarioRequest.cs, Responses/InvitacionResponse.cs}`, `API/Controllers/UsuariosController.cs`, `Frontend/ConsumoServices/UsuarioApiService.cs`. **Modificados** `API/Program.cs` (User Secrets + `AddIdentityCore` + correo + `IInvitacionService` + `IUsuarioAdminService` + log de canal), `Frontend/Program.cs` (HttpClient `IUsuarioApiService`), `Frontend/Areas/Admin/Controllers/UsuariosController.cs` (**flip a `IUsuarioApiService`** + envío de invitación best-effort + `ILogger`), `Backend/Services/UsuarioAdminService.cs` (correo de aprobación best-effort con try/catch + `ILogger`). Sin cambios en vistas/ViewModels. **No hubo migración.**

**Migración MVC + API — Fase 4 (Compañías):** **nuevos** `Contracts/{Dtos/CompaniaDto.cs, Dtos/CompaniaMiembrosDto.cs, Requests/CompaniaRequest.cs}`, `API/Controllers/CompaniasController.cs`, `Frontend/ConsumoServices/CompaniaApiService.cs`. **Modificados** `API/Program.cs` (DI `ICompaniaRepository` + `ICompaniaService` + using Repositories), `Frontend/Program.cs` (HttpClient `ICompaniaApiService`), `Frontend/Areas/Admin/Controllers/CompaniasController.cs` (**flip a `ICompaniaApiService`**). Sin cambios en vistas/ViewModels. **No hubo migración.**

**Migración MVC + API — Fase 5 (Recursos):** **nuevos** `Contracts/{Dtos/RecursoDto.cs, Requests/RecursoRequest.cs}`, `API/Controllers/RecursosController.cs` (+ `RecursoFormApi` para el multipart + réplica de la autorización resource-based), `Frontend/ConsumoServices/RecursoApiService.cs` (multipart + `EstadoRecurso`/`RecursoResultado`). **Modificados** `API/Program.cs` (DI `OpcionesAlmacenamiento` con RutaBase compartida + `IAlmacenArchivos` + `IRecursoService`), `Frontend/Program.cs` (HttpClient `IRecursoApiService`), `Frontend/Areas/Admin/Controllers/RecursosController.cs` (**flip a `IRecursoApiService`**; conserva desplegables + `PublicacionAsociableAsync`). Sin cambios en vistas/ViewModels. La descarga/listado público (`Frontend/Controllers/RecursosController.cs`) **no se tocó**. **No hubo migración.**

**Migración MVC + API — Fase 6 (Publicaciones):** **nuevos** `Contracts/{Dtos/PublicacionDto.cs, Requests/PublicacionRequest.cs}`, `API/Controllers/PublicacionesController.cs` (+ `PublicacionFormApi` multipart + réplica auth resource-based + fija AutorId/estado por rol), `Frontend/ConsumoServices/PublicacionApiService.cs` (multipart portada+PDF + `EstadoPublicacionApi`/`PublicacionResultado`). **Modificados** `API/Program.cs` (DI `IPublicacionRepository` + `IPublicacionService`; el almacén ya estaba), `Frontend/Program.cs` (HttpClient `IPublicacionApiService`), `Frontend/Areas/Admin/Controllers/PublicacionesController.cs` (**híbrido: Index/Create/Edit/Delete por API; Details/EnviarAprobacion siguen Backend**; conserva `ValidarArchivos` + desplegables). Sin cambios en vistas/ViewModels. `ContenidoController` (sirve portada/PDF) **no se tocó**. **No hubo migración.**

**Migración MVC + API — Fase 7 (Comentarios):** **nuevos** `Contracts/Dtos/ComentarioDto.cs`, `API/Controllers/ComentariosController.cs` (réplica auth resource-based sobre la publicación del comentario), `Frontend/ConsumoServices/ComentarioApiService.cs` (`EstadoComentarioApi`/`ComentarioResultado`). **Modificados** `API/Program.cs` (DI `IComentarioService`), `Frontend/Program.cs` (HttpClient `IComentarioApiService`), `Frontend/Areas/Admin/Controllers/ComentariosController.cs` (**flip a `IComentarioApiService`**). Sin cambios en vistas/ViewModels. El comentar del portal (`ExplorarController`) **no se tocó**. **No hubo migración.**

**Migración MVC + API — Fase 8 (Flujo editorial / Aprobaciones):** **nuevos** `Contracts/{Dtos/RevisionDto.cs, Requests/ResolucionRequest.cs}`, `API/Controllers/AprobacionesController.cs`, `Frontend/ConsumoServices/AprobacionApiService.cs` (`EstadoAprobacionApi`/`AprobacionResultado`). **Modificados** `Backend/Services/FlujoEditorialService.cs` (correo best-effort: try/catch + `ILogger` en `NotificarAutorAsync`), `API/Controllers/PublicacionesController.cs` (+`IFlujoEditorialService`, endpoints `/historial` y `/enviar-aprobacion`, `FechaCreacion` en el Map), `Contracts/Dtos/PublicacionDto.cs` (+`FechaCreacion`), `API/Program.cs` (DI `IFlujoEditorialService`), `Frontend/ConsumoServices/PublicacionApiService.cs` (+`ObtenerHistorialAsync`/`EnviarAprobacionAsync`), `Frontend/Program.cs` (HttpClient `IAprobacionApiService`), `Frontend/Areas/Admin/Controllers/AprobacionesController.cs` (**flip a `IAprobacionApiService`**), `Frontend/Areas/Admin/Controllers/PublicacionesController.cs` (**dejó de ser híbrido**: Details/EnviarAprobacion por API; se quitaron servicios Backend). Sin cambios en vistas/ViewModels. **No hubo migración.**

---

## 15. Dependencias importantes
- **Backend.csproj:** Google.Apis.Gmail.v1 (1.74.0.4162), Microsoft.AspNetCore.Identity.EntityFrameworkCore (10.0.9), Microsoft.EntityFrameworkCore.SqlServer (10.0.9). `RootNamespace`/`AssemblyName` = `ProyectoTCU.Backend`.
- **Frontend.csproj:** Microsoft.EntityFrameworkCore.Design (10.0.9), Serilog.AspNetCore (10.0.0), Serilog.Sinks.File (7.0.0), **System.IdentityModel.Tokens.Jwt (8.0.1)** (emisión JWT), `ProjectReference` → **Backend + Contracts**, **`UserSecretsId = 1fa63cb1-…`**.
- **Contracts.csproj** (nuevo): sin paquetes; solo tipos compartidos. net10.0, Nullable, ImplicitUsings.
- **API.csproj** (nuevo): Microsoft.AspNetCore.Authentication.JwtBearer (10.0.9), Microsoft.AspNetCore.OpenApi (10.0.9), `ProjectReference` → **Backend + Contracts**. (Web SDK; `Microsoft.IdentityModel.* 8.0.1` llega transitivo por JwtBearer.)

---

## 16. Configuraciones de entorno necesarias
- **Azure SQL** es la BD activa (**SQL Auth**). Cadena `ConnectionStrings:DefaultConnection` en **ambos `appsettings.json`** (Frontend y API) → `Server=tcp:elninoylabola.database.windows.net,1433;Initial Catalog=bdelninoylabola;…;User ID=…;Password=…;Encrypt=True;TrustServerCertificate=False;Persist Security Info=False;MultipleActiveResultSets=True;Connection Timeout=60`. **Desde el 23 jun (2) se quitó el respaldo `localhost`** de appsettings (ver «Cambios 23 jun (2)»); el password va en texto plano → no versionar en repo público. En **prod**: App Service → Connection strings (tipo *SQLAzure*).
  - **User Secrets** (`1fa63cb1-…`, compartido Frontend↔API) también trae `ConnectionStrings:DefaultConnection` con la **misma** cadena de Azure y, si carga, **gana** sobre appsettings (mismo valor → sin efecto práctico). `Program.cs` usa `UseSqlServer(cs, sql => sql.EnableRetryOnFailure())` (resiliencia Azure). Para volver a local hay que **editar la cadena en appsettings** (ya no existe fallback `localhost`).
- **`dotnet-ef`** instalado (global). Comandos EF usan ambos proyectos:
  ```
  dotnet ef database update --project ProyectoTCU.Backend --startup-project ProyectoTCU.Frontend
  dotnet ef migrations add <Nombre> --project ProyectoTCU.Backend --startup-project ProyectoTCU.Frontend -o Data/Migrations
  ```
- **Gmail:** `Gmail:Remitente`, `Gmail:ClientId`, `Gmail:ClientSecret`, `Gmail:RefreshToken` en **ambos `appsettings.json`** y **espejados en User Secrets** (`1fa63cb1-…`) con los **mismos** valores (consolidado el 23 jun (2)). Remitente actual: **`elninoylabolaservicioestudian@gmail.com`**. Secretos en texto plano en appsettings → no versionar en repo público.
- **Ejecutar (MVC):** `dotnet run --project ProyectoTCU.Frontend --launch-profile http` → **http://localhost:5002**. Migración + seed se aplican al arrancar.
- **Ejecutar (API, requerida por TODO el panel admin salvo Auditoría):** en OTRA terminal `dotnet run --project ProyectoTCU.API --launch-profile http` → **http://localhost:5100**. Ambos apuntan al mismo SQL y a la **misma carpeta `App_Data/recursos`** (archivos). La API carga los **mismos User Secrets** (Gmail) que el MVC. Expone `/openapi/v1.json` (Development) y `/health`. **Si la API no está corriendo, todas las páginas del panel (menos Auditoría) fallan.**
- **Config compartida API↔MVC:** misma sección `Jwt` (Issuer/Audience/**Key**) en ambos `appsettings.json` (mover la Key a User Secrets). MVC: `Api:BaseUrl = http://localhost:5100`.
- **Fases 1–8 ya validadas e2e:** con ambos procesos + SQL + correo, todo el panel admin migrado (Categorías, Niveles, Usuarios, Compañías, Recursos, Publicaciones, Comentarios, Aprobaciones) funciona: CRUD, archivos (portada/PDF servidos por el MVC desde el disco compartido), invitaciones/aprobaciones por correo, moderación y flujo editorial; la autorización por rol/propiedad del JWT también. (Si algún día falla por rol, revisar el mapeo de claims, decisión #30.) **Gotcha de pruebas con JWT acuñado a mano:** usar el id de un usuario REAL (varios inserts — revisiones, etc. — tienen FK a `AspNetUsers`).
- **Verificar en consola/log:** `Canal de correo activo: Gmail API (envío real)` (si dice "Desarrollo", no enviará correos).
- **Credenciales sembradas:** `admin@elninoylabola.cr` / `Admin123$` (Administrador). En Development también `coordinador@elninoylabola.cr` / `Coordinador123$` (Coordinador, compañía ENB). Existe `alexander9824@gmail.com` como Coordinador/Activo (de pruebas). Hay publicaciones de prueba publicadas (`el-software`, `verbos-irregulares`, `ejemplo-2`) y recursos (id 2 protegido, id 3).
- **Editor:** si se usa VS/VS Code, recargar la solución para que tome el `UserSecretsId` (causó que el correo cayera en "modo desarrollo").

---

## 17. Estado actual de cada módulo
| Módulo | Estado |
|---|---|
| Identidad / Login / Cookies / Claims | ✅ Completo |
| Plataforma privada (autorización global) | ✅ Completo |
| Usuarios (CRUD + invitación + activación + historial) | ✅ Completo. **Admin migrado a `ProyectoTCU.API` (BFF, Fase 3) — validado e2e con correo real.** Auto-registro público sigue por Backend directo. |
| Auto-registro con aprobación (Lector) | ✅ Completo |
| Compañías + acceso por compañía | ✅ Completo (borrado lógico). **CRUD + miembros migrado a `ProyectoTCU.API` (BFF, Fase 4) — validado e2e.** |
| Categorías / Niveles | ✅ Completo. **Categorías (Fase 1) y Niveles (Fase 2): CRUD migrado a `ProyectoTCU.API` (BFF) — validados e2e.** |
| Publicaciones (CRUD + imagen + PDF) | ✅ Completo. **Módulo admin 100% migrado a `ProyectoTCU.API` (BFF, Fases 6+8): CRUD con portada+PDF en carpeta compartida + slug + auth resource-based, y Details/EnviarAprobacion vía API — validado e2e.** El servido de archivos (`ContenidoController`) sigue por Backend. |
| Flujo editorial (aprobaciones + correo) | ✅ Completo. **Migrado a `ProyectoTCU.API` (BFF, Fase 8): bandeja + aprobar/rechazar (correo best-effort) + historial + enviar — validado e2e.** Métrica de pendientes del Dashboard sigue por Backend. |
| Portal público (home/explorar/detalle) | ✅ Completo (Explorar con búsqueda en vivo) |
| Recursos (PDF) | ✅ Completo (Tutor por propiedad/historial; asociación por compañía actual; privados, sin `EsPublico`). **Admin migrado a `ProyectoTCU.API` (BFF, Fase 5) con archivos en carpeta compartida — validado e2e con PDF real + auth por rol.** Descarga/listado público siguen por Backend directo. |
| Comentarios + moderación | ✅ Completo. **Moderación (listar/ocultar/mostrar) migrada a `ProyectoTCU.API` (BFF, Fase 7) con auth por compañía de la publicación — validada e2e.** El comentar del portal sigue por Backend. |
| Mi cuenta (Lector) | ✅ Completo |
| Auditoría | ✅ Completo. **Migrado a `ProyectoTCU.API` (BFF, Fase 9, 20 jun): `GET api/auditoria` + `IAuditoriaApiService` — validado e2e**. La *escritura* de la bitácora sigue en los servicios de dominio (MVC + API). |
| Logging (Serilog) | ✅ Completo |
| Correo (Gmail API) | ✅ Funcionando (envío real verificado). Token vive en User Secrets (gana sobre appsettings); caduca si OAuth en Testing. Fallo de correo ya NO tumba operaciones (best-effort). |
| Dashboard Admin | ✅ Completo (métricas reales + listas) |
| DataTables (7 listados) | ✅ Completo (cliente, búsqueda en vivo) |
| Loaders / experiencia visual | ✅ Completo |
| Sesión única | ✅ Completo |
| Antiforgery global (auditoría de endpoints) | ✅ Completo |
| Configuración Institucional (logo SVG + colores) | ✅ Completo (solo logo + colores; claves sin uso eliminadas) |
| Modo claro/oscuro | ✅ Completo |
| Navbar mega-menú | ⛔ Pendiente (2) |
| Footer firma | ⛔ Pendiente (7) |
| `ProyectoTCU.Contracts` (contratos compartidos) | 🟡 Creado (JwtOptions + DTOs/Requests/Responses de Categoría, Nivel/Grupo, Usuario, Compañía, Recurso, Publicación, Comentario, Revisión) |
| `ProyectoTCU.API` (REST + JWT + OpenAPI) | 🟡 Casi completa (Fases 0–8 validadas; solo falta Auditoría) |
| Separación MVC + API (Cambio 16) | ✅ COMPLETA y validada e2e (20 jun) — Fases 0–9; panel admin 100% por API |
| Papelera de Publicaciones (borrado lógico) | ✅ Completo (20 jun, migración `AddBorradoLogicoPublicaciones`) |
| Papelera de Recursos (borrado lógico) | ✅ Completo (20 jun, migración `AddBorradoLogicoRecursos`) |
| Correos (registro/aprobación/rechazo, usuarios y publicaciones) | ✅ Validados e2e desde el Frontend por Gmail real (20 jun); config de correo simétrica Frontend↔API |

---

## 18. Próximos pasos recomendados (orden de prioridad)
1. ~~Validar Fase 9 (Auditoría) e2e~~ ✅ **HECHO el 20 jun** (Cambio 16 completo y validado).
2. ✅ **Higiene de seguridad — HECHO 22 jun (#13):** secretos fuera de los dos `appsettings.Development.json`, `Jwt:Key` y admin password configurables (User Secrets / variable de entorno). **Único pendiente del usuario:** regenerar el **Client Secret de Gmail** (quedó expuesto) y re-`set` en User Secrets.
3. ✅ **UX restante — HECHO 22 jun (#17):** firma en footer (#7) y navbar con mega-menú (#2).
3b. **Manejo de errores amigable — HECHO 22 jun (#16):** páginas amigables ante API/SQL caída (`_LayoutError` sin BD).
4. **(Opcional) Ampliar Configuración Institucional:** hoy solo logo + colores. Si se necesitan favicon/contacto/redes, re-agregarlas como claves + su UI; la estructura clave-valor lo permite sin migración.
5. **Cambio 16 — Separación MVC + API: COMPLETA (20 jun).** Fases 0–9 migradas (panel admin 100% por API). Lo que queda fuera del panel admin sigue por Backend directo (por diseño): portal público, auto-registro/activación, comentar del portal, y el servido/descarga de archivos (`ContenidoController` + Recursos público).

---

## Contexto operativo para una nueva sesión (Claude Code)
- **Working directory:** `C:\Users\Alexander Torres\Desktop\ProyectoTCU\ProyectoTCU`. **No es repositorio git.** Plataforma Windows, shell PowerShell.
- **Forma de trabajo establecida con el usuario:** trabaja por **fases**; el ciclo de cada fase es *analizar impacto → identificar archivos afectados → implementar → entregar reporte* (Archivos modificados · Código generado · Explicación técnica · Riesgos · Pasos para probar). **No implementar otras fases ni tocar módulos fuera del alcance** sin pedirlo. Todo en **español**.
- **Convención de pruebas:** los POST autenticados se prueban en navegador (curl da 400 por antiforgery); para smoke-tests por curl se usa `[IgnoreAntiforgeryToken] // TEMP` y **se revierte siempre** antes de cerrar (verificar 0 ocurrencias).
- **Cuidado con binarios viejos:** si una prueba arroja un comportamiento que no corresponde al código, **recompilar** — hubo casos en que VS/`dotnet run` ejecutaban un binario obsoleto (de ahí 400 espurios o correo en "modo desarrollo").
- **Documentos de referencia en `docs/`:** `arquitectura-funcional.md`, `diseno-base-datos.md`, `arquitectura-tecnica.md`, `analisis-reutilizacion-template.md`.
