# Diseño de Base de Datos
## Portal Académico "El Niño y la Bola" — SQL Server

> Especificación lógica de datos. **No contiene DDL ni código ejecutable**; los tipos de dato se incluyen como parte de la especificación.
> **Motor:** SQL Server · **ORM previsto:** EF Core (.NET 10) · **Seguridad:** ASP.NET Identity + JWT.
> Deriva de `docs/arquitectura-funcional.md` (multi-tenant, flujo editorial, alta por invitación, historial de contraseñas).

---

## 1. Convenciones de diseño

| Tema | Decisión |
|---|---|
| **Nomenclatura** | Tablas en **singular PascalCase** (`Publicacion`, `Comentario`). Tablas de Identity conservan el prefijo `AspNet*`. |
| **PK de catálogos/contenido** | `INT IDENTITY(1,1)`, clúster por defecto. |
| **PK de bitácoras de alto volumen** | `BIGINT IDENTITY` (`Auditoria`, `Descarga`, `CorreoEnviado`). |
| **PK de Identity** | `NVARCHAR(450)` (GUID en texto, valor por defecto de Identity). |
| **PK de tablas puente (N:N)** | Clave **compuesta** por las dos FK. |
| **Fechas** | `DATETIME2(0)` (UTC). |
| **Textos** | `NVARCHAR` (Unicode); `NVARCHAR(MAX)` solo para contenido largo. |
| **Estados/enumerados** | `TINYINT` documentado + (cuando aporta a reportes/UI) tabla de **catálogo** de apoyo. |
| **Borrado** | **Soft-delete** vía columna `Estado`/`Activo`; no se borra físicamente contenido con historial. |
| **Concurrencia** | `ROWVERSION` en entidades editables críticas (`Publicacion`, `Comentario`). |
| **Auditoría por fila** | Columnas estándar `CreadoEl, CreadoPor, ModificadoEl, ModificadoPor` en entidades de gestión (ver §11). |
| **Multi-tenant** | Discriminador `CompaniaId` en las entidades de contenido; filtrado global por compañía. |

---

## 2. Diagrama lógico (visión general)

```
                 AspNetRoles ─┐                    ┌─ GrupoAcademico ──1:N── NivelAcademico ─┐
                              │ N:N                 │                                         │
   AspNetUsers ──── AspNetUserRoles                 │                                         │
       │  │                                         │                                         │
       │  ├──1:N── HistorialContrasena              │            Categoria                    │
       │  ├──1:N── InvitacionActivacion             │               │                         │
       │  │                                         ▼               ▼                         ▼
       │  └──N:N── UsuarioCompania ──N:1── Compania ───────1:N───────────────── Publicacion ──┘
       │                                   │                                       │ │ │
       │ (autor)                           │ (1:N)                                 │ │ └─1:N─ RevisionPublicacion
       └───────────────1:N─────────────────┼───────────────────────────────────────┘ │
                                            │                                          ├─N:N─ Etiqueta (PublicacionEtiqueta)
                                            │                                          ├─N:N─ Recurso (PublicacionRecurso)
                                            │                                          └─1:N─ Comentario
                                            └──1:N── Recurso ──1:N── Descarga

   Transversales:  Auditoria · CorreoEnviado · Notificacion · SolicitudCuenta · Favorito
```

---

## 3. Identidad (ASP.NET Identity)

> Se usan las 7 tablas estándar de Identity para SQL Server, con `AspNetUsers` **extendido** (clase `ApplicationUser`). Justificación general: delegar autenticación, hashing, bloqueo, claims y roles al framework probado de Microsoft, en lugar de reinventarlo.

### 3.1 `AspNetUsers` (extendida) — *Usuarios del sistema*
**Justificación:** entidad central de identidad; almacena credenciales y estado de cuenta. Se extiende con campos de negocio (nombre, estado de activación, trazabilidad de quién la creó) para soportar el alta por Administrador.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| Id (PK) | NVARCHAR(450) | No | GUID en texto |
| UserName / NormalizedUserName | NVARCHAR(256) | No | Estándar Identity |
| Email / NormalizedEmail | NVARCHAR(256) | No | |
| EmailConfirmed | BIT | No | Se confirma al activar |
| PasswordHash, SecurityStamp, ConcurrencyStamp | NVARCHAR | Sí | Estándar Identity |
| PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled | — | — | Estándar Identity |
| LockoutEnd, LockoutEnabled, AccessFailedCount | — | — | Bloqueo por intentos |
| **NombreCompleto** | NVARCHAR(150) | No | Campo de negocio |
| **Estado** | TINYINT | No | 0=PendienteActivacion, 1=Activo, 2=Inactivo |
| **FechaCreacion** | DATETIME2 | No | |
| **FechaActivacion** | DATETIME2 | Sí | Se llena al establecer contraseña |
| **CreadoPorUserId** (FK→AspNetUsers.Id) | NVARCHAR(450) | Sí | Admin que creó la cuenta |
| **UltimoAcceso** | DATETIME2 | Sí | |

**Índices:** únicos sobre `NormalizedUserName` y `NormalizedEmail` (Identity). No clúster sobre `Estado` (filtrar pendientes/inactivos) y sobre `CreadoPorUserId`.

### 3.2 `AspNetRoles` — *Roles*
**Justificación:** define los 4 roles autenticados (**Administrador, Coordinador, Tutor, Lector**). "Invitado" **no** se persiste (es el usuario anónimo).
PK `Id` NVARCHAR(450); índice único sobre `NormalizedName`.

### 3.3 `AspNetUserRoles` — *Asignación usuario↔rol (N:N)*
**Justificación:** un usuario puede tener uno o más roles. PK compuesta (`UserId`, `RoleId`), ambas FK.

### 3.4 `AspNetUserClaims` / `AspNetRoleClaims`
**Justificación:** claims adicionales para autorización fina (p. ej. claim de compañía activa o permisos). PK propia `INT`; FK a usuario/rol.

### 3.5 `AspNetUserLogins` / `AspNetUserTokens`
**Justificación:** logins externos (futuro) y almacenamiento de tokens de Identity. Se mantienen por compatibilidad estándar aunque su uso inicial sea mínimo.

---

## 4. Multi-tenant (Compañías)

### 4.1 `Compania` — *Organizaciones del portal*
**Justificación:** raíz del modelo multi-tenant; agrupa usuarios y contenido. Permite que el filtrado y la autorización por compañía existan.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| CompaniaId (PK) | INT IDENTITY | No | |
| Nombre | NVARCHAR(150) | No | |
| Codigo | NVARCHAR(30) | No | **Único** (reemplaza placeholders `GLOBAL_ADMIN`/`NOHAVE`) |
| Descripcion | NVARCHAR(500) | Sí | |
| Estado | TINYINT | No | Activa/Inactiva |
| CreadoEl / CreadoPor | — | — | Auditoría de fila |

**Índices:** único sobre `Codigo`; no clúster sobre `Estado`.

### 4.2 `UsuarioCompania` — *Asignación usuario↔compañía (N:N)*
**Justificación:** soporta la regla "**varios coordinadores por compañía**" y "**un coordinador en varias compañías**". El Tutor tendrá una fila; el Lector puede tener cero; el Admin no requiere fila (es global).

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| UserId (PK, FK→AspNetUsers) | NVARCHAR(450) | No | |
| CompaniaId (PK, FK→Compania) | INT | No | |
| FechaAsignacion | DATETIME2 | No | |
| AsignadoPor (FK→AspNetUsers) | NVARCHAR(450) | Sí | |

PK compuesta (`UserId`,`CompaniaId`). **Índices:** no clúster sobre `CompaniaId` (listar miembros de una compañía).

---

## 5. Ciclo de vida de la cuenta

### 5.1 `InvitacionActivacion` — *Invitaciones / tokens de activación*
**Justificación:** materializa el flujo F1: el Admin crea la cuenta y se emite un **token de un solo uso que expira a los 15 días**. Permite validar, revocar y **reenviar** invitaciones, y auditar quién invitó.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| InvitacionId (PK) | INT IDENTITY | No | |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | No | Usuario invitado |
| TokenHash | NVARCHAR(256) | No | **Hash** del token (nunca el token en claro) |
| FechaEmision | DATETIME2 | No | |
| FechaExpiracion | DATETIME2 | No | = Emisión + 15 días |
| FechaUso | DATETIME2 | Sí | Cuándo se activó |
| Estado | TINYINT | No | 0=Pendiente,1=Usada,2=Expirada,3=Revocada |
| EmitidoPor (FK→AspNetUsers) | NVARCHAR(450) | No | Admin emisor |

**Índices:** no clúster sobre `UserId`; sobre `TokenHash` (búsqueda al activar); sobre `FechaExpiracion` (barrido de expirados).

### 5.2 `HistorialContrasena` — *Historial de contraseñas*
**Justificación:** implementa la regla "**no reutilizar las últimas 3**". Guarda los hashes anteriores para que el validador personalizado los compare.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| HistorialId (PK) | INT IDENTITY | No | |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | No | |
| PasswordHash | NVARCHAR(MAX) | No | Hash histórico |
| FechaCambio | DATETIME2 | No | |

**Índices:** no clúster sobre (`UserId`, `FechaCambio DESC`) para traer los 3 más recientes.

### 5.3 `SolicitudCuenta` — *Solicitudes de alta (opcional)*
**Justificación:** soporta el paso 1 de F1 (un Invitado solicita cuenta y el Admin la procesa). Si el alta es 100 % iniciada por el Admin, esta tabla es opcional/fase 2.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| SolicitudId (PK) | INT IDENTITY | No | |
| NombreCompleto | NVARCHAR(150) | No | |
| Email | NVARCHAR(256) | No | |
| RolSolicitado | TINYINT | Sí | |
| CompaniaSolicitadaId (FK→Compania) | INT | Sí | |
| Mensaje | NVARCHAR(500) | Sí | |
| Estado | TINYINT | No | Pendiente/Aprobada/Rechazada |
| FechaSolicitud | DATETIME2 | No | |
| ProcesadaPor (FK→AspNetUsers) | NVARCHAR(450) | Sí | |

**Índices:** no clúster sobre `Estado`.

---

## 6. Taxonomías (configuración académica)

### 6.1 `GrupoAcademico` — *Agrupador de niveles*
**Justificación:** representa las columnas del mega-menú (**Primaria, Secundaria, Universidad, Idiomas, Otros**); evita hardcodear la taxonomía.
PK `GrupoAcademicoId` INT; `Nombre` NVARCHAR(60) único; `Orden` INT.

### 6.2 `NivelAcademico` — *Niveles dentro de un grupo*
**Justificación:** los niveles concretos (Primero…Sexto, Sétimo…Undécimo, Inglés A1…C2, etc.) que clasifican publicaciones y recursos.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| NivelAcademicoId (PK) | INT IDENTITY | No | |
| GrupoAcademicoId (FK→GrupoAcademico) | INT | No | |
| Nombre | NVARCHAR(80) | No | |
| Orden | INT | No | |
| Activo | BIT | No | |

**Índices:** no clúster sobre `GrupoAcademicoId`; único sobre (`GrupoAcademicoId`,`Nombre`).

### 6.3 `Categoria` — *Categorías de contenido*
**Justificación:** clasificación temática (Matemáticas, Ciencias, Lenguaje, Inglés, TCU, Cursos) usada en badges, filtros y exploración.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| CategoriaId (PK) | INT IDENTITY | No | |
| Nombre | NVARCHAR(80) | No | |
| Slug | NVARCHAR(80) | No | **Único** (URLs amigables) |
| Icono | NVARCHAR(40) | Sí | Clase Bootstrap Icons |
| Color | NVARCHAR(20) | Sí | Variante visual (azul/verde) |
| Activo | BIT | No | |

**Índices:** único sobre `Slug`.

### 6.4 `Etiqueta` — *Tags libres*
**Justificación:** el detalle del prototipo muestra etiquetas ("fracciones", "sexto grado"); permiten relacionar contenido transversalmente. Opcional pero presente en el diseño visual.
PK `EtiquetaId` INT; `Nombre` NVARCHAR(50) único; `Slug` único.

---

## 7. Contenido académico

### 7.1 `EstadoPublicacion` — *Catálogo de estados (lookup)*
**Justificación:** materializa la máquina de estados (Borrador, Pendiente, Publicado, Rechazado, Archivado) como catálogo, para reportes, badges y consultas legibles. (Alternativa: `TINYINT` enum documentado.)
PK `EstadoPublicacionId` TINYINT; `Nombre` NVARCHAR(30).

### 7.2 `Publicacion` — *Publicaciones (módulo núcleo)*
**Justificación:** entidad central del portal; concentra el contenido editorial y sus relaciones con compañía, autor, categoría, nivel, recursos y comentarios.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| PublicacionId (PK) | INT IDENTITY | No | |
| Titulo | NVARCHAR(200) | No | |
| Slug | NVARCHAR(220) | No | **Único** (URL) |
| Resumen | NVARCHAR(500) | Sí | |
| Contenido | NVARCHAR(MAX) | Sí | Cuerpo del artículo |
| CategoriaId (FK→Categoria) | INT | No | |
| NivelAcademicoId (FK→NivelAcademico) | INT | No | |
| CompaniaId (FK→Compania) | INT | No | Discriminador multi-tenant |
| AutorUserId (FK→AspNetUsers) | NVARCHAR(450) | No | Tutor autor |
| EstadoId (FK→EstadoPublicacion) | TINYINT | No | |
| PortadaUrl | NVARCHAR(300) | Sí | Si null → gradiente *fallback* |
| TiempoLecturaMin | INT | Sí | |
| Lecturas | INT | No | Contador (default 0) |
| Destacada | BIT | No | Para "Destacadas" del home |
| FechaCreacion | DATETIME2 | No | |
| FechaPublicacion | DATETIME2 | Sí | Se llena al publicar |
| ModificadoEl / ModificadoPor | — | — | Auditoría de fila |
| RowVersion | ROWVERSION | No | Concurrencia optimista |

**Índices:**
- Único sobre `Slug`.
- No clúster sobre `EstadoId, FechaPublicacion DESC` (listados públicos).
- No clúster sobre `CompaniaId, EstadoId` (paneles de compañía).
- No clúster sobre `CategoriaId` y sobre `NivelAcademicoId` (filtros de exploración).
- No clúster sobre `AutorUserId` ("Mis publicaciones").
- **Índice filtrado** `WHERE EstadoId = Publicado` con `INCLUDE (Titulo, Slug, CategoriaId, NivelAcademicoId, PortadaUrl, FechaPublicacion)` para acelerar el portal público.

### 7.3 `RevisionPublicacion` — *Bitácora editorial / aprobaciones*
**Justificación:** registra cada transición de estado (envío, aprobación, rechazo con **motivo**, archivado) y quién la hizo; soporta el flujo F3 y la trazabilidad editorial.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| RevisionId (PK) | INT IDENTITY | No | |
| PublicacionId (FK→Publicacion) | INT | No | |
| RevisorUserId (FK→AspNetUsers) | NVARCHAR(450) | No | Coordinador/Admin |
| Accion | TINYINT | No | Enviada/Aprobada/Rechazada/Archivada |
| EstadoAnterior / EstadoNuevo | TINYINT | No | |
| Motivo | NVARCHAR(500) | Sí | Obligatorio en rechazo |
| Fecha | DATETIME2 | No | |

**Índices:** no clúster sobre (`PublicacionId`, `Fecha DESC`).

### 7.4 `PublicacionEtiqueta` — *Publicación↔Etiqueta (N:N)*
**Justificación:** una publicación tiene varias etiquetas y una etiqueta agrupa varias publicaciones. PK compuesta (`PublicacionId`,`EtiquetaId`); índice inverso sobre `EtiquetaId`.

---

## 8. Recursos (material descargable)

### 8.1 `Recurso` — *Archivos descargables (PDF)*
**Justificación:** material académico descargable; el control `EsPublico` resuelve la lógica "Acceso autorizado" del prototipo con autorización real.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| RecursoId (PK) | INT IDENTITY | No | |
| Nombre | NVARCHAR(200) | No | |
| NombreArchivo | NVARCHAR(260) | No | |
| RutaArchivo | NVARCHAR(400) | No | Ruta/clave de almacenamiento |
| TipoMime | NVARCHAR(100) | No | Validación (p. ej. application/pdf) |
| TamanoBytes | BIGINT | No | Límite controlado |
| EsPublico | BIT | No | Público vs. autorizado |
| CategoriaId (FK→Categoria) | INT | Sí | |
| NivelAcademicoId (FK→NivelAcademico) | INT | Sí | |
| CompaniaId (FK→Compania) | INT | No | |
| SubidoPorUserId (FK→AspNetUsers) | NVARCHAR(450) | No | |
| FechaSubida | DATETIME2 | No | |
| Activo | BIT | No | Soft-delete |

**Índices:** no clúster sobre `CompaniaId`; sobre `EsPublico` (catálogo público); sobre `CategoriaId`/`NivelAcademicoId`.

### 8.2 `PublicacionRecurso` — *Publicación↔Recurso (N:N)*
**Justificación:** el detalle muestra "Recursos asociados" y un mismo recurso puede asociarse a varias publicaciones. PK compuesta (`PublicacionId`,`RecursoId`); índice inverso sobre `RecursoId`.

### 8.3 `Descarga` — *Bitácora de descargas*
**Justificación:** alimenta "Mis descargas" del Lector y métricas de uso; permite saber quién descargó qué (o descargas anónimas si `UserId` es null).

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| DescargaId (PK) | BIGINT IDENTITY | No | Alto volumen |
| RecursoId (FK→Recurso) | INT | No | |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | Sí | Null = descarga pública |
| FechaDescarga | DATETIME2 | No | |
| IP | NVARCHAR(45) | Sí | IPv4/IPv6 |

**Índices:** no clúster sobre (`UserId`,`FechaDescarga DESC`) y sobre `RecursoId`.

---

## 9. Comentarios

### 9.1 `Comentario` — *Comentarios de publicaciones*
**Justificación:** interacción del Lector; incluye campos de **moderación** (ocultar) para Coordinador/Admin (F4 / CU-08-03/04).

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| ComentarioId (PK) | INT IDENTITY | No | |
| PublicacionId (FK→Publicacion) | INT | No | |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | No | Autor |
| Contenido | NVARCHAR(1000) | No | |
| Estado | TINYINT | No | Visible/Oculto/Eliminado |
| FechaCreacion | DATETIME2 | No | |
| ModeradoPor (FK→AspNetUsers) | NVARCHAR(450) | Sí | |
| FechaModeracion | DATETIME2 | Sí | |
| RowVersion | ROWVERSION | No | |

**Índices:** no clúster sobre (`PublicacionId`,`FechaCreacion DESC`); sobre `UserId` ("Mis comentarios"); sobre `Estado` (cola de moderación).

---

## 10. Notificaciones y correo

### 10.1 `CorreoEnviado` — *Bitácora de correos (Gmail API)*
**Justificación:** registra cada envío (invitación, resultado de revisión) para diagnóstico, reintentos y trazabilidad del canal Gmail API.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| CorreoId (PK) | BIGINT IDENTITY | No | |
| Destinatario | NVARCHAR(256) | No | |
| Asunto | NVARCHAR(200) | No | |
| Plantilla | NVARCHAR(60) | No | Tipo (activación, etc.) |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | Sí | |
| Estado | TINYINT | No | Enviado/Fallido/Reintentando |
| FechaEnvio | DATETIME2 | No | |
| Error | NVARCHAR(1000) | Sí | |
| ReferenciaTipo / ReferenciaId | NVARCHAR/INT | Sí | A qué entidad refiere |

**Índices:** no clúster sobre `Estado`; sobre `UserId`; sobre `FechaEnvio`.

### 10.2 `Notificacion` — *Avisos en la aplicación (opcional)*
**Justificación:** notificaciones in-app (p. ej. "tienes 3 publicaciones pendientes"). Complementa al correo; opcional/fase 2.
PK `NotificacionId` INT; FK `UserId`; `Mensaje`, `Url`, `Leida` BIT, `Fecha`. Índice sobre (`UserId`,`Leida`).

---

## 11. Auditoría

### 11.1 Auditoría por fila (en entidades de gestión)
**Justificación:** saber **quién** creó/modificó cada registro sin tabla aparte. Columnas estándar en `Compania`, `Publicacion`, `Recurso`, `Categoria`, `NivelAcademico`, `Comentario`, etc.: `CreadoEl, CreadoPor (FK→AspNetUsers), ModificadoEl, ModificadoPor`.

### 11.2 `Auditoria` — *Bitácora global de acciones*
**Justificación:** alimenta el panel "Auditoría" del Admin (CU-10); registra acciones sensibles (altas, aprobaciones, cambios de estado, moderación, activaciones) de forma centralizada e inmutable.

| Columna | Tipo | Nulo | Notas |
|---|---|---|---|
| AuditoriaId (PK) | BIGINT IDENTITY | No | Alto volumen |
| Fecha | DATETIME2 | No | |
| UserId (FK→AspNetUsers) | NVARCHAR(450) | Sí | Autor de la acción |
| CompaniaId (FK→Compania) | INT | Sí | Contexto multi-tenant |
| Accion | NVARCHAR(80) | No | Crear/Aprobar/Rechazar… |
| Entidad | NVARCHAR(80) | No | Tabla/agregado afectado |
| EntidadId | NVARCHAR(450) | Sí | Clave del registro afectado |
| Detalle | NVARCHAR(MAX) | Sí | JSON con antes/después |
| IP | NVARCHAR(45) | Sí | |

**Índices:** no clúster sobre `Fecha`; sobre `UserId`; sobre (`Entidad`,`EntidadId`); sobre `CompaniaId`. (Considerar particionado por fecha si el volumen crece.)

---

## 12. `Favorito` — *Guardados del usuario (opcional)*
**Justificación:** el CTA del prototipo ofrece "guardar recursos y seguir temas favoritos". Tabla puente Usuario↔Publicación. PK compuesta (`UserId`,`PublicacionId`); índice inverso sobre `PublicacionId`. Opcional/fase 2.

---

## 13. Relaciones y cardinalidades (consolidado)

| Relación | Cardinalidad | Regla / borrado |
|---|---|---|
| AspNetUsers — AspNetRoles | **N:N** (vía AspNetUserRoles) | Estándar Identity |
| AspNetUsers — UsuarioCompania — Compania | **N:N** | Coordinador en varias compañías y viceversa; `NO ACTION` (evita ciclos) |
| Compania — Publicacion | **1:N** | Restrict (no borrar compañía con contenido) |
| AspNetUsers (autor) — Publicacion | **1:N** | Restrict |
| Categoria — Publicacion | **1:N** | Restrict |
| NivelAcademico — Publicacion | **1:N** | Restrict |
| GrupoAcademico — NivelAcademico | **1:N** | Restrict |
| EstadoPublicacion — Publicacion | **1:N** | Restrict |
| Publicacion — RevisionPublicacion | **1:N** | Cascade |
| Publicacion — Comentario | **1:N** | Cascade |
| Publicacion — Etiqueta | **N:N** (PublicacionEtiqueta) | Cascade en puente |
| Publicacion — Recurso | **N:N** (PublicacionRecurso) | Cascade en puente |
| Compania — Recurso | **1:N** | Restrict |
| Recurso — Descarga | **1:N** | Cascade |
| AspNetUsers — Comentario (autor) | **1:N** | Restrict |
| AspNetUsers — InvitacionActivacion | **1:N** | Cascade |
| AspNetUsers — HistorialContrasena | **1:N** | Cascade |
| AspNetUsers — AspNetUsers (CreadoPor) | **1:N** (auto-ref) | `NO ACTION` |
| AspNetUsers — Favorito — Publicacion | **N:N** | Cascade en puente |

> **Nota sobre borrado en SQL Server:** las múltiples FK hacia `AspNetUsers` exigen `ON DELETE NO ACTION` en la mayoría para **evitar ciclos de cascada**; el borrado real de usuarios se sustituye por **desactivación** (soft-delete vía `Estado`).

---

## 14. Resumen de índices recomendados

| Tabla | Índice clave | Propósito |
|---|---|---|
| AspNetUsers | Únicos `NormalizedUserName`, `NormalizedEmail` | Login (Identity) |
| Compania | Único `Codigo` | Identificación de tenant |
| UsuarioCompania | NC `CompaniaId` | Miembros por compañía |
| InvitacionActivacion | NC `TokenHash`, `FechaExpiracion` | Activación / barrido de expirados |
| HistorialContrasena | NC (`UserId`,`FechaCambio DESC`) | Validar últimas 3 |
| Categoria / Etiqueta | Único `Slug` | URLs amigables |
| NivelAcademico | NC `GrupoAcademicoId` | Mega-menú / filtros |
| **Publicacion** | Único `Slug`; **filtrado** `EstadoId=Publicado` (con INCLUDE); NC `CompaniaId,EstadoId`; NC `CategoriaId`; NC `NivelAcademicoId`; NC `AutorUserId` | Portal público y paneles |
| RevisionPublicacion | NC (`PublicacionId`,`Fecha DESC`) | Historial editorial |
| Comentario | NC (`PublicacionId`,`FechaCreacion DESC`); NC `Estado` | Hilo + moderación |
| Recurso | NC `CompaniaId`, `EsPublico` | Catálogo |
| Descarga | NC (`UserId`,`FechaDescarga DESC`) | "Mis descargas" |
| Auditoria | NC `Fecha`, (`Entidad`,`EntidadId`), `UserId` | Consulta de bitácora |
| CorreoEnviado | NC `Estado`, `FechaEnvio` | Diagnóstico de correo |

---

## 15. Inventario de tablas y justificación (síntesis)

| # | Tabla | Tipo | Justificación en una línea |
|---|---|---|---|
| 1–7 | AspNet* (7) | Identity | Autenticación, roles, claims y tokens probados |
| 8 | Compania | Tenant | Raíz multi-tenant del portal |
| 9 | UsuarioCompania | Puente | Coordinadores/tutores ↔ compañías (N:N) |
| 10 | SolicitudCuenta | Proceso | Solicitudes de alta (opcional) |
| 11 | InvitacionActivacion | Proceso | Token de activación 15 días, un solo uso |
| 12 | HistorialContrasena | Política | Bloquear reuso de últimas 3 |
| 13 | GrupoAcademico | Catálogo | Columnas del mega-menú |
| 14 | NivelAcademico | Catálogo | Niveles de clasificación |
| 15 | Categoria | Catálogo | Temas de contenido |
| 16 | Etiqueta | Catálogo | Tags transversales |
| 17 | EstadoPublicacion | Catálogo | Máquina de estados legible |
| 18 | Publicacion | Núcleo | Contenido editorial |
| 19 | PublicacionEtiqueta | Puente | Publicación ↔ etiquetas |
| 20 | RevisionPublicacion | Bitácora | Historial de aprobaciones |
| 21 | Recurso | Contenido | Material descargable |
| 22 | PublicacionRecurso | Puente | Publicación ↔ recursos |
| 23 | Descarga | Bitácora | "Mis descargas" + métricas |
| 24 | Comentario | Interacción | Comentarios + moderación |
| 25 | Notificacion | Soporte | Avisos in-app (opcional) |
| 26 | CorreoEnviado | Bitácora | Envíos Gmail API |
| 27 | Auditoria | Bitácora | Trazabilidad global |
| 28 | Favorito | Interacción | Guardados del usuario (opcional) |

---

*Fin del diseño de base de datos. Próximo entregable sugerido (sin código): diagrama entidad-relación visual, o el diccionario de datos campo por campo con restricciones CHECK y valores de catálogo (seed) para estados, roles y taxonomías.*
